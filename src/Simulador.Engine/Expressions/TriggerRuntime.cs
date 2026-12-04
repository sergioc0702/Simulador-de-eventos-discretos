using Simulador.Engine.Flow;
using Simulador.Model.Expressions;

namespace Simulador.Engine.Expressions;

internal sealed class TriggerRuntime
{
    private readonly ActionBinding[] _enter;
    private readonly ActionBinding[] _beforeExit;
    private readonly ExpressionRuntime _expressions;
    private readonly NetworkRun _run;
    // A blocked part keeps its decisions and draws, even if other front parts get a turn first.
    private readonly Dictionary<long, FlowEntity>? _prepared;

    internal TriggerRuntime(TriggerDefinition? triggers, ExpressionRuntime expressions, NetworkRun run, bool hasRouteExpressions)
    {
        _run = run;
        _expressions = expressions;
        _enter = triggers?.Enter.Select(Bind).ToArray() ?? [];
        _beforeExit = triggers?.BeforeExit.Select(Bind).ToArray() ?? [];
        if (_beforeExit.Length > 0 || hasRouteExpressions) _prepared = new Dictionary<long, FlowEntity>();
    }

    internal bool DefersRouting => _prepared is not null;

    internal FlowEntity Enter(FlowEntity entity) => Apply(_enter, entity, "al entrar");

    internal FlowEntity Prepare(FlowEntity entity, RoutingState routing)
    {
        if (_prepared is null) return entity;
        if (_prepared.TryGetValue(entity.Id, out var stored)) return stored;
        var changed = Apply(_beforeExit, entity, "antes de salir");
        changed = changed with { PreferredDestination = routing.Preselect(changed) };
        _prepared.Add(entity.Id, changed);
        return changed;
    }

    internal FlowEntity Complete(FlowEntity entity) =>
        _prepared is not null && _prepared.Remove(entity.Id, out var changed)
            ? entity with
            {
                Attributes = changed.Attributes, Type = changed.Type, Priority = changed.Priority,
                PreferredDestination = changed.PreferredDestination
            }
            : entity;

    private ActionBinding Bind(ExpressionActionDefinition definition)
    {
        var action = definition.Parse();
        var expression = _expressions.Bind(action.Value);
        var target = action.Target;
        if (target.Owner is null || ExpressionValidation.IsPiece(target.Owner))
            return target.IsPieceType
                ? new ActionBinding(TargetKind.Type, 0, null, expression)
                : new ActionBinding(TargetKind.Attribute, _run.AttributeSlot(target.Name), null, expression);

        var owner = _expressions.ResolveNode(target.Owner);
        return new ActionBinding(TargetKind.Label, owner.LabelIndex(target.Name), owner, expression);
    }

    private FlowEntity Apply(ActionBinding[] actions, FlowEntity entity, string context)
    {
        double[]? attributes = null;
        foreach (var action in actions)
        {
            var value = _expressions.Evaluate(action.Value, entity, context);
            switch (action.Kind)
            {
                case TargetKind.Type:
                    if (value < 1 || value > int.MaxValue || Math.Truncate(value) != value || !_run.HasCatalogType((int)value))
                        throw _expressions.Fault(context, $"el tipo {value} no existe en el catálogo. Elige un entero del catálogo.");
                    if ((int)value != entity.Type) entity = _run.Retype(entity, (int)value, keepId: true);
                    break;
                case TargetKind.Attribute:
                    attributes ??= entity.Attributes is { } values ? (double[])values.Clone() : new double[_run.AttributeCount];
                    attributes[action.Index] = value;
                    entity = entity with { Attributes = attributes };
                    break;
                case TargetKind.Label:
                    action.Owner!.SetLabel(action.Index, value);
                    break;
            }
        }
        return entity;
    }

    private readonly record struct ActionBinding(TargetKind Kind, int Index, NodeState? Owner, BoundExpression Value);
    private enum TargetKind { Type, Attribute, Label }
}
