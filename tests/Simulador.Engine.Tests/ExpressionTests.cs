using Xunit;
using Simulador.Model.Expressions;

namespace Simulador.Engine.Tests;

public sealed class ExpressionTests
{
    [Fact]
    public void RespectsArithmeticComparisonAndBooleanPrecedence()
    {
        var expression = ExpressionParser.Parse("no -2 * 3 + 4 >= 0 y peso < 5 o 1");
        Assert.Equal(BinaryOperator.Or, Assert.IsType<BinaryExpression>(expression).Operator);
        var and = Assert.IsType<BinaryExpression>(Assert.IsType<BinaryExpression>(expression).Left);
        var negation = Assert.IsType<UnaryExpression>(and.Left);
        var comparison = Assert.IsType<BinaryExpression>(negation.Operand);
        var sum = Assert.IsType<BinaryExpression>(comparison.Left);
        Assert.Equal(BinaryOperator.Add, sum.Operator);
        Assert.Equal(BinaryOperator.Multiply, Assert.IsType<BinaryExpression>(sum.Left).Operator);
    }

    [Theory]
    [InlineData("2,5", 2.5)]
    [InlineData("2.5", 2.5)]
    [InlineData("1,25e2", 125)]
    public void ReadsBothDecimalSeparators(string text, double expected)
    {
        Assert.Equal(expected, Assert.IsType<NumberExpression>(ExpressionParser.Parse(text)).Value);
    }

    [Fact]
    public void RejectsAnOverlongChainBeforeBuildingADeepTree()
    {
        var text = string.Join(" + ", Enumerable.Repeat("1", 800));
        Assert.Throws<ExpressionException>(() => ExpressionParser.Parse(text));
    }

    [Fact]
    public void PreservesQualifiedNamesAndParsesAssignmentSeparately()
    {
        var assignment = ExpressionParser.ParseAction("esta.contador = si(pieza.tiempo = 0; tiempo; contenido(cola_1))");
        Assert.Equal(new ReferenceExpression("esta", "contador"), assignment.Target);
        var call = Assert.IsType<CallExpression>(assignment.Value);
        Assert.Equal("si", call.Name);
        Assert.Equal(new ReferenceExpression("pieza", "tiempo"), Assert.IsType<BinaryExpression>(call.Arguments[0]).Left);
        Assert.Equal(new ReferenceExpression(null, "tiempo"), call.Arguments[1]);
    }

    [Theory]
    [InlineData("1 + )", 5)]
    [InlineData("min(1)", 1)]
    [InlineData("red(1)", 1)]
    [InlineData("pieza.", 7)]
    [InlineData("1 @ 2", 3)]
    public void ReportsTheFirstInvalidColumn(string text, int column)
    {
        var error = Assert.Throws<ExpressionException>(() => ExpressionParser.Parse(text));
        Assert.Equal(column, error.Column);
        Assert.Contains($"columna {column}", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("tipo")]
    [InlineData("PIEZA")]
    [InlineData("uniforme")]
    public void ReservesLanguageNames(string name)
    {
        Assert.True(ExpressionParser.IsReserved(name));
        Assert.Throws<ExpressionException>(() => ExpressionParser.Parse(name));
        Assert.Equal(new ReferenceExpression("pieza", name), ExpressionParser.Parse($"pieza.{name}"));
    }
}
