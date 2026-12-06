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

    [Fact]
    public void DistributionFunctionsTakeTheirArgumentsAndKeepOldNamesFree()
    {
        // FlexSim's exponential(location, mean): one argument is the mean, two are location and mean.
        Assert.Equal(2, Assert.IsType<CallExpression>(ExpressionParser.Parse("exponencial(0; 2)")).Arguments.Length);
        Assert.Contains("'exponencial' requiere 1 o 2 argumento(s)",
            Assert.Throws<ExpressionException>(() => ExpressionParser.Parse("exponencial(0; 2; 3)")).Message);
        var call = Assert.IsType<CallExpression>(ExpressionParser.Parse("LogNormal2(0; 9,407; 0,4628)"));
        Assert.Equal("lognormal2", call.Name);
        Assert.Equal(3, call.Arguments.Length);
        var error = Assert.Throws<ExpressionException>(() => ExpressionParser.Parse("gamma(1; 2)"));
        Assert.Contains("'gamma' requiere 3 argumento(s)", error.Message);
        Assert.True(ExpressionParser.IsRandomFunction("poisson"));
        Assert.True(ExpressionParser.IsRandomFunction("uniforme"));
        Assert.False(ExpressionParser.IsRandomFunction("max"));
        // Projects written before these functions may use the same words as attributes or labels.
        Assert.False(ExpressionParser.IsReserved("gamma"));
        var sum = Assert.IsType<BinaryExpression>(ExpressionParser.Parse("gamma + beta"));
        Assert.Equal(new ReferenceExpression(null, "gamma"), sum.Left);
        Assert.Equal(new ReferenceExpression(null, "beta"), sum.Right);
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
