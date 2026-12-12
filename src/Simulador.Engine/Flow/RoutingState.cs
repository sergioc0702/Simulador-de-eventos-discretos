using Simulador.Engine.Randomness;
using Simulador.Engine.Expressions;
using Simulador.Model;

namespace Simulador.Engine.Flow;

internal sealed class RoutingState(string nodeId, RoutingDefinition definition, NodeState[] targets, ulong seed, Func<string, int> attributeSlot, ExpressionRuntime? expressions = null)
{
    // By-attribute routing: each route's condition with the slot it reads (slot −1 for the route without one).
    private readonly (AttributeCondition? Condition, int Slot, BoundExpression? Expression)[]? _conditions = definition.Rule == RoutingRule.ByAttribute
        ? definition.Routes.Select(route => (route.Condition,
            route.Condition is { } condition ? attributeSlot(condition.Attribute) : -1,
            route.ConditionExpression is { } expression ? expressions!.Compile(expression) : null)).ToArray()
        : null;
    private readonly BoundExpression? _connection = definition.Expression is { } connection ? expressions!.Compile(connection) : null;
    // By-type routing: route index per entity type, and the route for every other type (or -1).
    private readonly Dictionary<int, int>? _byType = definition.Rule == RoutingRule.ByType
        ? definition.Routes.Select((route, index) => (route.Type, index)).Where(pair => pair.Type is not null)
            .ToDictionary(pair => pair.Type!.Value, pair => pair.index)
        : null;
    private readonly int _otherTypes = definition.Routes.Select((route, index) => (route.Type, index))
        .Where(pair => definition.Rule == RoutingRule.ByType && pair.Type is null).Select(pair => pair.index).DefaultIfEmpty(-1).First();
    // Weighted and random-available routing share the node's dedicated route stream.
    private readonly bool _weighted = definition.Rule == RoutingRule.Weighted;
    private RandomStream _random = new(seed);
    private readonly double _totalWeight = definition.Routes.Sum(route => route.Weight);
    private int _next;

    // Pin weighted and by-type choices to entities so priority-queue reorders cannot change a blocked choice.
    internal bool SeparatesOutputs => definition.Rule == RoutingRule.ByOutput;

    internal int Preselect(FlowEntity entity)
    {
        if (SeparatesOutputs) return entity.PreferredDestination;
        if (_connection is { } connection)
        {
            var port = expressions!.Evaluate(connection, entity, "número de conexión");
            if (port < 1 || port > targets.Length || Math.Truncate(port) != port)
                throw new InvalidOperationException(
                    $"La expresión de envío de '{nodeId}' dio {port}; debe ser un número de conexión entero entre 1 y {targets.Length}.");
            return (int)port - 1;
        }
        if (_conditions is not null) return ByAttribute(entity);
        if (_byType is not null)
        {
            if (_byType.TryGetValue(entity.Type, out var index)) return index;
            if (_otherTypes >= 0) return _otherTypes;
            throw new InvalidOperationException(
                $"La entidad de tipo {entity.Type} llegó a '{nodeId}', que no tiene una ruta para ese tipo ni una ruta para los demás tipos.");
        }
        if (!_weighted) return -1;
        var value = _random.NextDouble() * _totalWeight;
        var cumulative = 0d;
        var lastPositive = -1;
        for (var i = 0; i < targets.Length; i++)
        {
            var weight = definition.Routes[i].Weight;
            if (weight == 0) continue;
            lastPositive = i;
            cumulative += weight;
            if (value < cumulative) return i;
        }
        return lastPositive;
    }

    // A negative port means every eligible destination was tried. Never draw again for diagnostics.
    internal int RefusedPort(in FlowEntity entity) => definition.Rule switch
    {
        RoutingRule.Fixed => 0,
        RoutingRule.Weighted or RoutingRule.ByType or RoutingRule.ByAttribute or RoutingRule.ByExpression
            or RoutingRule.ByOutput => entity.PreferredDestination,
        _ => -1
    };

    internal int Select(FlowEntity entity)
    {
        if (definition.Rule == RoutingRule.Fixed) return targets[0].Accepts(entity, origin: nodeId) ? 0 : -1;
        if (definition.Rule is RoutingRule.Weighted or RoutingRule.ByType or RoutingRule.ByAttribute or RoutingRule.ByExpression or RoutingRule.ByOutput)
            return targets[entity.PreferredDestination].Accepts(entity, origin: nodeId) ? entity.PreferredDestination : -1;
        if (definition.Rule == RoutingRule.RoundRobin)
        {
            for (var offset = 0; offset < targets.Length; offset++)
            {
                var index = (_next + offset) % targets.Length;
                if (targets[index].Accepts(entity, origin: nodeId)) return index;
            }
            return -1;
        }
        if (definition.Rule == RoutingRule.FirstAvailable)
        {
            for (var index = 0; index < targets.Length; index++)
                if (targets[index].Accepts(entity, origin: nodeId)) return index;
            return -1;
        }
        if (definition.Rule == RoutingRule.RandomAvailable) return RandomAvailable(entity);
        var selected = -1;
        for (var i = 0; i < targets.Length; i++)
            if (targets[i].Accepts(entity, origin: nodeId) && (selected < 0 || targets[i].Content < targets[selected].Content))
                selected = i;
        return selected;
    }

    private int RandomAvailable(in FlowEntity entity)
    {
        Span<int> eligible = targets.Length <= 64 ? stackalloc int[targets.Length] : new int[targets.Length];
        var count = 0;
        var total = 0d;
        for (var index = 0; index < targets.Length; index++)
        {
            var weight = definition.Routes[index].Weight;
            if (weight == 0 || !targets[index].Accepts(entity, origin: nodeId)) continue;
            eligible[count++] = index;
            total += weight;
        }
        if (count < 2) return count == 0 ? -1 : eligible[0];

        var draw = _random.NextDouble() * total;
        var cumulative = 0d;
        foreach (var index in eligible[..count])
        {
            cumulative += definition.Routes[index].Weight;
            if (draw < cumulative) return index;
        }
        return eligible[count - 1];
    }

    /// <summary>The first route whose condition holds, or the route without one.</summary>
    private int ByAttribute(in FlowEntity entity)
    {
        var otherwise = -1;
        for (var i = 0; i < _conditions!.Length; i++)
        {
            var (condition, slot, expression) = _conditions[i];
            if (expression is not null)
            {
                if (expressions!.Evaluate(expression, entity, $"condición hacia {targets[i].Id}") != 0) return i;
            }
            else if (condition is null) otherwise = i;
            else if (condition.Holds(entity.Attribute(slot))) return i;
        }
        if (otherwise >= 0) return otherwise;
        throw new InvalidOperationException(
            $"La entidad {entity.Id} (tipo {entity.Type}) llegó a '{nodeId}' y no cumple ninguna condición de sus conexiones, y no hay una conexión para «en otro caso».");
    }

    internal NodeState Target(int index) => targets[index];
    internal void Commit(int index)
    {
        if (definition.Rule == RoutingRule.RoundRobin) _next = (index + 1) % targets.Length;
    }
}
