using Simulador.Application;
using Simulador.Engine;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class ProjectServiceTests
{
    [Fact]
    public void Store_dependency_cannot_be_null()
    {
        Assert.Throws<ArgumentNullException>(() => new ProjectService(null!));
    }

    [Fact]
    public void Creating_a_run_applies_limits_and_does_not_reuse_runtime_state()
    {
        var service = new ProjectService(new JsonProjectStore());
        var project = new SimulationProject("Límite", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 0, 2), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")), new RunSettings(1, MaxEventsAtSameTime: 1));
        var first = service.CreateRun(project);
        var second = service.CreateRun(project);
        Assert.Throws<SimulationLimitExceededException>(() => first.RunUntil(project.Run.Horizon));
        Assert.Equal(1, first.CompletedCount);
        Assert.Equal(0, second.CreatedCount);
        Assert.Equal(0, second.Now);
        Assert.False(second.IsFaulted);
    }
}
