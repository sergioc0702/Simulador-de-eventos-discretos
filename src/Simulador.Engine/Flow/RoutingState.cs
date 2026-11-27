using Simulador.Model;

namespace Simulador.Engine.Flow;

internal sealed class RoutingState(RoutingDefinition definition, NodeState[] targets, int seed)
{
    private readonly Random? _random = definition.Rule == RoutingRule.Weighted ? new Random(seed) : null;
    private readonly double _totalWeight = definition.Routes.Sum(route => route.Weight);
    private int _next;

    // Pin weighted choices to entities so priority-queue reorders cannot change a blocked choice.
    internal int Preselect()
    {
        if (_random is null) return -1;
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

    internal int Select(FlowEntity entity)
    {
        if (definition.Rule == RoutingRule.Fixed) return targets[0].CanReceive ? 0 : -1;
        if (definition.Rule == RoutingRule.Weighted)
            return targets[entity.PreferredDestination].CanReceive ? entity.PreferredDestination : -1;
        if (definition.Rule == RoutingRule.RoundRobin)
        {
            for (var offset = 0; offset < targets.Length; offset++)
            {
                var index = (_next + offset) % targets.Length;
                if (targets[index].CanReceive) return index;
            }
            return -1;
        }
        var selected = -1;
        for (var i = 0; i < targets.Length; i++)
            if (targets[i].CanReceive && (selected < 0 || targets[i].Content < targets[selected].Content))
                selected = i;
        return selected;
    }

    internal NodeState Target(int index) => targets[index];
    internal void Commit(int index)
    {
        if (definition.Rule == RoutingRule.RoundRobin) _next = (index + 1) % targets.Length;
    }
}
