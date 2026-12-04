using Simulador.Engine;
using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class AdvanceTests
{
    [Fact]
    public void Advance_stops_at_the_event_limit_or_before_the_horizon_without_moving_the_clock()
    {
        var simulation = new Simulation();
        Assert.Equal(double.PositiveInfinity, simulation.NextEventTime);
        foreach (var time in new[] { 1.0, 2, 3, 5 }) simulation.Schedule(time, _ => { });
        Assert.Equal(1, simulation.NextEventTime);
        Assert.Equal(2, simulation.Advance(10, 2));
        Assert.Equal(2, simulation.Now);
        Assert.Equal(3, simulation.NextEventTime);
        Assert.Equal(1, simulation.Advance(5, 10)); // the event at 5 is not before the horizon
        Assert.Equal(3, simulation.Now);
        Assert.Equal(0, simulation.Advance(5, 10));
        Assert.Equal(3, simulation.Now);
        Assert.Throws<ArgumentOutOfRangeException>(() => simulation.Advance(5, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => simulation.Advance(2, 1));
    }

    [Fact]
    public void Advance_observes_cancellation_between_events()
    {
        var simulation = new Simulation();
        simulation.Schedule(1, _ => { });
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        Assert.Throws<OperationCanceledException>(() => simulation.Advance(10, 5, cancelled.Token));
        Assert.Equal(1, simulation.PendingCount);
    }

    [Fact]
    public void Running_in_slices_and_steps_gives_the_same_run_as_one_call()
    {
        static NetworkRun Create() => new(new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, new ExponentialDistribution(3), long.MaxValue), RoutingDefinition.To("q")),
            new QueueNodeDefinition("q", new QueueDefinition(5), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(new ExponentialDistribution(2.8)), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")), seed: 7);
        var whole = Create();
        whole.RunUntil(5000);
        var sliced = Create();
        for (var i = 0; i < 25; i++) Assert.True(sliced.Step());
        while (sliced.Advance(5000, 97) == 97) _ = sliced.GetSnapshot();
        Assert.True(sliced.NextEventTime >= 5000);
        sliced.RunUntil(5000);
        Assert.Equal(whole.EventCount, sliced.EventCount);
        var (a, b) = (whole.GetSnapshot(), sliced.GetSnapshot());
        Assert.Equal(a.CompletedCount, b.CompletedCount);
        Assert.Equal(a.Statistics, b.Statistics);
        Assert.Equal(a.Nodes, b.Nodes);
    }
}
