using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class WalkingOperatorRunTests
{
    [Fact]
    public async Task Runs_take_the_walk_from_the_layout()
    {
        // The group is 8 m from the machine and walks at 2 m/s: the part waits 4 s, then 2 s of work.
        SimulationProject Project(double? speed) => new("Personal", new NetworkDefinition(
                new SourceNodeDefinition("s", new SourceDefinition(0, 1000, 1), RoutingDefinition.To("m")),
                new ProcessorNodeDefinition("m", new ProcessorDefinition(2) { Operators = new OperatorUse("gente") }, RoutingDefinition.To("out")),
                new OperatorPoolNodeDefinition("gente", new OperatorPoolDefinition(1, speed)),
                new SinkNodeDefinition("out")), new RunSettings(50),
            new ProjectLayout([new("s", new(2, 2)), new("m", new(12, 2)), new("gente", new(12, 10)), new("out", new(22, 2))]));
        var walking = await new ProjectRunner().RunAsync(Project(2));
        Assert.Equal(6, walking.Snapshot.Statistics.MeanCompletedTimeInSystem, 12);
        Assert.Equal(8, walking.Snapshot.Nodes.Single(node => node.Id == "gente").Distance, 12);
        var still = await new ProjectRunner().RunAsync(Project(null));
        Assert.Equal(2, still.Snapshot.Statistics.MeanCompletedTimeInSystem, 12);
        Assert.True(PlantGeometry.UsesDistances(Project(2).Network));
        Assert.False(PlantGeometry.UsesDistances(Project(null).Network));
    }
}
