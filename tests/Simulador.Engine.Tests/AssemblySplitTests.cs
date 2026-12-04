using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class AssemblySplitTests
{
    private static SourceNodeDefinition Source(string id, double first, double interval, long count, int type, string target) =>
        new(id, new SourceDefinition(first, interval, count) { Types = [new TypeShare(type, 1)] }, RoutingDefinition.To(target));

    // Seats (type 1) at 0 and 10, legs (type 2) every second from 0 to 7; a chair (type 3) needs
    // one seat and four legs and takes 2 s to assemble.
    private static NetworkDefinition Chairs(ProcessorDefinition? machine = null) => new(
        Source("asientos", 0, 10, 2, 1, "cola-asientos"),
        Source("patas", 0, 1, 8, 2, "cola-patas"),
        new QueueNodeDefinition("cola-asientos", new QueueDefinition(), RoutingDefinition.To("ensamble")),
        new QueueNodeDefinition("cola-patas", new QueueDefinition(), RoutingDefinition.To("ensamble")),
        new ProcessorNodeDefinition("ensamble", machine ?? new ProcessorDefinition(2)
            { Assembly = new AssemblyDefinition(3, new PartCount(1, 1), new PartCount(2, 4)) },
            // Only the product has a route: parts never pick one.
            new RoutingDefinition(RoutingRule.ByType, new RouteDefinition("salida", Type: 3))),
        new SinkNodeDefinition("salida"));

    [Fact]
    public void Assembly_waits_for_the_whole_recipe_and_turns_the_parts_into_one_product()
    {
        // Chair 1: seat 0 + legs 0–3, complete at 3, leaves at 5 (born with the first part at 0).
        // Chair 2: legs 4–7 wait for the seat at 10, leaves at 12, born at 4 (oldest part).
        var run = new NetworkRun(Chairs());
        run.RunUntil(4);
        var machine = run.GetNodeSnapshot("ensamble");
        Assert.True(machine.IsProcessing);
        Assert.Equal(5, machine.Content);
        run.RunUntil(8);
        machine = run.GetNodeSnapshot("ensamble");
        Assert.True(machine.IsCollecting);
        Assert.Equal(4, machine.Content); // four legs, no seat yet
        run.RunUntil(20);
        Assert.Equal(2, run.CompletedCount);
        Assert.Equal(10, run.CreatedCount);
        var snapshot = run.GetSnapshot();
        Assert.Equal(10, snapshot.ConsumedCount);
        Assert.Equal(2, snapshot.GeneratedCount);
        Assert.Equal(0, snapshot.Statistics.WorkInProcess);
        Assert.False(snapshot.IsStalled);
        Assert.Equal(6.5, snapshot.Statistics.MeanCompletedTimeInSystem, 12);
        var types = snapshot.Types.ToDictionary(type => type.Type);
        Assert.Equal((2, 2, 0, 0), (types[1].CreatedCount, types[1].ConsumedCount, types[1].CompletedCount, types[1].WorkInProcess));
        Assert.Equal((8, 8, 0), (types[2].CreatedCount, types[2].ConsumedCount, types[2].WorkInProcess));
        Assert.Equal((2, 0, 2, 0), (types[3].CreatedCount, types[3].ConsumedCount, types[3].CompletedCount, types[3].WorkInProcess));
        Assert.Equal(6.5, types[3].MeanTimeInSystem, 12);
        machine = run.GetNodeSnapshot("ensamble");
        Assert.Equal(2, machine.BatchCount);
        Assert.Equal(10, machine.ReceivedCount);
        Assert.Equal(2, machine.DepartedCount);
    }

    [Fact]
    public void Parts_the_recipe_already_has_wait_upstream()
    {
        // Seats every second: the second seat waits in its queue while the machine still lacks legs.
        var run = new NetworkRun(new NetworkDefinition(
            Source("asientos", 0, 1, 2, 1, "cola-asientos"),
            Source("patas", 0, 1, 8, 2, "cola-patas"),
            new QueueNodeDefinition("cola-asientos", new QueueDefinition(), RoutingDefinition.To("ensamble")),
            new QueueNodeDefinition("cola-patas", new QueueDefinition(), RoutingDefinition.To("ensamble")),
            new ProcessorNodeDefinition("ensamble", new ProcessorDefinition(2)
                { Assembly = new AssemblyDefinition(3, new PartCount(1, 1), new PartCount(2, 4)) }, RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.RunUntil(2.5);
        var seats = run.GetNodeSnapshot("cola-asientos");
        Assert.Equal(1, seats.Content);
        Assert.True(seats.IsBlocked);
        Assert.Equal(4, run.GetNodeSnapshot("ensamble").Content); // one seat and three legs
        run.RunUntil(20);
        Assert.Equal(2, run.CompletedCount); // second chair: seat at 5, legs 4–7, leaves at 9
        Assert.Equal(((5 - 0) + (9 - 1)) / 2d, run.GetStatistics().MeanCompletedTimeInSystem, 12);
    }

    [Fact]
    public void The_product_type_selects_setup_and_processing_time()
    {
        var run = new NetworkRun(Chairs(new ProcessorDefinition(2)
        {
            Assembly = new AssemblyDefinition(3, new PartCount(1, 1), new PartCount(2, 4)),
            TimesByType = [new TypeTime(3, 5)],
            Setup = new SetupDefinition(1, SetupMode.Always)
        }));
        run.RunUntil(20);
        // Chair 1: complete at 3, setup 3–4, assembly 4–9. Chair 2: seat at 10, setup 10–11, 11–16.
        Assert.Equal(2, run.CompletedCount);
        Assert.Equal(((9 - 0) + (16 - 4)) / 2d, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        Assert.Equal(2, run.GetNodeSnapshot("ensamble").SetupCount);
    }

    [Fact]
    public void A_part_outside_the_recipe_faults_the_run_with_a_clear_message()
    {
        var run = new NetworkRun(new NetworkDefinition(
            Source("entrada", 0, 1, 1, 7, "ensamble"),
            new ProcessorNodeDefinition("ensamble", new ProcessorDefinition(1)
                { Assembly = new AssemblyDefinition(3, new PartCount(1, 1), new PartCount(2, 1)) }, RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        var error = Assert.Throws<InvalidOperationException>(() => run.RunUntil(10));
        Assert.Contains("tipo 7", error.Message);
        Assert.Contains("ensamble", error.Message);
        Assert.True(run.IsFaulted);
    }

    [Fact]
    public void Split_without_output_type_keeps_the_original_and_adds_copies()
    {
        var run = new NetworkRun(new NetworkDefinition(
            Source("entrada", 0, 10, 2, 4, "corte"),
            new ProcessorNodeDefinition("corte", new ProcessorDefinition(2) { Split = new SplitDefinition(3) }, RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.RunUntil(1.999);
        Assert.Equal(0, run.CompletedCount);
        run.RunUntil(2.001);
        Assert.Equal(3, run.CompletedCount);
        run.RunUntil(20);
        var snapshot = run.GetSnapshot();
        Assert.Equal((2L, 4L, 0L, 6L), (snapshot.CreatedCount, snapshot.GeneratedCount, snapshot.ConsumedCount, snapshot.CompletedCount));
        Assert.Equal(2, snapshot.Statistics.MeanCompletedTimeInSystem, 12);
        var type = Assert.Single(snapshot.Types);
        Assert.Equal((4, 6L, 6L, 0L), (type.Type, type.CreatedCount, type.CompletedCount, type.WorkInProcess));
        var machine = run.GetNodeSnapshot("corte");
        Assert.Equal((2L, 6L, 2L), (machine.ReceivedCount, machine.DepartedCount, machine.BatchCount));
    }

    [Fact]
    public void Split_with_output_type_consumes_the_original()
    {
        var run = new NetworkRun(new NetworkDefinition(
            Source("entrada", 0, 10, 1, 1, "desempaque"),
            new ProcessorNodeDefinition("desempaque", new ProcessorDefinition(1) { Split = new SplitDefinition(4, OutputType: 5) },
                RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.RunUntil(5);
        var snapshot = run.GetSnapshot();
        Assert.Equal((1L, 4L, 1L, 4L), (snapshot.CreatedCount, snapshot.GeneratedCount, snapshot.ConsumedCount, snapshot.CompletedCount));
        var types = snapshot.Types.ToDictionary(type => type.Type);
        Assert.Equal((1L, 1L, 0L, 0L), (types[1].CreatedCount, types[1].ConsumedCount, types[1].CompletedCount, types[1].WorkInProcess));
        Assert.Equal((4L, 4L, 0L), (types[5].CreatedCount, types[5].CompletedCount, types[5].WorkInProcess));
    }

    [Fact]
    public void Split_pieces_leave_in_order_and_block_the_machine_while_waiting()
    {
        // Split at 0–1 into 3; the next machine takes 4 s each: pieces leave the split at 1, 5, 9.
        var run = new NetworkRun(new NetworkDefinition(
            Source("entrada", 0, 1, 1, 1, "corte"),
            new ProcessorNodeDefinition("corte", new ProcessorDefinition(1) { Split = new SplitDefinition(3) }, RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(4), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.RunUntil(6);
        var split = run.GetNodeSnapshot("corte");
        Assert.True(split.IsBlocked);
        Assert.Equal(1, split.Content);
        run.RunUntil(14);
        Assert.Equal(3, run.CompletedCount);
        Assert.Equal(8, run.GetNodeSnapshot("corte").BlockedTime, 12);
    }

    [Fact]
    public void Counts_states_and_contents_stay_consistent_in_a_long_random_run()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, new ExponentialDistribution(1), long.MaxValue)
                { Types = [new TypeShare(1, 1), new TypeShare(2, 2)] },
                new RoutingDefinition(RoutingRule.ByType, new RouteDefinition("q1", Type: 1), new RouteDefinition("q2", Type: 2))),
            new QueueNodeDefinition("q1", new QueueDefinition(), RoutingDefinition.To("ensamble")),
            new QueueNodeDefinition("q2", new QueueDefinition(), RoutingDefinition.To("ensamble")),
            new ProcessorNodeDefinition("ensamble", new ProcessorDefinition(new UniformDistribution(0.5, 2))
            {
                Assembly = new AssemblyDefinition(3, new PartCount(1, 1), new PartCount(2, 2)),
                Setup = new SetupDefinition(0.2, SetupMode.Always),
                Breakdowns = new BreakdownDefinition(new ExponentialDistribution(50), new ExponentialDistribution(3))
            }, RoutingDefinition.To("corte")),
            new ProcessorNodeDefinition("corte", new ProcessorDefinition(new ExponentialDistribution(1))
                { Split = new SplitDefinition(3, OutputType: 4), Breakdowns = new BreakdownDefinition(new ExponentialDistribution(80), new ExponentialDistribution(2)) },
                new RoutingDefinition(RoutingRule.Weighted, new RouteDefinition("a", 1), new RouteDefinition("b", 2))),
            new ProcessorNodeDefinition("a", new ProcessorDefinition(new ExponentialDistribution(1.5)), RoutingDefinition.To("salida")),
            new ProcessorNodeDefinition("b", new ProcessorDefinition(new ExponentialDistribution(1)), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")), seed: 17);
        run.RunUntil(20_000);
        var snapshot = run.GetSnapshot();
        Assert.True(snapshot.CompletedCount > 15_000, $"completed {snapshot.CompletedCount}");
        var inSystem = snapshot.CreatedCount + snapshot.GeneratedCount - snapshot.CompletedCount - snapshot.ConsumedCount;
        Assert.Equal(inSystem, snapshot.Statistics.WorkInProcess);
        Assert.Equal(inSystem, snapshot.Nodes.Sum(node => (long)node.Content));
        Assert.Equal(inSystem, snapshot.Types.Sum(type => type.WorkInProcess));
        Assert.Equal(snapshot.CreatedCount + snapshot.GeneratedCount, snapshot.Types.Sum(type => type.CreatedCount));
        Assert.Equal(snapshot.ConsumedCount, snapshot.Types.Sum(type => type.ConsumedCount));
        foreach (var id in new[] { "ensamble", "corte" })
        {
            var machine = run.GetNodeSnapshot(id);
            Assert.Equal(run.Now, machine.BusyTime + machine.SetupTime + machine.CollectingTime + machine.BlockedTime + machine.IdleTime + machine.DownTime, 6);
        }
    }

    [Fact]
    public void Without_assembly_or_split_nothing_is_generated_or_consumed()
    {
        var run = new NetworkRun(new NetworkDefinition(
            Source("entrada", 0, 1, 5, 1, "m"),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(0.5), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.RunUntil(10);
        var snapshot = run.GetSnapshot();
        Assert.Equal((0L, 0L, 5L), (snapshot.GeneratedCount, snapshot.ConsumedCount, snapshot.CompletedCount));
        Assert.Equal(5, run.GetNodeSnapshot("salida").LastReceivedEntityId);
    }

    [Fact]
    public void Invalid_assembly_and_split_are_rejected_and_compare_by_value()
    {
        static void Rejects(ProcessorDefinition machine) => Assert.ThrowsAny<ArgumentException>(() => new NetworkDefinition(
            Source("s", 0, 1, 1, 1, "m"),
            new ProcessorNodeDefinition("m", machine, RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")).Validate());
        Rejects(new ProcessorDefinition(1) { Assembly = new AssemblyDefinition(3) });
        Rejects(new ProcessorDefinition(1) { Assembly = new AssemblyDefinition(0, new PartCount(1, 1)) });
        Rejects(new ProcessorDefinition(1) { Assembly = new AssemblyDefinition(3, new PartCount(1, 0)) });
        Rejects(new ProcessorDefinition(1) { Assembly = new AssemblyDefinition(3, new PartCount(0, 1)) });
        Rejects(new ProcessorDefinition(1) { Assembly = new AssemblyDefinition(3, new PartCount(1, 1), new PartCount(1, 2)) });
        Rejects(new ProcessorDefinition(1) { Assembly = new AssemblyDefinition(3, null!) });
        Rejects(new ProcessorDefinition(1) { Assembly = new AssemblyDefinition(3, new PartCount(1, 1_000_000), new PartCount(2, 1)) });
        Rejects(new ProcessorDefinition(1) { Split = new SplitDefinition(0) });
        Rejects(new ProcessorDefinition(1) { Split = new SplitDefinition(2, OutputType: 0) });
        Rejects(new ProcessorDefinition(1) { Split = new SplitDefinition(2), Batch = new BatchDefinition(2) });
        Rejects(new ProcessorDefinition(1) { Split = new SplitDefinition(2), Assembly = new AssemblyDefinition(3, new PartCount(1, 1)) });
        Rejects(new ProcessorDefinition(1) { Batch = new BatchDefinition(2), Assembly = new AssemblyDefinition(3, new PartCount(1, 1)) });
        Assert.Equal(new ProcessorDefinition(1) { Assembly = new AssemblyDefinition(3, new PartCount(1, 1), new PartCount(2, 4)) },
            new ProcessorDefinition(1) { Assembly = new AssemblyDefinition(3, new PartCount(1, 1), new PartCount(2, 4)) });
        Assert.NotEqual(new AssemblyDefinition(3, new PartCount(1, 1), new PartCount(2, 4)), new AssemblyDefinition(3, new PartCount(1, 1), new PartCount(2, 3)));
        Assert.Equal(new ProcessorDefinition(1) { Split = new SplitDefinition(2, 5) }, new ProcessorDefinition(1) { Split = new SplitDefinition(2, 5) });
        Assert.NotEqual(new SplitDefinition(2), new SplitDefinition(2, 5));
    }
}
