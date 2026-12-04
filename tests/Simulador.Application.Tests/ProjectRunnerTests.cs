using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class ProjectRunnerTests
{
    [Fact]
    public async Task Horizon_can_complete_with_work_remaining()
    {
        var project = new SimulationProject("Parcial", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 10, 4), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(4), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")), new RunSettings(2));
        var result = await new ProjectRunner().RunAsync(project);
        Assert.Equal(ExecutionStatus.Completed, result.Status);
        Assert.Equal(2, result.Snapshot.Time);
        Assert.Equal(1, result.Snapshot.Statistics.WorkInProcess);
    }

    [Fact]
    public async Task Instantaneous_cycle_returns_fault_diagnostics_instead_of_crashing_host()
    {
        var project = new SimulationProject("Ciclo", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 0, 1), RoutingDefinition.To("a")),
            new QueueNodeDefinition("a", new QueueDefinition(), RoutingDefinition.To("b")),
            new QueueNodeDefinition("b", new QueueDefinition(), RoutingDefinition.To("a"))),
            new RunSettings(10, MaxTransfersAtSameTime: 10));
        var result = await new ProjectRunner().RunAsync(project);
        Assert.Equal(ExecutionStatus.Faulted, result.Status);
        Assert.True(result.Snapshot.IsFaulted);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public async Task Simultaneous_event_limit_returns_fault_diagnostics_instead_of_throwing()
    {
        var project = new SimulationProject("Límite", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 0, 2), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")), new RunSettings(1, MaxEventsAtSameTime: 1));
        var result = await new ProjectRunner().RunAsync(project);
        Assert.Equal(ExecutionStatus.Faulted, result.Status);
        Assert.True(result.Snapshot.IsFaulted);
        Assert.Equal(1, result.Snapshot.CompletedCount);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public async Task Each_execution_starts_from_a_fresh_run()
    {
        var project = new SimulationProject("Límite", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 0, 2), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")), new RunSettings(1, MaxEventsAtSameTime: 1));
        var runner = new ProjectRunner();
        var first = await runner.RunAsync(project);
        var second = await runner.RunAsync(project);
        Assert.Equal(first.Snapshot.CreatedCount, second.Snapshot.CreatedCount);
        Assert.Equal(first.Snapshot.CompletedCount, second.Snapshot.CompletedCount);
    }

    [Fact]
    public async Task Precancelled_execution_does_not_start()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var project = new SimulationProject("Vacío", new NetworkDefinition(), new RunSettings(1));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new ProjectRunner().RunAsync(project, cancellation.Token));
    }
}
