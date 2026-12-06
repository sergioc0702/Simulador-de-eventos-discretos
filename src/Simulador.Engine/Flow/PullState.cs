using Simulador.Engine.Expressions;
using Simulador.Model;

namespace Simulador.Engine.Flow;

internal sealed class PullState(PullDefinition definition, ExpressionRuntime expressions)
{
    private readonly BoundExpression? _requirement = definition.Requirement is { } requirement
        ? expressions.Compile(requirement) : null;
    private readonly BoundExpression? _value = definition.Value is { } value ? expressions.Compile(value) : null;

    internal bool Queued { get; set; }

    internal bool Accepts(in FlowEntity entity) =>
        _requirement is null || expressions.Evaluate(_requirement, entity, "solo jalar si") != 0;

    internal double Score(NodeState origin, in FlowEntity entity) => definition.Rule switch
    {
        PullRule.InputOrder => 0,
        PullRule.LongestWaiting => -origin.BlockedSince,
        PullRule.HighestPriority => -(double)entity.Priority,
        PullRule.ByExpression => expressions.Evaluate(_value!, entity, "valor para jalar"),
        _ => throw new InvalidOperationException("Elige una regla válida para jalar piezas.")
    };
}
