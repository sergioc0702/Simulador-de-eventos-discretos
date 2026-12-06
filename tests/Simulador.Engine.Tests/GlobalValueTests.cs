using Simulador.Model;
using Simulador.Model.Expressions;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class GlobalValueTests
{
    [Fact]
    public void ExpressionsReadTheGlobalValue()
    {
        var run = new NetworkRun(Line("parametro.factor * 2", new GlobalValue("factor", 3)));
        run.RunUntil(7);
        Assert.Equal(6, run.GetNodeSnapshot("salida").MeanTimeInSystem);
    }

    [Fact]
    public void ParameterNamesIgnoreCase()
    {
        var run = new NetworkRun(Line("PARAMETRO.Factor + 1", new GlobalValue("factor", 4)));
        run.RunUntil(6);
        Assert.Equal(5, run.GetNodeSnapshot("salida").MeanTimeInSystem);
    }

    [Fact]
    public void AnUnknownParameterIsReported()
    {
        var error = Assert.Throws<ArgumentException>(() => Line("parametro.factor").Validate());
        Assert.Contains("«factor»", error.Message);
        Assert.Contains("parámetro", error.Message);
    }

    [Fact]
    public void ActionsCannotChangeAParameter()
    {
        var definition = Line("2", new GlobalValue("factor", 1));
        var machine = (ProcessorNodeDefinition)definition.Nodes[1];
        var edited = new NetworkDefinition(definition.Nodes[0], machine with { Triggers = new([new("parametro.factor = 3")], []) },
            definition.Nodes[2]) { Globals = definition.Globals };
        var error = Assert.Throws<ArgumentException>(() => edited.Validate());
        Assert.Contains("no cambia durante la corrida", error.Message);
    }

    [Theory]
    [InlineData("utilizacion(maquina)")]
    [InlineData("hito(lead)")]
    public void ObservationFunctionsOnlyWorkInMeasures(string text)
    {
        var error = Assert.Throws<ArgumentException>(() => Line(text).Validate());
        Assert.Contains("solo se usa en las medidas", error.Message);
    }

    [Theory]
    [InlineData("1abc", 1)]
    [InlineData("pieza", 1)]
    [InlineData("factor", double.NaN)]
    public void GlobalValuesNeedANameAndAFiniteValue(string name, double value)
    {
        var definition = Line("2", new GlobalValue(name, value));
        Assert.Throws<ArgumentException>(() => definition.Validate());
    }

    [Fact]
    public void GlobalNamesAreUniqueIgnoringCase()
    {
        var definition = Line("2", new GlobalValue("factor", 1), new GlobalValue("Factor", 2));
        var error = Assert.Throws<ArgumentException>(() => definition.Validate());
        Assert.Contains("«Factor»", error.Message);
    }

    private static NetworkDefinition Line(string time, params GlobalValue[] globals) => new(
        new SourceNodeDefinition("entrada", new SourceDefinition(0, new ConstantDistribution(10), 1), RoutingDefinition.To("maquina")),
        new ProcessorNodeDefinition("maquina", new ProcessorDefinition(new ExpressionDistribution(time)), RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida")) { Globals = globals };
}
