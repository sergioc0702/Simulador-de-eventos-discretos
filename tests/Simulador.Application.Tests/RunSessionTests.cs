using System.Text.Json;
using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class RunSessionTests
{
    private static readonly JsonSerializerOptions Json = new() { NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals };

    private static SimulationProject Line(double horizon = 2000, double warmUp = 0, int replications = 1) => new("Línea", new NetworkDefinition(
        new SourceNodeDefinition("s", new SourceDefinition(0, new ExponentialDistribution(3), long.MaxValue), RoutingDefinition.To("q")),
        new QueueNodeDefinition("q", new QueueDefinition(5), RoutingDefinition.To("m")),
        new ProcessorNodeDefinition("m", new ProcessorDefinition(new ExponentialDistribution(2.8)), RoutingDefinition.To("out")),
        new SinkNodeDefinition("out")), new RunSettings(horizon, Seed: 11) { WarmUp = warmUp, Replications = replications });

    private static void SameResult(ExecutionResult expected, ExecutionResult actual)
    {
        Assert.Equal(expected.Status, actual.Status);
        Assert.Equal(JsonSerializer.Serialize(expected.Snapshot, Json), JsonSerializer.Serialize(actual.Snapshot, Json));
        Assert.Equal(JsonSerializer.Serialize(expected.Experiment, Json), JsonSerializer.Serialize(actual.Experiment, Json));
    }

    [Fact]
    public async Task FinishingPublishesTheRecordedActivity()
    {
        var session = new RunSession(Line(horizon: 100));
        Assert.Null(session.Recording);
        Assert.Equal(RunStop.Finished, await session.RunAsync());
        var spans = session.Recording!.Activity("m");
        Assert.NotEmpty(spans);
        Assert.Equal(100, spans[^1].End);
    }

    [Fact]
    public async Task PublishedRecordingStaysUnchangedWhenTheRunResumes()
    {
        var session = new RunSession(Line(horizon: 100)) { Speed = 1 };
        Assert.Equal(RunStop.Paused, await session.StepAsync());
        var recorded = session.Recording!;
        var passages = recorded.Passages.ToArray();
        using var pause = new CancellationTokenSource();
        var resumed = session.RunAsync(pause.Token);
        Assert.Null(session.Recording);
        pause.Cancel();
        Assert.Equal(RunStop.Paused, await resumed);
        session.Speed = null;
        Assert.Equal(RunStop.Finished, await session.RunAsync());
        Assert.Equal(passages, recorded.Passages);
        Assert.True(session.Recording!.Passages.Count > passages.Length);
    }

    [Fact]
    public void EngineRunsAreUnrecordedUnlessExplicitlyEnabled()
    {
        var run = new Simulador.Engine.NetworkRun(Line(horizon: 100).Network);
        run.RunUntil(100);
        Assert.True(run.CompletedCount > 0);
        Assert.Null(run.Recording);
    }

    [Fact]
    public async Task A_new_session_shows_the_plant_at_zero()
    {
        var session = new RunSession(Line());
        Assert.Equal(RunSessionState.Ready, session.State);
        Assert.Equal(0, session.Now);
        Assert.Equal(0, session.EventCount);
        Assert.Equal(0, session.Latest.CreatedCount);
        Assert.Equal(RunStop.Paused, await session.StepAsync());
        Assert.Equal(RunSessionState.Paused, session.State);
        Assert.Equal(1, session.EventCount);
        Assert.Equal(1, session.Latest.CreatedCount); // the first arrival is at 0
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(150, 1)]
    [InlineData(150, 4)]
    public async Task Pauses_and_steps_give_the_same_result_as_one_run(double warmUp, int replications)
    {
        var project = Line(warmUp: warmUp, replications: replications);
        var expected = await new ProjectRunner().RunAsync(project);
        var session = new RunSession(project, TimeSpan.Zero);
        // Steps cross the warm-up at 150 s, then a pause requested before running, then the rest.
        while (session.Now < 200) Assert.Equal(RunStop.Paused, await session.StepAsync());
        using (var pause = new CancellationTokenSource())
        {
            pause.Cancel();
            Assert.Equal(RunStop.Paused, await session.RunAsync(pause.Token));
        }
        Assert.Equal(RunStop.Finished, await session.RunAsync());
        Assert.Equal(RunSessionState.Finished, session.State);
        Assert.Equal(2000, session.Now);
        Assert.Equal(1, session.Progress);
        SameResult(expected, await session.FinishAsync());
    }

    [Fact]
    public async Task Pausing_while_running_keeps_the_result()
    {
        var project = Line(horizon: 400_000);
        var expected = await new ProjectRunner().RunAsync(project);
        var session = new RunSession(project, TimeSpan.Zero);
        using var pause = new CancellationTokenSource();
        var running = session.RunAsync(pause.Token);
        await Task.Delay(20);
        pause.Cancel();
        var stop = await running;
        if (stop == RunStop.Paused)
        {
            Assert.True(session.Now < 400_000);
            Assert.True(session.CanAdvance);
            Assert.Equal(RunStop.Finished, await session.RunAsync());
        }
        SameResult(expected, await session.FinishAsync());
    }

    [Fact]
    public async Task Running_at_a_chosen_speed_draws_instants_and_keeps_the_result()
    {
        var project = Line();
        var expected = await new ProjectRunner().RunAsync(project);
        var session = new RunSession(project) { Speed = 2_000 };
        var seen = new List<double>();
        var running = session.RunAsync();
        while (!running.IsCompleted)
        {
            seen.Add(session.Motion.Time);
            await Task.Delay(5);
        }
        Assert.Equal(RunStop.Finished, await running);
        Assert.True(seen.Count(time => time is > 0 and < 2000) >= 2, string.Join(", ", seen)); // leaves room for several frames even when the test workers are busy
        Assert.Equal(seen.Order(), seen); // never goes back
        SameResult(expected, await session.FinishAsync());
    }

    [Theory]
    [InlineData(null)]
    [InlineData(50_000.0)]
    public async Task Stop_at_pauses_exactly_there_also_across_the_warm_up(double? speed)
    {
        var project = Line(warmUp: 150, replications: 2);
        var expected = await new ProjectRunner().RunAsync(project);
        var session = new RunSession(project) { Speed = speed };
        Assert.Equal(RunStop.Paused, await session.RunAsync(stopAt: 100));
        Assert.Equal(100, session.Now);
        Assert.Equal(100, session.Motion.Time);
        Assert.Equal(RunStop.Paused, await session.RunAsync(stopAt: 700.25));
        Assert.Equal(700.25, session.Now);
        Assert.Equal(RunStop.Paused, await session.StepAsync());
        Assert.Equal(RunStop.Finished, await session.RunAsync(stopAt: 500)); // already past: runs to the horizon
        SameResult(expected, await session.FinishAsync());
        Assert.Equal(RunStop.Finished, await new RunSession(project).RunAsync(stopAt: 5000));
    }

    private sealed class DelayedClock : TimeProvider
    {
        public Action? AfterDelay { get; set; }
        private int _reads;
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp()
        {
            if (++_reads == 1) return 0;
            AfterDelay?.Invoke();
            return 200;
        }
    }

    [Fact]
    public async Task Delayed_frame_cannot_jump_hundreds_of_seconds_before_slowing_down()
    {
        var project = Line(horizon: 1000);
        var clock = new DelayedClock();
        var session = new RunSession(project) { Speed = 2000, Clock = clock };
        using var pause = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        clock.AfterDelay = () =>
        {
            if (session.Now == 0) return;
            session.Speed = 100;
            pause.Cancel();
        };
        Assert.Equal(RunStop.Paused, await session.RunAsync(pause.Token));
        Assert.InRange(session.Now, 1, 67);
        clock.AfterDelay = null;
        session.Speed = null;
        Assert.Equal(RunStop.Finished, await session.RunAsync());
        SameResult(await new ProjectRunner().RunAsync(project), await session.FinishAsync());
    }

    [Fact]
    public async Task Changing_the_speed_while_running_continues_without_jumping()
    {
        var project = Line(horizon: 1000);
        var expected = await new ProjectRunner().RunAsync(project);
        var session = new RunSession(project) { Speed = 2000 };
        var running = session.RunAsync();
        await Task.Delay(100);
        var before = session.Now;
        session.Speed = 100;
        await Task.Delay(100);
        Assert.True(session.Now >= before);
        Assert.True(session.Now < before + 100, $"{before} → {session.Now}"); // 100× for 0,1 s is about 10 s
        session.Speed = null;
        Assert.Equal(RunStop.Finished, await running);
        SameResult(expected, await session.FinishAsync());
    }

    [Fact]
    public async Task Without_pictures_only_the_end_is_published()
    {
        var project = Line(horizon: 200_000);
        var session = new RunSession(project, TimeSpan.Zero) { Publishes = false };
        var running = session.RunAsync();
        while (!running.IsCompleted)
        {
            Assert.True(session.Now is 0 or 200_000, session.Now.ToString()); // nothing in between
            await Task.Delay(1);
        }
        Assert.Equal(RunStop.Finished, await running);
        Assert.Equal(200_000, session.Now);
        SameResult(await new ProjectRunner().RunAsync(project), await session.FinishAsync());
    }

    [Fact]
    public async Task A_step_at_the_horizon_finishes_exactly_there()
    {
        // Arrivals at 0, 10, 20, 30; horizon 25: the event at 30 must not run.
        var project = new SimulationProject("Pasos", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 10, 4), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")), new RunSettings(25));
        var session = new RunSession(project);
        var stops = new List<RunStop>();
        do stops.Add(await session.StepAsync()); while (session.CanAdvance);
        Assert.Equal(RunStop.Finished, stops[^1]);
        Assert.Equal(25, session.Now);
        Assert.Equal(3, session.Latest.CreatedCount);
        await Assert.ThrowsAsync<InvalidOperationException>(() => session.StepAsync());
        SameResult(await new ProjectRunner().RunAsync(project), await session.FinishAsync());
    }

    [Fact]
    public async Task A_failing_model_reports_the_fault_like_the_runner()
    {
        var project = new SimulationProject("Límite", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 0, 2), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")), new RunSettings(1, MaxEventsAtSameTime: 1));
        var session = new RunSession(project);
        Assert.Equal(RunStop.Faulted, await session.RunAsync());
        Assert.Equal(RunSessionState.Faulted, session.State);
        Assert.NotNull(session.Error);
        Assert.False(session.CanAdvance);
        var expected = await new ProjectRunner().RunAsync(project);
        var actual = await session.FinishAsync();
        Assert.Equal(ExecutionStatus.Faulted, actual.Status);
        Assert.Equal(expected.Error, actual.Error);
        Assert.Equal(expected.Snapshot.CompletedCount, actual.Snapshot.CompletedCount);
    }

    [Fact]
    public async Task Cancelling_the_other_replications_keeps_the_finished_ones()
    {
        var session = new RunSession(Line(horizon: 100, replications: 50));
        Assert.Equal(RunStop.Finished, await session.RunAsync());
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        var result = await session.FinishAsync(cancelled.Token);
        Assert.Equal(ExecutionStatus.Cancelled, result.Status);
        Assert.Equal(1, result.Experiment!.Replications[0].Number);
        Assert.Equal(100, result.Snapshot.Time);
    }
}
