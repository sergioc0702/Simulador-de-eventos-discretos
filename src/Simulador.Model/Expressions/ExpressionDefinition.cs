using System.Collections.Immutable;

namespace Simulador.Model.Expressions;

public sealed record ExpressionDefinition(string Text);

public sealed class ExpressionException(int column, string message)
    : FormatException($"Columna {column}: {message}")
{
    public int Column { get; } = column;
}

public abstract record Expression;
public sealed record NumberExpression(double Value) : Expression;
public sealed record ReferenceExpression(string? Owner, string Name) : Expression
{
    public bool ExplicitAttribute { get; init; }
    public bool IsPieceAttribute => Owner is null || (ExpressionValidation.IsPiece(Owner) && !IsPieceType);
    public bool IsPieceType => !ExplicitAttribute && Owner is not null &&
        ExpressionValidation.IsPiece(Owner) && ExpressionValidation.IsType(Name);
}
public sealed record TableExpression(string Name, Expression Row, Expression Column) : Expression;
public sealed record UnaryExpression(UnaryOperator Operator, Expression Operand) : Expression;
public sealed record BinaryExpression(BinaryOperator Operator, Expression Left, Expression Right) : Expression;
public sealed record CallExpression(string Name, ImmutableArray<Expression> Arguments) : Expression;
public sealed record ExpressionAction(ReferenceExpression Target, Expression Value);

public enum UnaryOperator { Negate, Not }
public enum BinaryOperator
{
    Add, Subtract, Multiply, Divide, Less, LessOrEqual, Greater, GreaterOrEqual, Equal, NotEqual, And, Or
}
