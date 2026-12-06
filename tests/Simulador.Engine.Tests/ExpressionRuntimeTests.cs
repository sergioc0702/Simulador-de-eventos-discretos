using Simulador.Engine.Flow;
using Simulador.Engine.Expressions;
using Simulador.Model;
using Simulador.Model.Expressions;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class ExpressionRuntimeTests
{
    [Fact]
    public void CombinesStateAndShortCircuitsUnusedBranches()
    {
        var run = Create();
        run.RunUntil(4);
        var runtime = run.CreateExpressionRuntime("salida");
        var expression = runtime.Compile(new ExpressionDefinition(
            "si(pieza.peso o no 0; esta.contador + entrada.limite + salidas(entrada) + contenido(salida) + tiempo; 1/0)"));
        Assert.Equal(13, runtime.Evaluate(expression, default, "prueba"));
    }

    [Fact]
    public void LabelsBelongToTheRunAndSnapshotsDoNotChange()
    {
        var definition = Definition();
        var run = new NetworkRun(definition);
        var before = run.GetNodeSnapshot("salida");
        run.ExpressionNode("salida").SetLabel(0, 40);
        Assert.Equal(3, before.Labels!["contador"]);
        Assert.Equal(40, run.GetNodeSnapshot("salida").Labels!["contador"]);
        Assert.Equal(3, new NetworkRun(definition).GetNodeSnapshot("salida").Labels!["contador"]);
    }

    [Theory]
    [InlineData("esta.errada", "etiqueta")]
    [InlineData("contenido(faltante)", "elemento")]
    [InlineData("piezo", "atributo")]
    public void RejectsUnknownReferences(string text, string expected)
    {
        var definition = Definition();
        var error = Assert.Throws<ArgumentException>(() => ExpressionValidation.Validate(
            ExpressionParser.Parse(text), definition.Nodes[1], definition.Nodes.ToDictionary(node => node.Id),
            definition.AttributeNames.ToHashSet()));
        Assert.Contains(expected, error.Message);
    }

    [Fact]
    public void RandomFunctionsRepeatWithTheSameSeedAndHaveTheirOwnNodeStream()
    {
        double[] Draw(NetworkRun run, string node)
        {
            var runtime = run.CreateExpressionRuntime(node);
            var expression = runtime.Compile(new ExpressionDefinition(
                "uniforme(-1; 2) + exponencial(3) + normal(3; 1) + triangular(0; 1; 4)"));
            return Enumerable.Range(0, 4).Select(_ => runtime.Evaluate(expression, default, "prueba")).ToArray();
        }

        Assert.Equal(Draw(Create(), "salida"), Draw(Create(), "salida"));
        Assert.NotEqual(Draw(Create(), "salida"), Draw(Create(), "entrada"));
    }

    [Fact]
    public void DistributionFunctionsDrawFromTheirFamily()
    {
        var run = Create();
        var runtime = run.CreateExpressionRuntime("salida");
        var gamma = runtime.Compile(new ExpressionDefinition("gamma(2; 3; 4)"));
        var values = Enumerable.Range(0, 40_000).Select(_ => runtime.Evaluate(gamma, default, "prueba")).ToArray();
        // Mean 14 and standard deviation 6: five standard errors of the average are 0.15.
        Assert.InRange(values.Average(), 13.85, 14.15);
        Assert.All(values, value => Assert.True(value >= 2));

        var counts = runtime.Compile(new ExpressionDefinition("binomial(10; 50) + poisson(3) + uniformedisc(1; 6)"));
        Assert.All(Enumerable.Range(0, 200), _ =>
        {
            var value = runtime.Evaluate(counts, default, "prueba");
            Assert.Equal(Math.Floor(value), value);
        });
    }

    [Fact]
    public void DistributionFunctionsAllowNegativeValuesButNotInvalidParameters()
    {
        var run = Create();
        var runtime = run.CreateExpressionRuntime("salida");
        var logistic = runtime.Compile(new ExpressionDefinition("logistica(-50; 1)"));
        Assert.All(Enumerable.Range(0, 100), _ => Assert.True(runtime.Evaluate(logistic, default, "prueba") < 0));

        var invalid = runtime.Compile(new ExpressionDefinition("gamma(0; 0 - pieza.peso; 2)"));
        var error = Assert.Throws<InvalidOperationException>(
            () => runtime.Evaluate(invalid, new FlowEntity(1, 0, 0, Attributes: [4]), "al entrar"));
        Assert.Contains("gamma: la escala debe ser un número finito mayor que cero.", error.Message);
        Assert.Contains("salida, al entrar", error.Message);
    }

    [Theory]
    [InlineData("1 / 0", "división entre cero")]
    [InlineData("1e300 * 1e300 > 1", "número finito")]
    public void FaultsWithNodeContextForInvalidArithmetic(string text, string problem)
    {
        var run = Create();
        var runtime = run.CreateExpressionRuntime("salida");
        var expression = runtime.Compile(new ExpressionDefinition(text));
        run.Calendar.Schedule(2, _ => runtime.Evaluate(expression, default, "al entrar"));

        var error = Assert.Throws<InvalidOperationException>(() => run.RunUntil(3));
        Assert.Contains("salida, al entrar, a los 2 s", error.Message);
        Assert.Contains(problem, error.Message);
        Assert.True(run.IsFaulted);
    }

    [Fact]
    public void ANonfiniteLegacyAttributeCannotBecomeABooleanResult()
    {
        var run = Create();
        var runtime = run.CreateExpressionRuntime("salida");
        var expression = runtime.Compile(new ExpressionDefinition("peso > 0"));
        var entity = new FlowEntity(1, 0, 0, Attributes: [double.PositiveInfinity]);
        Assert.Contains("número finito", Assert.Throws<InvalidOperationException>(
            () => runtime.Evaluate(expression, entity, "al entrar")).Message);
    }

    private static NetworkRun Create() => new(Definition());

    private static NetworkDefinition Definition()
    {
        var source = new SourceDefinition(0, new ConstantDistribution(2), 3) { Attributes = [new AttributeAssignment("peso", new ConstantDistribution(4))] };
        return new NetworkDefinition(
            new SourceNodeDefinition("entrada", source, new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("salida")))
                { Labels = [new ElementLabel("limite", 4)] },
            new SinkNodeDefinition("salida") { Labels = [new ElementLabel("contador", 3)] });
    }
}
