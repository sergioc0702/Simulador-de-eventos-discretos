using Simulador.Engine;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class SimulationTests
{
    [Fact]
    public void Empty_simulation_starts_at_zero_and_step_does_nothing()
    {
        var simulation = new Simulation();
        Assert.Equal(0, simulation.Now);
        Assert.Equal(0, simulation.PendingCount);
        Assert.False(simulation.Step());
        Assert.Equal(0, simulation.ProcessedCount);
    }

    [Fact]
    public void Events_are_ordered_by_time_then_priority_then_insertion()
    {
        var simulation = new Simulation();
        var trace = new List<string>();
        simulation.Schedule(3, _ => trace.Add("later"), -100);
        simulation.Schedule(1, _ => trace.Add("last"), 2);
        simulation.Schedule(1, _ => trace.Add("first"), -1);
        simulation.Schedule(1, _ => trace.Add("second"), -1);
        simulation.RunUntil(4);
        Assert.Equal(new[] { "first", "second", "last", "later" }, trace);
        Assert.Equal(4, simulation.ProcessedCount);
        Assert.Equal(0, simulation.PendingCount);
    }

    [Fact]
    public void Step_executes_one_event_and_callback_can_schedule_another()
    {
        var simulation = new Simulation();
        simulation.Schedule(2, s => s.Schedule(5, _ => { }));
        Assert.True(simulation.Step());
        Assert.Equal(2, simulation.Now);
        Assert.Equal(1, simulation.PendingCount);
        Assert.Equal(1, simulation.ProcessedCount);
        Assert.True(simulation.Step());
        Assert.Equal(5, simulation.Now);
        Assert.False(simulation.Step());
    }

    [Fact]
    public void Horizon_is_exclusive_and_run_can_resume()
    {
        var simulation = new Simulation();
        simulation.Schedule(5, _ => { });
        Assert.Equal(0, simulation.RunUntil(5));
        Assert.Equal(5, simulation.Now);
        Assert.Equal(1, simulation.PendingCount);
        Assert.Equal(1, simulation.RunUntil(6));
        Assert.Equal(6, simulation.Now);
    }

    [Fact]
    public void Empty_run_advances_clock_and_rejects_scheduling_in_elapsed_time()
    {
        var simulation = new Simulation();
        simulation.RunUntil(8);
        Assert.Equal(8, simulation.Now);
        Assert.Throws<ArgumentOutOfRangeException>(() => simulation.Schedule(7, _ => { }));
        Assert.Throws<ArgumentOutOfRangeException>(() => simulation.RunUntil(7));
        simulation.Schedule(8, _ => { });
        Assert.True(simulation.Step());
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Invalid_times_are_rejected_without_mutating_state(double time)
    {
        var simulation = new Simulation();
        Assert.Throws<ArgumentOutOfRangeException>(() => simulation.Schedule(time, _ => { }));
        Assert.Throws<ArgumentOutOfRangeException>(() => simulation.RunUntil(time));
        Assert.Equal(0, simulation.Now);
        Assert.Equal(0, simulation.PendingCount);
    }

    [Fact]
    public void Null_callback_is_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => new Simulation().Schedule(0, null!));
    }

    [Fact]
    public void Precancelled_execution_preserves_clock_and_pending_event()
    {
        var simulation = new Simulation();
        simulation.Schedule(1, _ => { });
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() => simulation.RunUntil(10, cancellation.Token));
        Assert.Throws<OperationCanceledException>(() => simulation.Step(cancellation.Token));
        Assert.Equal(0, simulation.Now);
        Assert.Equal(1, simulation.PendingCount);
        Assert.False(simulation.IsFaulted);
        Assert.Equal(1, simulation.RunUntil(10));
    }

    [Fact]
    public void Cancellation_during_run_stops_between_callbacks_and_allows_resume()
    {
        var simulation = new Simulation();
        using var cancellation = new CancellationTokenSource();
        simulation.Schedule(1, _ => cancellation.Cancel());
        simulation.Schedule(2, _ => { });
        Assert.Throws<OperationCanceledException>(() => simulation.RunUntil(10, cancellation.Token));
        Assert.Equal(1, simulation.Now);
        Assert.Equal(1, simulation.ProcessedCount);
        Assert.Equal(1, simulation.PendingCount);
        Assert.Equal(1, simulation.RunUntil(10));
    }

    [Fact]
    public void Zero_time_limit_survives_multiple_step_calls()
    {
        var simulation = new Simulation(new SimulationOptions { MaxEventsAtSameTime = 3 });
        Action<Simulation> repeat = null!;
        repeat = s => s.Schedule(s.Now, repeat);
        simulation.Schedule(0, repeat);
        for (var i = 0; i < 3; i++) Assert.True(simulation.Step());
        Assert.Throws<SimulationLimitExceededException>(() => simulation.Step());
        Assert.Equal(3, simulation.ProcessedCount);
        Assert.Equal(1, simulation.PendingCount);
        Assert.True(simulation.IsFaulted);
    }

    [Fact]
    public void Zero_time_limit_is_reset_when_simulated_time_advances()
    {
        var simulation = new Simulation(new SimulationOptions { MaxEventsAtSameTime = 1 });
        simulation.Schedule(1, _ => { });
        simulation.Schedule(2, _ => { });
        Assert.Equal(2, simulation.RunUntil(3));
        Assert.False(simulation.IsFaulted);
    }

    [Fact]
    public void Nonpositive_limit_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Simulation(new SimulationOptions { MaxEventsAtSameTime = 0 }));
    }

    [Fact]
    public void Callback_failure_is_propagated_and_simulation_cannot_resume()
    {
        var simulation = new Simulation();
        var failure = new InvalidOperationException("callback failed");
        simulation.Schedule(1, _ => throw failure);
        simulation.Schedule(2, _ => { });
        Assert.Same(failure, Assert.Throws<InvalidOperationException>(() => simulation.RunUntil(3)));
        Assert.True(simulation.IsFaulted);
        Assert.Equal(1, simulation.Now);
        Assert.Equal(0, simulation.ProcessedCount);
        Assert.Equal(1, simulation.PendingCount);
        Assert.Throws<InvalidOperationException>(() => simulation.Step());
        Assert.Throws<InvalidOperationException>(() => simulation.RunUntil(3));
        Assert.Throws<InvalidOperationException>(() => simulation.Schedule(3, _ => { }));
    }

    [Fact]
    public void Recursive_execution_is_rejected()
    {
        var simulation = new Simulation();
        simulation.Schedule(1, s => s.RunUntil(3));
        Assert.Throws<InvalidOperationException>(() => simulation.RunUntil(4));
        Assert.True(simulation.IsFaulted);
    }

    [Fact]
    public void Simulations_have_independent_clocks_and_queues()
    {
        var first = new Simulation();
        var second = new Simulation();
        first.Schedule(5, _ => { });
        first.RunUntil(10);
        Assert.Equal(0, second.Now);
        Assert.Equal(0, second.PendingCount);
        Assert.Equal(0, second.ProcessedCount);
    }

    [Fact]
    public void Repeated_runs_reproduce_identical_trace()
    {
        static (double Time, int Id)[] Trace()
        {
            var simulation = new Simulation();
            var random = new Random(42);
            var trace = new List<(double, int)>();
            for (var i = 0; i < 1000; i++)
            {
                var id = i;
                simulation.Schedule(random.Next(0, 20), s => trace.Add((s.Now, id)), i % 3);
            }
            simulation.RunUntil(20);
            return trace.ToArray();
        }
        var expected = Trace();
        for (var i = 0; i < 20; i++) Assert.Equal(expected, Trace());
    }

    [Fact]
    public void Callback_can_insert_higher_priority_event_at_current_time()
    {
        var simulation = new Simulation();
        var trace = new List<string>();
        simulation.Schedule(1, s =>
        {
            trace.Add("running");
            s.Schedule(s.Now, _ => trace.Add("inserted"), -1);
        });
        simulation.Schedule(1, _ => trace.Add("waiting"));
        simulation.RunUntil(2);
        Assert.Equal(new[] { "running", "inserted", "waiting" }, trace);
    }

    [Fact]
    public void Cancellation_by_last_callback_prevents_advancing_to_horizon()
    {
        var simulation = new Simulation();
        using var cancellation = new CancellationTokenSource();
        simulation.Schedule(1, _ => cancellation.Cancel());
        Assert.Throws<OperationCanceledException>(() => simulation.RunUntil(10, cancellation.Token));
        Assert.Equal(1, simulation.Now);
        Assert.Equal(0, simulation.PendingCount);
        Assert.False(simulation.IsFaulted);
        Assert.Equal(0, simulation.RunUntil(10));
        Assert.Equal(10, simulation.Now);
    }

    [Fact]
    public void Same_time_limit_persists_across_step_run_and_cancelled_invocations()
    {
        var simulation = new Simulation(new SimulationOptions { MaxEventsAtSameTime = 2 });
        for (var i = 0; i < 3; i++) simulation.Schedule(0, _ => { });
        Assert.True(simulation.Step());
        Assert.Equal(0, simulation.RunUntil(0));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() => simulation.RunUntil(1, cancellation.Token));
        Assert.Throws<SimulationLimitExceededException>(() => simulation.RunUntil(1));
        Assert.Equal(2, simulation.ProcessedCount);
        Assert.Equal(1, simulation.PendingCount);
        Assert.True(simulation.IsFaulted);
    }

    [Fact]
    public void Cancellation_exception_thrown_by_callback_is_a_fault()
    {
        var simulation = new Simulation();
        var failure = new OperationCanceledException();
        simulation.Schedule(1, _ => throw failure);
        Assert.Same(failure, Assert.Throws<OperationCanceledException>(() => simulation.RunUntil(2)));
        Assert.True(simulation.IsFaulted);
        Assert.Equal(0, simulation.ProcessedCount);
        Assert.Throws<InvalidOperationException>(() => simulation.Step());
    }
}
