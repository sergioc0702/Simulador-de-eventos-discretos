using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class BreakdownTests
{
    private static ProcessorDefinition Machine(Distribution time, Distribution? betweenFailures = null, Distribution? repair = null) =>
        new(time) { Breakdowns = betweenFailures is null ? null : new BreakdownDefinition(betweenFailures, repair!) };

    private static NetworkDefinition Line(SourceDefinition source, ProcessorDefinition machine) => new(
        new SourceNodeDefinition("entrada", source, RoutingDefinition.To("maquina")),
        new ProcessorNodeDefinition("maquina", machine, RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida"));

    [Fact]
    public void Failure_interrupts_processing_and_resumes_the_remaining_time()
    {
        // Process 10 s; failures every 4 s of clock time after each repair, repairs 3 s.
        // Down [4,7) and [11,14): the entity needs 4 + 4 + 2 s of work and leaves at 16.
        var run = new NetworkRun(Line(new SourceDefinition(0, 1, 1), Machine(10, 4, 3)));
        run.RunUntil(15.9);
        Assert.Equal(0, run.CompletedCount);
        run.RunUntil(16.001); // the horizon is exclusive: events at 16 run before 16.001
        Assert.Equal(1, run.CompletedCount);
        Assert.Equal(16, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        var machine = run.GetNodeSnapshot("maquina");
        Assert.Equal(2, machine.FailureCount);
        Assert.Equal(6, machine.DownTime, 12);
        Assert.Equal(10, machine.BusyTime, 12);
        Assert.False(machine.IsDown);

        run.RunUntil(20); // third failure at 18
        machine = run.GetNodeSnapshot("maquina");
        Assert.True(machine.IsDown);
        Assert.Equal(3, machine.FailureCount);
        Assert.Equal(8, machine.DownTime, 12);
        Assert.Equal(2, machine.IdleTime, 12);
        Assert.Equal(0.5, machine.Utilization, 12);
    }

    [Fact]
    public void A_down_machine_does_not_receive()
    {
        // Down [4,7); the entity created at 5 waits in the source and enters at 7.
        var run = new NetworkRun(Line(new SourceDefinition(5, 1, 1), Machine(1, 4, 3)));
        run.RunUntil(6);
        Assert.Equal(0, run.GetNodeSnapshot("maquina").Content);
        Assert.Equal(1, run.GetNodeSnapshot("entrada").Content);
        Assert.True(run.GetNodeSnapshot("maquina").IsDown);
        run.RunUntil(10);
        Assert.Equal(3, run.GetStatistics().MeanCompletedTimeInSystem, 12);
    }

    [Fact]
    public void A_finished_entity_stays_until_the_repair()
    {
        // M finishes the second entity at 2 while N is busy until 6, and fails at 2 until 6.
        // N frees at 6 first; the entity only moves once M is repaired, also at 6.
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 0, 2), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", Machine(1, 2, 4), RoutingDefinition.To("n")),
            new ProcessorNodeDefinition("n", Machine(5), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.RunUntil(5);
        var m = run.GetNodeSnapshot("m");
        Assert.True(m.IsDown);
        Assert.False(m.IsBlocked);
        Assert.Equal(1, m.Content);
        run.RunUntil(5.99);
        Assert.Equal(1, run.GetNodeSnapshot("n").ReceivedCount);
        run.RunUntil(6.001);
        Assert.Equal(2, run.GetNodeSnapshot("n").ReceivedCount);
        Assert.False(run.GetNodeSnapshot("m").IsDown);
    }

    [Fact]
    public void Machine_states_add_up_to_the_observed_time()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, new ExponentialDistribution(1.2), long.MaxValue), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", Machine(new UniformDistribution(0.5, 1.5), new ExponentialDistribution(30), new TriangularDistribution(1, 3, 8)),
                RoutingDefinition.To("n")),
            new ProcessorNodeDefinition("n", Machine(new ExponentialDistribution(0.9), new ExponentialDistribution(50), 5), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")), seed: 12);
        run.RunUntil(20_000);
        foreach (var id in new[] { "m", "n" })
        {
            var machine = run.GetNodeSnapshot(id);
            Assert.True(machine.FailureCount > 100);
            Assert.Equal(run.Now, machine.BusyTime + machine.BlockedTime + machine.IdleTime + machine.DownTime, 6);
        }
    }

    [Fact]
    public void Long_run_down_fraction_matches_repair_over_cycle()
    {
        // Mean 90 s between failures and 10 s repair: down about 10 % of the time.
        var run = new NetworkRun(Line(new SourceDefinition(0, 1, 0),
            Machine(1, new ExponentialDistribution(90), new ExponentialDistribution(10))), seed: 8);
        run.RunUntil(2_000_000);
        var machine = run.GetNodeSnapshot("maquina");
        Assert.InRange(machine.DownTime / run.Now, 0.095, 0.105);
        Assert.InRange(machine.FailureCount, 19_000, 21_000);
    }

    [Fact]
    public void Breakdowns_do_not_change_arrivals_and_are_reproducible()
    {
        static (long[] Created, NetworkStatistics Statistics) Run(bool breakdowns, int seed)
        {
            var run = new NetworkRun(new NetworkDefinition(
                new SourceNodeDefinition("entrada", new SourceDefinition(0, new ExponentialDistribution(2), long.MaxValue), RoutingDefinition.To("cola")),
                new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
                new ProcessorNodeDefinition("maquina", breakdowns
                    ? Machine(new ExponentialDistribution(1), new ExponentialDistribution(40), new ExponentialDistribution(4))
                    : Machine(new ExponentialDistribution(1)), RoutingDefinition.To("salida")),
                new SinkNodeDefinition("salida")), seed);
            var created = new long[10];
            for (var i = 0; i < created.Length; i++) { run.RunUntil((i + 1) * 100); created[i] = run.CreatedCount; }
            return (created, run.GetStatistics());
        }
        Assert.Equal(Run(false, 3).Created, Run(true, 3).Created);
        Assert.Equal(Run(true, 3).Statistics, Run(true, 3).Statistics);
        Assert.NotEqual(Run(true, 3).Statistics, Run(true, 4).Statistics);
    }

    [Fact]
    public void Constant_zero_time_between_failures_is_rejected()
    {
        Assert.ThrowsAny<ArgumentException>(() => Line(new SourceDefinition(0, 1, 1), Machine(1, 0, 1)).Validate());
        Assert.ThrowsAny<ArgumentException>(() => Line(new SourceDefinition(0, 1, 1), Machine(1, 5, -1)).Validate());
        Assert.ThrowsAny<ArgumentException>(() => Line(new SourceDefinition(0, 1, 1),
            new ProcessorDefinition(1) { Breakdowns = new BreakdownDefinition(null!, 1) }).Validate());
    }

    [Fact]
    public void Processor_definitions_compare_breakdowns_by_value()
    {
        Assert.Equal(Machine(1, 5, 2), Machine(1, 5, 2));
        Assert.NotEqual(Machine(1, 5, 2), Machine(1));
        Assert.NotEqual(Machine(1, 5, 2), Machine(1, 5, 3));
    }
}
