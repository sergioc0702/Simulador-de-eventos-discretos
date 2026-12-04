using Simulador.Model;
using Simulador.Testing;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class StatisticsTests
{
    private static SourceNodeDefinition Source(string id, string target, long count, double first = 0, double interval = 0) =>
        new(id, new SourceDefinition(first, interval, count), RoutingDefinition.To(target));
    private static QueueNodeDefinition Queue(string id, string target, int? capacity = null) =>
        new(id, new QueueDefinition(capacity), RoutingDefinition.To(target));
    private static ProcessorNodeDefinition Machine(string id, string target, double service) =>
        new(id, new ProcessorDefinition(service), RoutingDefinition.To(target));

    private static NetworkDefinition PiecewiseQueue()
    {
        var split = new RoutingDefinition(RoutingRule.RoundRobin, new RouteDefinition("a"), new RouteDefinition("b"));
        return new NetworkDefinition(
            new SourceNodeDefinition("fill", new SourceDefinition(0, 0, 2), split),
            Source("batch", "q", 4, first: 2), new QueueNodeDefinition("q", new QueueDefinition(4), split),
            Machine("a", "out", 5), Machine("b", "out", 5), new SinkNodeDefinition("out"));
    }

    [Fact]
    public void Queue_mean_is_time_weighted_and_includes_unfinished_tail_at_horizon()
    {
        var run = new NetworkRun(PiecewiseQueue());
        run.RunUntil(10);
        var queue = run.GetNodeSnapshot("q");
        // Content: 0 in [0,2), 4 in [2,5), 2 in [5,10).
        Assert.Equal(2.2, queue.MeanContent, 12);
        Assert.Equal(4, queue.MaxContent);
        Assert.Equal(2, queue.Content);
        Assert.Equal(2, queue.EmptyTime);
        Assert.Equal(3, queue.FullTime);
        Assert.Equal(8, queue.BlockedTime);
        Assert.Equal(3, queue.MeanWaitingTime); // Only the two queue departures at t=5.
        var stats = run.GetStatistics();
        Assert.Equal(4.2, stats.MeanWorkInProcess, 12);
        Assert.Equal(6, stats.MaxWorkInProcess);
        Assert.Equal(4, stats.WorkInProcess);
        Assert.Equal(0.2, stats.Throughput);
        Assert.True(stats.IsValid);
    }

    [Fact]
    public void Node_content_means_sum_to_global_work_in_process_mean()
    {
        var run = new NetworkRun(PiecewiseQueue());
        run.RunUntil(10);
        var snapshot = run.GetSnapshot();
        Assert.Equal(4.2, snapshot.Statistics.MeanWorkInProcess, 12);
        Assert.Equal(snapshot.Statistics.MeanWorkInProcess, snapshot.Nodes.Sum(node => node.MeanContent), 12);
        Assert.Equal(run.GetStatistics(), snapshot.Statistics);
        Assert.False(snapshot.IsFaulted);
    }

    [Fact]
    public void Repeated_snapshots_and_partial_runs_do_not_change_accumulators()
    {
        var direct = new NetworkRun(PiecewiseQueue());
        var observed = new NetworkRun(PiecewiseQueue());
        direct.RunUntil(10);
        Assert.Equal(4.2, direct.GetStatistics().MeanWorkInProcess, 12);
        foreach (var horizon in new[] { 1d, 3d, 6d, 9d, 10d })
        {
            observed.RunUntil(horizon);
            Assert.Equal(observed.GetStatistics(), observed.GetStatistics());
            foreach (var node in observed.GetSnapshot().Nodes)
                Assert.Equal(node, observed.GetNodeSnapshot(node.Id));
        }
        Assert.Equal(direct.GetStatistics(), observed.GetStatistics());
        Assert.Equal(direct.GetSnapshot().Nodes, observed.GetSnapshot().Nodes);
    }

    [Fact]
    public void Multiple_sinks_are_combined_per_entity_not_by_averaging_sink_means()
    {
        var split = new RoutingDefinition(RoutingRule.RoundRobin, new RouteDefinition("instant"), new RouteDefinition("machine"));
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 0, 3), split),
            Machine("machine", "slow", 3), new SinkNodeDefinition("instant"), new SinkNodeDefinition("slow")));
        run.RunUntil(6);
        Assert.Equal(0, run.GetNodeSnapshot("instant").MeanTimeInSystem);
        Assert.Equal(3, run.GetNodeSnapshot("slow").MeanTimeInSystem);
        Assert.Equal(1, run.GetStatistics().MeanCompletedTimeInSystem);
        Assert.Equal(0, run.GetStatistics().MeanCompletedWaitingTime);
        Assert.Equal(0.5, run.GetStatistics().Throughput);
        Assert.Equal(0.5, run.GetStatistics().MeanWorkInProcess);
        Assert.Equal(2, run.GetStatistics().MaxWorkInProcess);
    }

    [Fact]
    public void Processor_service_blocking_and_idle_times_partition_observation_time()
    {
        var run = new NetworkRun(new NetworkDefinition(Source("s", "q1", 5), Queue("q1", "a"),
            Machine("a", "q2", 1), Queue("q2", "b", 1), Machine("b", "out", 10), new SinkNodeDefinition("out")));
        run.RunUntil(52);
        var machine = run.GetNodeSnapshot("a");
        Assert.Equal(5, machine.BusyTime);
        Assert.Equal(26, machine.BlockedTime);
        Assert.Equal(21, machine.IdleTime);
        Assert.Equal(52, machine.BusyTime + machine.BlockedTime + machine.IdleTime);
        Assert.Equal(31d / 52, machine.MeanContent, 12);
        Assert.Equal(machine.IdleTime, machine.EmptyTime);
        Assert.Equal(0, machine.FullTime); // FullTime is defined for finite queues only.
    }

    [Fact]
    public void Source_block_time_is_measured_without_treating_it_as_queue_wait()
    {
        var run = new NetworkRun(new NetworkDefinition(Source("s", "q", 4), Queue("q", "m", 1),
            Machine("m", "out", 0.5), new SinkNodeDefinition("out")));
        run.RunUntil(4);
        var source = run.GetNodeSnapshot("s");
        Assert.Equal(1, source.BlockedTime);
        Assert.Equal(0.25, source.MeanContent);
        Assert.Equal(0.375, run.GetStatistics().MeanCompletedWaitingTime);
        Assert.Equal(1.125, run.GetStatistics().MeanCompletedTimeInSystem);
        Assert.Equal(4.5 / 4, run.GetStatistics().MeanWorkInProcess);
    }

    [Fact]
    public void Stalled_run_extends_current_states_through_horizon_without_new_events()
    {
        var run = new NetworkRun(new NetworkDefinition(Source("sa", "a", 1), Source("sb", "b", 1),
            Machine("a", "b", 1), Machine("b", "a", 1)));
        run.RunUntil(10);
        Assert.True(run.IsStalled);
        var a = run.GetNodeSnapshot("a");
        Assert.Equal(1, a.BusyTime);
        Assert.Equal(9, a.BlockedTime);
        Assert.Equal(0, a.IdleTime);
        Assert.Equal(1, a.MeanContent);
        Assert.Equal(2, run.GetStatistics().MeanWorkInProcess);
        Assert.Equal(0, run.GetStatistics().Throughput);
    }

    [Fact]
    public void Zero_duration_observation_has_zero_means_but_retains_instantaneous_maximum()
    {
        var run = new NetworkRun(new NetworkDefinition(Source("s", "out", 1), new SinkNodeDefinition("out")));
        Assert.True(run.GetStatistics().IsValid);
        run.Step();
        Assert.Equal(0, run.Now);
        Assert.Equal(1, run.CompletedCount);
        Assert.Equal(1, run.GetStatistics().MaxWorkInProcess);
        Assert.Equal(0, run.GetStatistics().MeanWorkInProcess);
        Assert.Equal(0, run.GetStatistics().Throughput);
        Assert.Equal(1, run.GetNodeSnapshot("s").MaxContent);
        Assert.Equal(0, run.GetNodeSnapshot("s").MeanContent);
    }

    [Fact]
    public void Very_large_finite_times_do_not_overflow_weighted_content()
    {
        var run = new NetworkRun(new NetworkDefinition(Source("fill", "m", 1), Source("batch", "q", 4, first: 1e308),
            Queue("q", "m", 4), Machine("m", "out", double.MaxValue), new SinkNodeDefinition("out")));
        run.RunUntil(1.7e308);
        Assert.Equal(4 * 7d / 17, run.GetNodeSnapshot("q").MeanContent, 12);
        Assert.Equal(1 + 4 * 7d / 17, run.GetStatistics().MeanWorkInProcess, 12);
        Assert.True(double.IsFinite(run.GetNodeSnapshot("q").FullTime));
        Assert.True(double.IsFinite(run.GetNodeSnapshot("q").BlockedTime));
    }

    [Fact]
    public void Cancellation_preserves_statistics_and_resuming_matches_uninterrupted_run()
    {
        var definition = PiecewiseQueue();
        var run = new NetworkRun(definition);
        var control = new NetworkRun(definition);
        run.RunUntil(3);
        var previous = run.GetSnapshot();
        Assert.Equal(6, previous.Statistics.WorkInProcess);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() => run.RunUntil(10, cancellation.Token));
        Assert.Equal(previous.Statistics, run.GetStatistics());
        Assert.Equal(previous.Nodes, run.GetSnapshot().Nodes);
        run.RunUntil(10);
        control.RunUntil(10);
        Assert.Equal(control.GetStatistics(), run.GetStatistics());
    }

    [Fact]
    public void Faulted_run_marks_aggregated_statistics_as_diagnostic_only()
    {
        var run = new NetworkRun(new NetworkDefinition(Source("s", "m", 1),
            Machine("m", "out", double.MaxValue), new SinkNodeDefinition("out")));
        // The first arrival can be represented; a second service start at a huge timestamp cannot.
        var failed = new NetworkRun(new NetworkDefinition(Source("s", "m", 1, first: double.MaxValue),
            Machine("m", "out", double.MaxValue), new SinkNodeDefinition("out")));
        Assert.Throws<InvalidOperationException>(() => failed.Step());
        Assert.False(failed.GetStatistics().IsValid);
        Assert.True(failed.GetSnapshot().IsFaulted);
        Assert.True(run.GetStatistics().IsValid);
    }

    [Fact]
    public void Line_adapter_exposes_queue_and_system_statistics_without_changing_reference_results()
    {
        var run = new ProductionLineRun(new ProductionLineDefinition(new SourceDefinition(0, 10, 4),
            new QueueDefinition(), new ProcessorDefinition(4), new SinkDefinition()));
        run.RunUntil(40);
        var state = run.GetSnapshot();
        Assert.Equal(4, state.CompletedCount);
        Assert.Equal(0, state.MeanWaitingCount);
        Assert.Equal(1, state.MaxWaitingCount);
        Assert.Equal(0.4, state.MeanWorkInProcess, 12);
        Assert.Equal(1, state.MaxWorkInProcess);
        Assert.Equal(0.1, state.Throughput);
        Assert.Equal(24, state.IdleTime);
        Assert.Equal(40, state.QueueEmptyTime);
        Assert.Equal(0, state.QueueFullTime);
        Assert.Equal(0, state.SourceBlockedTime);
        Assert.True(state.StatisticsAreValid);
        Assert.False(state.ThroughputOverflowed);
    }

    [Fact]
    public void Brief_occupancy_is_preserved_after_a_very_long_empty_tail()
    {
        var run = new NetworkRun(new NetworkDefinition(Source("s", "m", 1), Machine("m", "out", 1),
            new SinkNodeDefinition("out")));
        run.RunUntil(1e17);
        Assert.Equal(1e-17, run.GetStatistics().MeanWorkInProcess);
        Assert.Equal(1e-17, run.GetNodeSnapshot("m").MeanContent);
        Assert.Equal(1, run.GetNodeSnapshot("m").BusyTime);
    }

    [Fact]
    public void Representable_subnormal_mean_is_not_lost_by_dividing_time_first()
    {
        var run = new NetworkRun(new NetworkDefinition(Source("s", "q", 1000), Queue("q", "m"),
            Machine("m", "out", 1e-20), new SinkNodeDefinition("out")));
        run.RunUntil(1e308);
        // Total entity-time ≈ 5.005e-15, divided by 1e308, is small but still representable.
        Assert.InRange(run.GetStatistics().MeanWorkInProcess, 4e-323, 6e-323);
        Assert.InRange(run.GetNodeSnapshot("q").MeanContent, 4e-323, 6e-323);
    }

    [Fact]
    public void Unrepresentable_throughput_is_flagged_without_faulting_or_clamping()
    {
        var run = new NetworkRun(new NetworkDefinition(Source("s", "out", 1), new SinkNodeDefinition("out")));
        run.RunUntil(double.Epsilon);
        var stats = run.GetStatistics();
        Assert.True(double.IsPositiveInfinity(stats.Throughput));
        Assert.True(stats.ThroughputOverflowed);
        Assert.False(stats.IsValid);
        Assert.False(run.IsFaulted);
        Assert.Equal(1, run.CompletedCount);
    }

    [Fact]
    public void Line_adapter_preserves_statistics_validity_flags()
    {
        var run = new ProductionLineRun(new ProductionLineDefinition(new SourceDefinition(0, 0, 1),
            new QueueDefinition(), new ProcessorDefinition(0), new SinkDefinition()));
        run.RunUntil(double.Epsilon);
        Assert.True(run.GetSnapshot().ThroughputOverflowed);
        Assert.False(run.GetSnapshot().StatisticsAreValid);
        Assert.False(run.IsFaulted);
    }

    [Fact]
    public void No_arrivals_still_measure_idle_and_empty_time_through_horizon()
    {
        var run = new NetworkRun(new NetworkDefinition(Source("s", "q", 0), Queue("q", "m", 1),
            Machine("m", "out", 4), new SinkNodeDefinition("out")));
        run.RunUntil(10);
        Assert.Equal(10, run.GetNodeSnapshot("q").EmptyTime);
        Assert.Equal(0, run.GetNodeSnapshot("q").FullTime);
        Assert.Equal(10, run.GetNodeSnapshot("m").IdleTime);
        Assert.Equal(0, run.GetStatistics().MeanWorkInProcess);
        Assert.Equal(0, run.GetStatistics().MaxWorkInProcess);
        Assert.Equal(0, run.GetStatistics().Throughput);
        Assert.True(run.GetStatistics().IsValid);
    }
}
