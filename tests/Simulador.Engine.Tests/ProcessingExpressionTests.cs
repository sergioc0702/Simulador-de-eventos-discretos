using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class ProcessingExpressionTests
{
    [Fact]
    public void UsesTheAttributeSetByTheMachineAtEntry()
    {
        var run = new NetworkRun(Definition("pieza.peso * 2"));
        run.RunUntil(6);
        Assert.Equal(0, run.CompletedCount);
        run.RunUntil(7);
        Assert.Equal(6, run.GetNodeSnapshot("salida").MeanTimeInSystem);
    }

    [Fact]
    public void RepeatsRandomDurationsWithTheSameSeed()
    {
        var definition = Definition("peso + uniforme(1; 3)", count: 10);
        var first = new NetworkRun(definition, 77);
        var second = new NetworkRun(definition, 77);
        first.RunUntil(200);
        second.RunUntil(200);
        Assert.Equal(first.GetNodeSnapshot("salida"), second.GetNodeSnapshot("salida"));
        Assert.Equal(10, first.CompletedCount);
        Assert.InRange(first.GetNodeSnapshot("salida").MeanTimeInSystem, 4, 6);
    }

    [Theory]
    [InlineData("-peso", "negativo")]
    [InlineData("1e300 * 1e300", "número finito")]
    public void ReportsBadDurationsWithContext(string text, string reason)
    {
        var run = new NetworkRun(Definition(text));
        var error = Assert.Throws<InvalidOperationException>(() => run.RunUntil(10));
        Assert.True(run.IsFaulted);
        Assert.Contains("maquina, tiempo de proceso, a los 0 s", error.Message);
        Assert.Contains(reason, error.Message);
    }

    [Fact]
    public void RejectsAnExpressionInADistributionOutsideMachineProcessing()
    {
        var source = new SourceNodeDefinition("entrada", new SourceDefinition(0, new ExpressionDistribution("2"), 1),
            RoutingDefinition.To("salida"));
        Assert.Throws<ArgumentException>(() => new NetworkDefinition(source, new SinkNodeDefinition("salida")).Validate());
    }

    private static NetworkDefinition Definition(string text, int count = 1) => new(
        new SourceNodeDefinition("entrada", new SourceDefinition(0, new ConstantDistribution(10), count), RoutingDefinition.To("maquina")),
        new ProcessorNodeDefinition("maquina", new ProcessorDefinition(new ExpressionDistribution(text)), RoutingDefinition.To("salida"))
        {
            Triggers = new([new("peso = 3")], [])
        },
        new SinkNodeDefinition("salida"));
}
