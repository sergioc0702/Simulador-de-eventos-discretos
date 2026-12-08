using Simulador.Engine.Flow;
using Simulador.Model.Expressions;

namespace Simulador.Engine.Expressions;

internal sealed partial class TriggerRuntime
{
    private readonly ActionBinding[] _enter;
    private readonly ActionBinding[] _beforeExit;
    private readonly ExpressionRuntime _expressions;
    private readonly NetworkRun _run;
    // A blocked part keeps its decisions and draws, even if other front parts get a turn first.
    private readonly Dictionary<long, FlowEntity>? _prepared;
    private readonly MilestoneMarks? _milestones;

    internal TriggerRuntime(TriggerDefinition? triggers, ExpressionRuntime expressions, NetworkRun run, NodeState owner, bool hasRouteExpressions,
        MilestoneMarks? milestones = null)
    {
        _run = run;
        _expressions = expressions;
        _milestones = milestones;
        _owner = owner;
        _timer = triggers?.Timer;
        _receiveInto = triggers?.ReceiveInto is { } label ? owner.LabelIndex(label) : null;
        _lifecycle = triggers is { Lifecycle.IsDefaultOrEmpty: false } ? triggers.Lifecycle.ToDictionary(rule => rule.Moment,
            rule => rule.Statements.Select(text => BindStatement(rule.Moment, text)).ToArray()) : null;
        _enter = triggers?.Enter.Select(Bind).ToArray() ?? [];
        _beforeExit = triggers?.BeforeExit.Select(Bind).ToArray() ?? [];
        if (_beforeExit.Length > 0 || hasRouteExpressions) _prepared = new Dictionary<long, FlowEntity>();
    }

    internal bool DefersRouting => _prepared is not null;

    /// <summary>Milestones ending here are counted first, then those starting here are marked, then the actions run.</summary>
    internal FlowEntity Enter(FlowEntity entity)
    {
        var entered = Apply(_enter, _milestones is { } milestones ? Mark(entity, milestones) : entity, "al entrar");
        Fire(TriggerMoment.Enter, entered);
        return entered;
    }

    /// <summary>
    /// A mark is the start time plus one, so 0 (an entity without the slot) means "not started". Reaching the
    /// end clears it; entering the start again renews it.
    /// </summary>
    private FlowEntity Mark(FlowEntity entity, MilestoneMarks milestones)
    {
        double[]? attributes = null;
        foreach (var (slot, index) in milestones.Ends)
        {
            var mark = entity.Attribute(slot);
            if (mark == 0) continue;
            _run.RecordMilestone(index, mark - 1);
            attributes ??= Copy(entity);
            attributes[slot] = 0;
        }
        foreach (var slot in milestones.Starts)
        {
            attributes ??= Copy(entity);
            attributes[slot] = _run.Now + 1;
        }
        return attributes is null ? entity : entity with { Attributes = attributes };
    }

    private double[] Copy(in FlowEntity entity) =>
        entity.Attributes is { } values ? (double[])values.Clone() : new double[_run.AttributeCount];

    internal FlowEntity Prepare(FlowEntity entity, RoutingState routing)
    {
        if (_prepared is null) return entity;
        if (_prepared.TryGetValue(entity.Id, out var stored)) return stored;
        var changed = Apply(_beforeExit, entity, "antes de salir");
        changed = changed with { PreferredDestination = routing.Preselect(changed) };
        _prepared.Add(entity.Id, changed);
        return changed;
    }

    internal FlowEntity Complete(FlowEntity entity)
    {
        if (_prepared is not null && _prepared.Remove(entity.Id, out var changed))
        {
            entity = entity with
            {
                Attributes = changed.Attributes, Type = changed.Type, Priority = changed.Priority,
                PreferredDestination = changed.PreferredDestination
            };
        }
        Fire(TriggerMoment.Exit, entity);
        return entity;
    }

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

/// <summary>The hidden slots of the milestones that start at an element, and the slot and index of those that end there.</summary>
internal sealed record MilestoneMarks(int[] Starts, (int Slot, int Index)[] Ends);
