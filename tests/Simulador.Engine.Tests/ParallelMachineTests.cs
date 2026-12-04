using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class ParallelMachineTests
{
    /// <summary>«fuente» puts <paramref name="count"/> parts in «cola» at 0; «cola» feeds the machine «m».</summary>
    private static FlowNodeDefinition[] Waiting(int count) =>
    [
        new SourceNodeDefinition("fuente", new SourceDefinition(0, 0, count), RoutingDefinition.To("cola")),
        new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("m"))
    ];

    private static ProcessorNodeDefinition Machine(ProcessorDefinition processor, string next = "salida") =>
        new("m", processor, RoutingDefinition.To(next));

    [Fact]
    public void Capacity_is_validated_and_excludes_batches_assemblies_and_splits()
    {
        foreach (var capacity in new[] { 0, 1001 })
            Assert.ThrowsAny<ArgumentException>(() => new NetworkDefinition(
                Machine(new ProcessorDefinition(1) { Capacity = capacity }), new SinkNodeDefinition("salida")).Validate());
        var several = new ProcessorDefinition(1) { Capacity = 2 };
        foreach (var processor in new[]
                 {
                     several with { Batch = new BatchDefinition(2) },
                     several with { Assembly = new AssemblyDefinition(3, [new PartCount(1, 1)]) },
                     several with { Split = new SplitDefinition(2) }
                 })
            Assert.Contains("several", Assert.ThrowsAny<ArgumentException>(() => new NetworkDefinition(
                Machine(processor), new SinkNodeDefinition("salida")).Validate()).Message);
    }

    [Fact]
    public void Each_place_works_on_its_own_part_at_once()
    {
        // Three places, 10 s each: parts 1–3 leave at 10, parts 4 and 5 start then and leave at 20.
        var run = new NetworkRun(new NetworkDefinition([.. Waiting(5), Machine(new ProcessorDefinition(10) { Capacity = 3 }), new SinkNodeDefinition("salida")]));
        run.RunUntil(5);
        var machine = run.GetNodeSnapshot("m");
        Assert.Equal(3, machine.Content);
        Assert.True(machine.IsProcessing);
        Assert.Equal([0, 1, 2], run.GetMotion().Work.Select(work => work.Place));
        Assert.All(run.GetMotion().Work, work => Assert.Equal(.5, work.Progress, 12));
        run.RunUntil(100);
        Assert.Equal(5, run.CompletedCount);
        Assert.Equal((3 * 10 + 2 * 20) / 5d, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        // 50 place-seconds of work over 3 places and 100 s.
        Assert.Equal(50 / 3d / 100, run.GetNodeSnapshot("m").Utilization, 12);
        Assert.Equal(50 / 3d, run.GetNodeSnapshot("m").BusyTime, 12);
    }

    [Fact]
    public void Parts_leave_in_the_order_they_finish()
    {
        // A type 1 part enters at 0 (10 s); a type 2 part enters at 1 (3 s) and leaves first, at 4.
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("a", new SourceDefinition(0, 0, 1), RoutingDefinition.To("m")),
            new SourceNodeDefinition("b", new SourceDefinition(1, 0, 1) { Types = [new TypeShare(2, 1)] }, RoutingDefinition.To("m")),
            Machine(new ProcessorDefinition(10) { Capacity = 2, TimesByType = [new TypeTime(2, new ConstantDistribution(3))] }),
            new SinkNodeDefinition("salida")));
        run.RunUntil(5);
        Assert.Equal(1, run.CompletedCount);
        run.RunUntil(20);
        var types = run.GetTypeStatistics();
        Assert.Equal(10, types.Single(type => type.Type == 1).MeanTimeInSystem, 12);
        Assert.Equal(3, types.Single(type => type.Type == 2).MeanTimeInSystem, 12);
    }

    [Fact]
    public void A_finished_part_that_cannot_leave_keeps_its_place()
    {
        // m (2 places, 1 s) feeds «lenta» (100 s): at 1 one part moves on and the other waits in m;
        // the free place takes part 3, which is done at 2 and waits too; part 4 stays in the queue.
        var run = new NetworkRun(new NetworkDefinition([.. Waiting(4), Machine(new ProcessorDefinition(1) { Capacity = 2 }, "lenta"),
            new ProcessorNodeDefinition("lenta", new ProcessorDefinition(100), RoutingDefinition.To("salida")), new SinkNodeDefinition("salida")]));
        run.RunUntil(50);
        var machine = run.GetNodeSnapshot("m");
        Assert.Equal(2, machine.Content);
        Assert.True(machine.IsBlocked);
        Assert.False(machine.IsProcessing);
        Assert.Equal(1, run.GetNodeSnapshot("cola").Content);
    }

    [Fact]
    public void A_failure_stops_every_place_and_each_goes_on_with_what_was_left()
    {
        // Two parts start at 0 (6 s); the machine fails at 4 and is repaired at 7: both leave at 9.
        var breakdowns = new BreakdownDefinition(new ConstantDistribution(4), new ConstantDistribution(3));
        var run = new NetworkRun(new NetworkDefinition([.. Waiting(2), Machine(new ProcessorDefinition(6) { Capacity = 2, Breakdowns = breakdowns }), new SinkNodeDefinition("salida")]));
        run.RunUntil(5);
        Assert.True(run.GetNodeSnapshot("m").IsDown);
        Assert.False(run.GetNodeSnapshot("m").IsProcessing);
        Assert.All(run.GetMotion().Work, work => Assert.Equal(4 / 6d, work.Progress, 12));
        run.RunUntil(10);
        Assert.Equal(2, run.CompletedCount);
        Assert.Equal(9, run.GetStatistics().MeanCompletedTimeInSystem, 12);
    }

    [Fact]
    public void Each_part_asks_for_its_own_operators_and_setup()
    {
        // One operator for two places: the first part works 0–10, the second waits and works 10–20.
        var run = new NetworkRun(new NetworkDefinition([.. Waiting(2),
            Machine(new ProcessorDefinition(10) { Capacity = 2, Operators = new OperatorUse("gente") }),
            new OperatorPoolNodeDefinition("gente", new OperatorPoolDefinition(1)), new SinkNodeDefinition("salida")]));
        run.RunUntil(5);
        var machine = run.GetNodeSnapshot("m");
        Assert.Equal(2, machine.Content);
        Assert.True(machine.IsProcessing);
        Assert.True(machine.IsWaitingOperator);
        run.RunUntil(30);
        Assert.Equal((10 + 20) / 2d, run.GetStatistics().MeanCompletedTimeInSystem, 12);

        // Setup before each part (2 s) happens in each place: both leave at 2 + 10.
        run = new NetworkRun(new NetworkDefinition([.. Waiting(2),
            Machine(new ProcessorDefinition(10) { Capacity = 2, Setup = new SetupDefinition(new ConstantDistribution(2), SetupMode.Always) }),
            new SinkNodeDefinition("salida")]));
        run.RunUntil(30);
        Assert.Equal(12, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        Assert.Equal(2, run.GetNodeSnapshot("m").SetupCount);
    }
}
