using Simulador.Model.Expressions;

namespace Simulador.Model;

public enum PullRule { InputOrder, LongestWaiting, HighestPriority, ByExpression }

/// <summary>How a destination chooses among parts waiting to enter.</summary>
public sealed record PullDefinition(PullRule Rule)
{
    public ExpressionDefinition? Requirement { get; init; }
    public ExpressionDefinition? Value { get; init; }
}
