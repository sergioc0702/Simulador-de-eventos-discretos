using Simulador.Model;
using Simulador.Testing;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class ProductionLineTests
{
    private static ProductionLineDefinition Define(double interval = 10, double service = 4,
        long count = 4, double firstArrival = 0) =>
        new(new SourceDefinition(firstArrival, interval, count), new QueueDefinition(),
            new ProcessorDefinition(service), new SinkDefinition());

    [Fact]
    public void Reference_line_produces_four_outputs_zero_wait_and_forty_percent_utilization()
    {
        var run = new ProductionLineRun(Define());
        Assert.Equal(8, run.RunUntil(40));
        var result = run.GetSnapshot();
        Assert.Equal(4, result.CreatedCount);
        Assert.Equal(4, result.CompletedCount);
        Assert.Equal(0, result.WaitingCount);
        Assert.Equal(0, result.InServiceCount);
        Assert.Equal(0, result.MeanCompletedWaitingTime);
        Assert.Equal(4, result.MeanCompletedTimeInSystem);
        Assert.Equal(16, result.BusyTime);
        Assert.Equal(0.4, result.Utilization);
        Assert.Equal(0, run.PendingEventCount);
        AssertConservation(result);
    }

    [Fact]
    public void Congested_line_is_fifo_and_accounts_for_waiting_and_in_progress_work()
    {
        var run = new ProductionLineRun(Define(interval: 1, service: 3, count: 3));
        run.RunUntil(3);
        var beforeCompletion = run.GetSnapshot();
        Assert.Equal(3, beforeCompletion.CreatedCount);
        Assert.Equal(2, beforeCompletion.WaitingCount);
        Assert.Equal(1, beforeCompletion.CurrentEntityId);
        Assert.Equal(0, beforeCompletion.CompletedCount);
        Assert.Equal(3, beforeCompletion.BusyTime);
        Assert.Equal(1, beforeCompletion.Utilization);
        AssertConservation(beforeCompletion);

        Assert.True(run.Step());
        Assert.Equal(1, run.GetSnapshot().LastCompletedEntityId);
        Assert.Equal(2, run.GetSnapshot().CurrentEntityId);
        AssertConservation(run.GetSnapshot());
        Assert.True(run.Step());
        Assert.Equal(2, run.GetSnapshot().LastCompletedEntityId);
        Assert.Equal(3, run.GetSnapshot().CurrentEntityId);
        run.RunUntil(10);
        var completed = run.GetSnapshot();
        Assert.Equal(3, completed.LastCompletedEntityId);
        Assert.Equal(3, completed.CompletedCount);
        Assert.Equal(2, completed.MeanCompletedWaitingTime);
        Assert.Equal(5, completed.MeanCompletedTimeInSystem);
        Assert.Equal(9, completed.BusyTime);
        Assert.Equal(0.9, completed.Utilization);
        AssertConservation(completed);
    }

    [Fact]
    public void Completion_at_horizon_remains_pending()
    {
        var run = new ProductionLineRun(Define(count: 1));
        run.RunUntil(4);
        Assert.Equal(0, run.GetSnapshot().CompletedCount);
        Assert.Equal(1, run.GetSnapshot().InServiceCount);
        Assert.Equal(4, run.GetSnapshot().BusyTime);
        run.Step();
        Assert.Equal(1, run.GetSnapshot().CompletedCount);
        Assert.Equal(4, run.Now);
    }

    [Fact]
    public void Completion_precedes_arrival_at_same_time()
    {
        var run = new ProductionLineRun(Define(interval: 4, service: 4, count: 2));
        run.Step();
        run.Step();
        var snapshot = run.GetSnapshot();
        Assert.Equal(4, run.Now);
        Assert.Equal(1, snapshot.CreatedCount);
        Assert.Equal(1, snapshot.CompletedCount);
        Assert.Equal(0, snapshot.InServiceCount);
        run.Step();
        Assert.Equal(2, run.GetSnapshot().CurrentEntityId);
        run.RunUntil(9);
        Assert.Equal(0, run.GetSnapshot().MeanCompletedWaitingTime);
    }

    [Fact]
    public void Batch_arrivals_and_zero_processing_are_supported_without_retained_history()
    {
        var run = new ProductionLineRun(Define(interval: 0, service: 0, count: 100));
        run.RunUntil(1);
        var result = run.GetSnapshot();
        Assert.Equal(100, result.CompletedCount);
        Assert.Equal(0, result.BusyTime);
        Assert.Equal(0, result.MeanCompletedTimeInSystem);
        Assert.Equal(0, result.Utilization);
        Assert.Equal(0, run.PendingEventCount);
        AssertConservation(result);
    }

    [Fact]
    public void Empty_source_does_not_schedule_events_and_empty_statistics_are_zero()
    {
        var run = new ProductionLineRun(Define(count: 0));
        Assert.False(run.Step());
        var initial = run.GetSnapshot();
        Assert.Equal(0, initial.Utilization);
        Assert.Equal(0, initial.MeanCompletedWaitingTime);
        Assert.Equal(0, initial.MeanCompletedTimeInSystem);
        Assert.Null(initial.CurrentEntityId);
        Assert.Null(initial.LastCompletedEntityId);
        Assert.Equal(0, run.RunUntil(10));
        AssertConservation(run.GetSnapshot());
    }

    [Fact]
    public void Delayed_source_and_idle_time_are_included_in_utilization_denominator()
    {
        var run = new ProductionLineRun(Define(count: 1, firstArrival: 10));
        run.RunUntil(20);
        Assert.Equal(0.2, run.GetSnapshot().Utilization);
        Assert.Equal(4, run.GetSnapshot().MeanCompletedTimeInSystem);
    }

    [Fact]
    public void Reading_snapshots_does_not_change_accounting()
    {
        var run = new ProductionLineRun(Define(count: 1));
        run.RunUntil(2);
        Assert.Equal(run.GetSnapshot(), run.GetSnapshot());
        Assert.Equal(2, run.GetSnapshot().BusyTime);
        run.RunUntil(10);
        Assert.Equal(4, run.GetSnapshot().BusyTime);
    }

    [Fact]
    public void Shared_definition_creates_independent_runs_and_has_no_mutable_state()
    {
        var definition = Define();
        var first = new ProductionLineRun(definition);
        var second = new ProductionLineRun(definition);
        first.RunUntil(40);
        Assert.Equal(0, second.Now);
        Assert.Equal(0, second.GetSnapshot().CreatedCount);
        second.RunUntil(40);
        Assert.Equal(first.GetSnapshot(), second.GetSnapshot());
        var changed = definition with { Processor = new ProcessorDefinition(8) };
        Assert.Equal(4, definition.Processor.ProcessingTime);
        Assert.Equal(8, changed.Processor.ProcessingTime);
    }

    [Fact]
    public void Invalid_definitions_are_rejected_before_a_run_starts()
    {
        Assert.Throws<ArgumentNullException>(() => new ProductionLineRun(null!));
        Assert.Throws<ArgumentNullException>(() => new ProductionLineRun(Define() with { Queue = null! }));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ProductionLineRun(Define(count: -1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ProductionLineRun(Define(interval: -1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ProductionLineRun(Define(service: double.NaN)));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ProductionLineRun(Define(firstArrival: double.PositiveInfinity)));
    }

    [Fact]
    public void Cancellation_can_resume_without_recreating_entities()
    {
        var run = new ProductionLineRun(Define());
        run.RunUntil(5);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() => run.RunUntil(40, cancellation.Token));
        Assert.Equal(5, run.Now);
        Assert.Equal(1, run.GetSnapshot().CompletedCount);
        run.RunUntil(40);
        Assert.Equal(4, run.GetSnapshot().CompletedCount);
        AssertConservation(run.GetSnapshot());
    }

    [Fact]
    public void Nonfinite_completion_time_faults_without_losing_entity()
    {
        var run = new ProductionLineRun(Define(count: 1, firstArrival: double.MaxValue, service: double.MaxValue));
        Assert.Throws<InvalidOperationException>(() => run.Step());
        Assert.True(run.IsFaulted);
        AssertConservation(run.GetSnapshot());
    }

    [Fact]
    public void Positive_delay_that_cannot_advance_double_clock_is_diagnosed()
    {
        var run = new ProductionLineRun(Define(count: 1, firstArrival: 1e20, service: 1));
        Assert.Throws<InvalidOperationException>(() => run.Step());
        Assert.True(run.IsFaulted);
        AssertConservation(run.GetSnapshot());
    }

    [Fact]
    public void Per_event_stepping_preserves_entities_even_under_congestion()
    {
        var run = new ProductionLineRun(Define(interval: 0.25, service: 2, count: 1000));
        while (run.Step())
        {
            AssertConservation(run.GetSnapshot());
            Assert.InRange(run.PendingEventCount, 0, 2);
        }
        Assert.Equal(1000, run.GetSnapshot().CompletedCount);
        Assert.Equal(0, run.GetSnapshot().WaitingCount);
        Assert.Equal(0, run.GetSnapshot().InServiceCount);
    }

    [Fact]
    public void Finite_large_durations_do_not_overflow_completed_means()
    {
        var run = new ProductionLineRun(Define(interval: 0, service: 4e307, count: 4));
        while (run.Step()) { }
        var state = run.GetSnapshot();
        Assert.True(double.IsFinite(state.MeanCompletedWaitingTime));
        Assert.True(double.IsFinite(state.MeanCompletedTimeInSystem));
        Assert.InRange(state.MeanCompletedWaitingTime / 6e307, 0.999999999999, 1.000000000001);
        Assert.InRange(state.MeanCompletedTimeInSystem / 1e308, 0.999999999999, 1.000000000001);
        AssertConservation(state);
    }

    [Fact]
    public void Overflow_of_subsequent_arrival_preserves_queued_and_active_entities()
    {
        var run = new ProductionLineRun(Define(firstArrival: 1e308, interval: 5e307, service: 6e307, count: 3));
        Assert.True(run.Step());
        Assert.Throws<InvalidOperationException>(() => run.Step());
        var state = run.GetSnapshot();
        Assert.True(run.IsFaulted);
        Assert.Equal(2, state.CreatedCount);
        Assert.Equal(1, state.WaitingCount);
        Assert.Equal(1, state.InServiceCount);
        AssertConservation(state);
        Assert.Throws<InvalidOperationException>(() => run.Step());
        Assert.Throws<InvalidOperationException>(() => run.RunUntil(double.MaxValue));
    }

    [Fact]
    public void Overflow_when_starting_queued_job_preserves_entity_ownership()
    {
        var run = new ProductionLineRun(Define(interval: 0, service: 1e308, count: 2));
        Assert.Throws<InvalidOperationException>(() => run.RunUntil(1.5e308));
        var state = run.GetSnapshot();
        Assert.True(run.IsFaulted);
        Assert.Equal(2, state.CreatedCount);
        Assert.Equal(1, state.CompletedCount);
        Assert.Equal(2, state.CurrentEntityId);
        Assert.Equal(0, state.WaitingCount);
        AssertConservation(state);
        Assert.Throws<InvalidOperationException>(() => run.Step());
        Assert.Throws<InvalidOperationException>(() => run.RunUntil(double.MaxValue));
    }

    private static void AssertConservation(ProductionLineSnapshot state) =>
        Assert.Equal(state.CreatedCount, state.CompletedCount + state.WaitingCount + state.InServiceCount);
}
