using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class BlockedFractionTests
{
    [Theory]
    [InlineData(0, 8d / 12)]
    [InlineData(4, 6d / 8)]
    public async Task MeasuresBlockedTimeAfterWarmUpAndSummarizesReplications(double warmUp, double expected)
    {
        var project = new SimulationProject("Línea bloqueada", new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 0, 3), RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("rapida")),
            new ProcessorNodeDefinition("rapida", new ProcessorDefinition(1), RoutingDefinition.To("lenta")),
            new ProcessorNodeDefinition("lenta", new ProcessorDefinition(5), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")), new RunSettings(12) { WarmUp = warmUp, Replications = 3 });
        var result = await new ProjectRunner().RunAsync(project);
        Assert.Equal(ExecutionStatus.Completed, result.Status);
        var experiment = result.Experiment!;
        Assert.All(experiment.Replications, replication =>
        {
            var nodes = replication.Window.Nodes;
            Assert.Equal(expected, nodes.Single(node => node.Id == "rapida").BlockedFraction, 10);
            Assert.Equal(0, nodes.Single(node => node.Id == "lenta").BlockedFraction);
            Assert.True(double.IsNaN(nodes.Single(node => node.Id == "cola").BlockedFraction));
        });
        var blocked = experiment.Summary.Nodes.Single(node => node.Id == "rapida").BlockedFraction;
        Assert.Equal(expected, blocked.Mean, 10);
        Assert.Equal(0, blocked.HalfWidth);
    }
}
