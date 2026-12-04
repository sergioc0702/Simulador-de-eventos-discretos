using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class WalkingOperatorTests
{
    private static SourceNodeDefinition Source(string id, double first, double interval, long count, string target) =>
        new(id, new SourceDefinition(first, interval, count), RoutingDefinition.To(target));

    private static ProcessorNodeDefinition Machine(string id, ProcessorDefinition machine) => new(id, machine, RoutingDefinition.To("salida"));

    private static OperatorPoolNodeDefinition Walkers(int count, double speed) => new("operarios", new OperatorPoolDefinition(count, speed));

    private static NetworkRun Run(IReadOnlyDictionary<string, PlantPoint> positions, params FlowNodeDefinition[] nodes) =>
        new(new NetworkDefinition([.. nodes, new SinkNodeDefinition("salida")]), positions: positions);

    private static OperatorMotion Operator(NetworkRun run, int index) => run.GetMotion().Operators.Single(person => person.Operator == index);

    [Fact]
    public void The_operator_walks_to_the_machine_and_stays_there()
    {
        // 10 m at 1 m/s: the first part waits 10 s and leaves at 14; the second, at 20, finds the operator there.
        var run = Run(new Dictionary<string, PlantPoint> { ["operarios"] = new(0, 0), ["m"] = new(10, 0) },
            Source("a", 0, 20, 2, "m"), Machine("m", new ProcessorDefinition(4) { Operators = new OperatorUse("operarios") }), Walkers(1, 1));
        run.RunUntil(5);
        var machine = run.GetNodeSnapshot("m");
        Assert.True(machine.IsWaitingOperator);
        Assert.True(machine.IsOperatorComing);
        Assert.Equal(new OperatorMotion("operarios", 0, new PlantPoint(5, 0), Walking: true), Operator(run, 0));
        Assert.Equal(1, run.GetNodeSnapshot("operarios").Content);
        run.RunUntil(30);
        Assert.Equal(2, run.CompletedCount);
        Assert.Equal((14 + 4) / 2d, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        Assert.Equal(new OperatorMotion("operarios", 0, new PlantPoint(10, 0), Walking: false), Operator(run, 0));
        var pool = run.GetNodeSnapshot("operarios");
        Assert.Equal(10, pool.WalkTime, 12);
        Assert.Equal(10, pool.Distance, 12);
        Assert.Equal((10 + 4 + 4) / 30d, pool.Utilization, 12); // the walk counts as busy
        Assert.Equal(10, run.GetNodeSnapshot("m").OperatorWaitTime, 12);
        Assert.False(run.GetNodeSnapshot("m").IsOperatorComing);
    }

    [Fact]
    public void Nearest_free_operators_go_and_work_starts_when_the_last_arrives()
    {
        // m1 at 10 m takes operator 0 (tie: lowest number) at 0–10 and works 10–12. At 20 m3, 2 m from m1,
        // takes operator 0 again. At 30 m2 needs both: operator 0 is 6 m away (from m3) and operator 1 is 16,4 m.
        var run = Run(new Dictionary<string, PlantPoint>
            {
                ["operarios"] = new(0, 0), ["m1"] = new(10, 0), ["m3"] = new(12, 0), ["m2"] = new(12, 6)
            },
            Source("a", 0, 1000, 1, "m1"), Source("c", 20, 1000, 1, "m3"), Source("b", 30, 1000, 1, "m2"),
            Machine("m1", new ProcessorDefinition(2) { Operators = new OperatorUse("operarios") }),
            Machine("m3", new ProcessorDefinition(1) { Operators = new OperatorUse("operarios") }),
            Machine("m2", new ProcessorDefinition(1) { Operators = new OperatorUse("operarios", 2) }),
            Walkers(2, 1));
        run.RunUntil(22.5);
        Assert.Equal(new OperatorMotion("operarios", 0, new PlantPoint(12, 0), Walking: false), Operator(run, 0)); // walked 2 m
        Assert.Equal(new OperatorMotion("operarios", 1, new PlantPoint(0, 0), Walking: false), Operator(run, 1));
        var far = Math.Sqrt(12 * 12 + 6 * 6);
        run.RunUntil(36.5);
        Assert.False(Operator(run, 0).Walking); // arrived at 36 and waits for the other
        Assert.True(Operator(run, 1).Walking);
        Assert.True(run.GetNodeSnapshot("m2").IsOperatorComing);
        run.RunUntil(100);
        Assert.Equal(3, run.CompletedCount);
        Assert.Equal((12 + 3 + far + 1) / 3, run.GetStatistics().MeanCompletedTimeInSystem, 9);
        Assert.Equal(10 + 2 + 6 + far, run.GetNodeSnapshot("operarios").WalkTime, 9);
    }

    [Fact]
    public void A_failure_while_they_come_frees_them_where_they_are()
    {
        // Walking 10 m at 2 m/s; the machine fails at 3 with the operator at 6 m, under repair until 13.
        // It asks again: 4 m more, arrives at 15, processes 0,5 s and the part leaves at 15,5.
        var run = Run(new Dictionary<string, PlantPoint> { ["operarios"] = new(0, 0), ["m"] = new(10, 0) },
            Source("a", 0, 1000, 1, "m"),
            Machine("m", new ProcessorDefinition(0.5) { Breakdowns = new BreakdownDefinition(3, 10), Operators = new OperatorUse("operarios") }),
            Walkers(1, 2));
        run.RunUntil(3.5);
        Assert.Equal(new OperatorMotion("operarios", 0, new PlantPoint(6, 0), Walking: false), Operator(run, 0));
        Assert.Equal(0, run.GetNodeSnapshot("operarios").Content);
        Assert.False(run.GetNodeSnapshot("m").IsOperatorComing);
        run.RunUntil(14);
        Assert.Equal(new OperatorMotion("operarios", 0, new PlantPoint(8, 0), Walking: true), Operator(run, 0));
        run.RunUntil(15.6);
        Assert.Equal(1, run.CompletedCount);
        Assert.Equal(15.5, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        Assert.Equal(5, run.GetNodeSnapshot("operarios").WalkTime, 12);
        Assert.Equal(10, run.GetNodeSnapshot("operarios").Distance, 12);
    }

    [Fact]
    public void Setup_and_processing_keep_the_operators_without_walking_again()
    {
        var run = Run(new Dictionary<string, PlantPoint> { ["operarios"] = new(0, 0), ["m"] = new(10, 0) },
            Source("a", 0, 1000, 1, "m"),
            Machine("m", new ProcessorDefinition(3)
                { Setup = new SetupDefinition(2, SetupMode.Always), Operators = new OperatorUse("operarios", Mode: OperatorMode.SetupAndProcessing) }),
            Walkers(1, 1));
        run.RunUntil(50);
        Assert.Equal(15, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        Assert.Equal(10, run.GetNodeSnapshot("operarios").WalkTime, 12);
    }

    [Fact]
    public void Walking_needs_the_positions_of_the_group_and_its_machines()
    {
        var definition = new NetworkDefinition(Source("a", 0, 1, 1, "m"),
            Machine("m", new ProcessorDefinition(1) { Operators = new OperatorUse("operarios") }), Walkers(1, 1), new SinkNodeDefinition("salida"));
        Assert.Throws<ArgumentException>(() => new NetworkRun(definition));
        Assert.Throws<ArgumentException>(() => new NetworkRun(definition, positions: new Dictionary<string, PlantPoint> { ["operarios"] = new(0, 0) }));
        Assert.ThrowsAny<ArgumentException>(() => new NetworkRun(new NetworkDefinition(Source("a", 0, 1, 1, "m"),
            Machine("m", new ProcessorDefinition(1) { Operators = new OperatorUse("operarios") }), Walkers(1, 0), new SinkNodeDefinition("salida"))));
    }
}
