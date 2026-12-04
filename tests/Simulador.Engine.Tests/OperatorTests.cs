using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class OperatorTests
{
    private static SourceNodeDefinition Source(string id, double first, double interval, long count, string target) =>
        new(id, new SourceDefinition(first, interval, count), RoutingDefinition.To(target));

    private static ProcessorNodeDefinition Machine(string id, ProcessorDefinition machine) =>
        new(id, machine, RoutingDefinition.To("salida"));

    private static OperatorPoolNodeDefinition Pool(int count, string id = "operarios") => new(id, new OperatorPoolDefinition(count));

    [Fact]
    public void Two_machines_share_one_operator()
    {
        // m1: piece at 0, 4 s. m2: piece at 1, 3 s, waits for the operator until 4 and leaves at 7.
        var run = new NetworkRun(new NetworkDefinition(
            Source("a", 0, 100, 1, "m1"), Source("b", 1, 100, 1, "m2"),
            Machine("m1", new ProcessorDefinition(4) { Operators = new OperatorUse("operarios") }),
            Machine("m2", new ProcessorDefinition(3) { Operators = new OperatorUse("operarios") }),
            Pool(1), new SinkNodeDefinition("salida")));
        run.RunUntil(2);
        var waiting = run.GetNodeSnapshot("m2");
        Assert.True(waiting.IsWaitingOperator);
        Assert.False(waiting.IsProcessing);
        Assert.Equal(1, run.GetNodeSnapshot("operarios").Content);
        Assert.Equal(1, run.GetNodeSnapshot("operarios").WaitingRequests);
        run.RunUntil(10);
        Assert.Equal(2, run.CompletedCount);
        Assert.Equal((4 + 6) / 2d, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        var m2 = run.GetNodeSnapshot("m2");
        Assert.Equal(3, m2.OperatorWaitTime, 12);
        Assert.Equal(3, m2.BusyTime, 12);
        Assert.Equal(10, m2.BusyTime + m2.OperatorWaitTime + m2.IdleTime + m2.BlockedTime, 12);
        var pool = run.GetNodeSnapshot("operarios");
        Assert.Equal(FlowNodeKind.Operators, pool.Kind);
        Assert.Equal(0, pool.Content);
        Assert.Equal(0.7, pool.Utilization, 12);
        Assert.Equal(0.7, pool.MeanContent, 12);
        Assert.Equal(7, pool.BusyTime, 12);
    }

    [Fact]
    public void A_setup_only_operator_is_free_while_the_machine_processes()
    {
        // m1 prepares 0–2 with the operator and processes 2–5 alone. m2 asks at 1, waits until 2, works 2–3.
        var run = new NetworkRun(new NetworkDefinition(
            Source("a", 0, 100, 1, "m1"), Source("b", 1, 100, 1, "m2"),
            Machine("m1", new ProcessorDefinition(3)
                { Setup = new SetupDefinition(2, SetupMode.Always), Operators = new OperatorUse("operarios", Mode: OperatorMode.Setup) }),
            Machine("m2", new ProcessorDefinition(1) { Operators = new OperatorUse("operarios") }),
            Pool(1), new SinkNodeDefinition("salida")));
        run.RunUntil(10);
        Assert.Equal(1, run.GetNodeSnapshot("m2").OperatorWaitTime, 12);
        Assert.Equal((5 + 2) / 2d, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        Assert.Equal(0.3, run.GetNodeSnapshot("operarios").Utilization, 12);
    }

    [Fact]
    public void Setup_and_processing_keeps_the_operator_throughout()
    {
        var run = new NetworkRun(new NetworkDefinition(
            Source("a", 0, 100, 1, "m1"), Source("b", 1, 100, 1, "m2"),
            Machine("m1", new ProcessorDefinition(3)
                { Setup = new SetupDefinition(2, SetupMode.Always), Operators = new OperatorUse("operarios", Mode: OperatorMode.SetupAndProcessing) }),
            Machine("m2", new ProcessorDefinition(1) { Operators = new OperatorUse("operarios") }),
            Pool(1), new SinkNodeDefinition("salida")));
        run.RunUntil(10);
        Assert.Equal(4, run.GetNodeSnapshot("m2").OperatorWaitTime, 12); // waits 1–5, works 5–6
        Assert.Equal(0.6, run.GetNodeSnapshot("operarios").Utilization, 12);
    }

    [Fact]
    public void Requests_are_served_in_strict_arrival_order()
    {
        // Pool of 2. m0 holds one 0–10. m1 asks for two at 1. m2 asks for one at 2: one is free, but it
        // waits behind m1. At 10 m1 gets both (10–14); m2 works 14–15.
        var run = new NetworkRun(new NetworkDefinition(
            Source("s0", 0, 100, 1, "m0"), Source("s1", 1, 100, 1, "m1"), Source("s2", 2, 100, 1, "m2"),
            Machine("m0", new ProcessorDefinition(10) { Operators = new OperatorUse("operarios") }),
            Machine("m1", new ProcessorDefinition(4) { Operators = new OperatorUse("operarios", 2) }),
            Machine("m2", new ProcessorDefinition(1) { Operators = new OperatorUse("operarios") }),
            Pool(2), new SinkNodeDefinition("salida")));
        run.RunUntil(5);
        Assert.True(run.GetNodeSnapshot("m2").IsWaitingOperator);
        Assert.Equal(2, run.GetNodeSnapshot("operarios").WaitingRequests);
        run.RunUntil(12);
        Assert.True(run.GetNodeSnapshot("m1").IsProcessing);
        Assert.Equal(2, run.GetNodeSnapshot("operarios").Content);
        run.RunUntil(20);
        Assert.Equal(3, run.CompletedCount);
        Assert.Equal(12, run.GetNodeSnapshot("m2").OperatorWaitTime, 12);
    }

    [Fact]
    public void A_failure_while_waiting_withdraws_the_request_and_repeats_it_after_repair()
    {
        // m2 waits from 1. Its failure at 2 (repair 6, until 8) withdraws the request, so the operator
        // freed by m1 at 4 stays idle; m2 asks again at 8 and works 8–9.
        var run = new NetworkRun(new NetworkDefinition(
            Source("a", 0, 100, 1, "m1"), Source("b", 1, 100, 1, "m2"),
            Machine("m1", new ProcessorDefinition(4) { Operators = new OperatorUse("operarios") }),
            Machine("m2", new ProcessorDefinition(1)
                { Operators = new OperatorUse("operarios"), Breakdowns = new BreakdownDefinition(2, 6) }),
            Pool(1), new SinkNodeDefinition("salida")));
        run.RunUntil(5);
        Assert.Equal(0, run.GetNodeSnapshot("operarios").Content);
        Assert.Equal(0, run.GetNodeSnapshot("operarios").WaitingRequests);
        run.RunUntil(9.001);
        Assert.Equal(2, run.CompletedCount);
        var m2 = run.GetNodeSnapshot("m2");
        Assert.Equal(1, m2.OperatorWaitTime, 12);
        Assert.Equal(6, m2.DownTime, 9);
        Assert.Equal(5 / 9.001, run.GetNodeSnapshot("operarios").Utilization, 9);
    }

    [Fact]
    public void A_failure_while_working_keeps_the_operator()
    {
        // m1 needs 2 s: works 0–1, fails 1–3 keeping the operator, works 3–4. m2 waits 1–4, works 4–5.
        var run = new NetworkRun(new NetworkDefinition(
            Source("a", 0, 100, 1, "m1"), Source("b", 1, 100, 1, "m2"),
            Machine("m1", new ProcessorDefinition(2)
                { Operators = new OperatorUse("operarios"), Breakdowns = new BreakdownDefinition(1, 2) }),
            Machine("m2", new ProcessorDefinition(1) { Operators = new OperatorUse("operarios") }),
            Pool(1), new SinkNodeDefinition("salida")));
        run.RunUntil(2);
        Assert.True(run.GetNodeSnapshot("m1").IsDown);
        Assert.Equal(1, run.GetNodeSnapshot("operarios").Content);
        Assert.True(run.GetNodeSnapshot("m2").IsWaitingOperator);
        run.RunUntil(5.5);
        Assert.Equal(3, run.GetNodeSnapshot("m2").OperatorWaitTime, 12);
        Assert.Equal(2, run.CompletedCount);
    }

    [Fact]
    public void States_add_up_and_operators_are_never_overbooked_in_a_long_random_run()
    {
        ProcessorDefinition Random(double mean, OperatorMode mode) => new(new ExponentialDistribution(mean))
        {
            Operators = new OperatorUse("operarios", Mode: mode),
            Setup = new SetupDefinition(new UniformDistribution(0.1, 0.5)),
            Breakdowns = new BreakdownDefinition(new ExponentialDistribution(80), new ExponentialDistribution(4))
        };
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, new ExponentialDistribution(0.6), long.MaxValue)
                { Types = [new TypeShare(1, 1), new TypeShare(2, 1)] },
                new RoutingDefinition(RoutingRule.RoundRobin, new RouteDefinition("q1"), new RouteDefinition("q2"), new RouteDefinition("q3"))),
            new QueueNodeDefinition("q1", new QueueDefinition(5), RoutingDefinition.To("m1")),
            new QueueNodeDefinition("q2", new QueueDefinition(5), RoutingDefinition.To("m2")),
            new QueueNodeDefinition("q3", new QueueDefinition(5), RoutingDefinition.To("m3")),
            Machine("m1", Random(1, OperatorMode.Processing)),
            Machine("m2", Random(1.2, OperatorMode.Setup)),
            Machine("m3", Random(0.8, OperatorMode.SetupAndProcessing)),
            Pool(2), new SinkNodeDefinition("salida")), seed: 9);
        var maximumBusy = 0;
        for (var t = 100; t <= 20_000; t += 100)
        {
            run.RunUntil(t);
            var pool = run.GetNodeSnapshot("operarios");
            Assert.InRange(pool.Content, 0, 2);
            maximumBusy = Math.Max(maximumBusy, pool.MaxContent);
        }
        Assert.Equal(2, maximumBusy);
        Assert.True(run.CompletedCount > 10_000);
        foreach (var id in new[] { "m1", "m2", "m3" })
        {
            var machine = run.GetNodeSnapshot(id);
            Assert.True(machine.OperatorWaitTime > 0);
            Assert.Equal(run.Now, machine.BusyTime + machine.SetupTime + machine.OperatorWaitTime + machine.CollectingTime
                + machine.BlockedTime + machine.IdleTime + machine.DownTime, 6);
        }
        var operators = run.GetNodeSnapshot("operarios");
        Assert.InRange(operators.Utilization, 0.05, 1);
        Assert.Equal(operators.MeanContent / 2, operators.Utilization, 9);
    }

    [Fact]
    public void Operators_do_not_change_arrivals()
    {
        long[] Created(bool withOperators)
        {
            var run = new NetworkRun(new NetworkDefinition(
                new SourceNodeDefinition("entrada", new SourceDefinition(0, new ExponentialDistribution(2), long.MaxValue), RoutingDefinition.To("cola")),
                new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("m")),
                Machine("m", new ProcessorDefinition(new ExponentialDistribution(1)) { Operators = withOperators ? new OperatorUse("operarios") : null }),
                Pool(1), new SinkNodeDefinition("salida")), seed: 5);
            var created = new long[10];
            for (var i = 0; i < created.Length; i++) { run.RunUntil((i + 1) * 100); created[i] = run.CreatedCount; }
            return created;
        }
        Assert.Equal(Created(false), Created(true));
    }

    [Fact]
    public void Invalid_operator_models_are_rejected_and_compare_by_value()
    {
        static void Rejects(params FlowNodeDefinition[] extra) => Assert.ThrowsAny<ArgumentException>(() => new NetworkDefinition(
            [Source("s", 0, 1, 1, "m"), .. extra, new SinkNodeDefinition("salida")]).Validate());
        Rejects(Machine("m", new ProcessorDefinition(1) { Operators = new OperatorUse("nadie") }));
        Rejects(Machine("m", new ProcessorDefinition(1) { Operators = new OperatorUse("operarios", 3) }), Pool(2));
        Rejects(Machine("m", new ProcessorDefinition(1) { Operators = new OperatorUse("operarios", 0) }), Pool(2));
        Rejects(Machine("m", new ProcessorDefinition(1) { Operators = new OperatorUse("operarios", Mode: (OperatorMode)9) }), Pool(2));
        Rejects(Machine("m", new ProcessorDefinition(1) { Operators = new OperatorUse("operarios", Mode: OperatorMode.Setup) }), Pool(2));
        Rejects(Machine("m", new ProcessorDefinition(1) { Operators = new OperatorUse("q") }),
            new QueueNodeDefinition("q", new QueueDefinition(), RoutingDefinition.To("salida")));
        Rejects(new ProcessorNodeDefinition("m", new ProcessorDefinition(1), RoutingDefinition.To("operarios")), Pool(1));
        Rejects(Machine("m", new ProcessorDefinition(1)), Pool(0));
        Rejects(Machine("m", new ProcessorDefinition(1)), Pool(OperatorPoolDefinition.MaxCount + 1));
        Rejects(Machine("m", new ProcessorDefinition(1)), new OperatorPoolNodeDefinition("operarios", null!));
        Assert.Equal(new ProcessorDefinition(1) { Operators = new OperatorUse("p", 2, OperatorMode.Setup) },
            new ProcessorDefinition(1) { Operators = new OperatorUse("p", 2, OperatorMode.Setup) });
        Assert.NotEqual(new OperatorUse("p"), new OperatorUse("p", 2));
        Assert.Equal(Pool(3), Pool(3));
    }
}
