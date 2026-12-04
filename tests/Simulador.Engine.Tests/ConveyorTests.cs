using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class ConveyorTests
{
    private static SourceNodeDefinition Source(double first, double interval, long count) =>
        new("entrada", new SourceDefinition(first, interval, count), RoutingDefinition.To("cinta"));

    private static ConveyorNodeDefinition Belt(double length, double speed, double spacing, string target = "salida") =>
        new("cinta", new ConveyorDefinition(length, speed, spacing), RoutingDefinition.To(target));

    private static NetworkRun Line(SourceNodeDefinition source, ConveyorNodeDefinition belt) =>
        new(new NetworkDefinition(source, belt, new SinkNodeDefinition("salida")));

    private static NetworkRun Blocked(double length, double spacing) => new(new NetworkDefinition(
        Source(0, 0.5, long.MaxValue), Belt(length, 1, spacing, "maquina"),
        new ProcessorNodeDefinition("maquina", new ProcessorDefinition(100), RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida")));

    [Fact]
    public void Conveyor_definition_is_validated()
    {
        var belt = new ConveyorDefinition(10, 1, 1);
        Assert.Equal((11, 10d), (belt.Capacity, belt.TravelTime));
        Assert.Equal(2, new ConveyorDefinition(10, 1, 10).Capacity);
        Assert.Equal(5, new ConveyorDefinition(9, 3, 2).Capacity);
        Assert.Equal(3, new ConveyorDefinition(9, 3, 2).TravelTime, 12);
        foreach (var invalid in new[]
        {
            new ConveyorDefinition(0, 1, 1), new ConveyorDefinition(-1, 1, 1), new ConveyorDefinition(double.NaN, 1, 1),
            new ConveyorDefinition(double.PositiveInfinity, 1, 1), new ConveyorDefinition(10, 0, 1),
            new ConveyorDefinition(10, double.NaN, 1), new ConveyorDefinition(10, 1, 0), new ConveyorDefinition(10, 1, 11),
            new ConveyorDefinition(10, 1, double.NaN), new ConveyorDefinition(100_000, 1, 0.5)
        })
            Assert.ThrowsAny<ArgumentException>(() => new NetworkDefinition(Source(0, 1, 1), new ConveyorNodeDefinition("cinta", invalid, RoutingDefinition.To("salida")), new SinkNodeDefinition("salida")).Validate());
        Assert.ThrowsAny<ArgumentException>(() => new NetworkDefinition(Source(0, 1, 1), new ConveyorNodeDefinition("cinta", null!, RoutingDefinition.To("salida")), new SinkNodeDefinition("salida")).Validate());
    }

    [Fact]
    public void A_part_takes_length_over_speed()
    {
        var run = Line(Source(0, 5, 2), Belt(10, 1, 1));
        run.RunUntil(12);
        Assert.Equal(1, run.CompletedCount);
        var belt = run.GetNodeSnapshot("cinta");
        Assert.Equal(FlowNodeKind.Conveyor, belt.Kind);
        Assert.Equal(1, belt.Content);
        run.RunUntil(20);
        Assert.Equal(2, run.CompletedCount);
        var statistics = run.GetStatistics();
        Assert.Equal(10, statistics.MeanCompletedTimeInSystem, 12);
        Assert.Equal(0, statistics.MeanCompletedWaitingTime, 12);
        belt = run.GetNodeSnapshot("cinta");
        Assert.Equal(20 / 20d, belt.MeanContent, 12); // 0–5: 1, 5–10: 2, 10–15: 1, 15–20: 0
        Assert.Equal(2, belt.MaxContent);
        Assert.Equal(0, belt.BlockedTime, 12);
    }

    [Fact]
    public void Parts_entering_together_are_spaced()
    {
        // The source makes a part, holds it while the belt has no room and makes the next one when it lets go:
        // parts made at 0, 0 and 1 enter at 0, 1 and 2 and leave at 10, 11 and 12.
        var run = Line(Source(0, 0, 3), Belt(10, 1, 1));
        run.RunUntil(10.5);
        Assert.Equal(1, run.CompletedCount);
        run.RunUntil(11.5);
        Assert.Equal(2, run.CompletedCount);
        run.RunUntil(20);
        Assert.Equal(3, run.CompletedCount);
        Assert.Equal((10 + 11 + 11) / 3d, run.GetStatistics().MeanCompletedTimeInSystem, 12);
    }

    [Fact]
    public void A_slow_belt_paces_departures_by_spacing_over_speed()
    {
        // 9 m at 3 m/s with 2 m between parts: travel 3 s, one entry every 2/3 s; parts 2–4 wait 2/3 s at the source.
        var run = Line(Source(0, 0, 4), Belt(9, 3, 2));
        run.RunUntil(100);
        Assert.Equal(4, run.CompletedCount);
        Assert.Equal((3 + 3 * (3 + 2 / 3d)) / 4d, run.GetStatistics().MeanCompletedTimeInSystem, 9);
    }

    [Fact]
    public void A_blocked_belt_accumulates_and_fills()
    {
        // 4 m at 1 m/s, 1 m apart: holds 5. The machine takes the first part at 4 and is busy until 104.
        var run = Blocked(4, 1);
        run.RunUntil(50);
        var belt = run.GetNodeSnapshot("cinta");
        Assert.Equal(5, belt.Content);
        Assert.True(belt.IsBlocked);
        Assert.True(run.GetNodeSnapshot("entrada").IsBlocked);
        run.RunUntil(104.5);
        Assert.Equal(4, run.GetNodeSnapshot("cinta").Content); // the front left at 104; the next entry is at 105
        run.RunUntil(105.5);
        Assert.Equal(5, run.GetNodeSnapshot("cinta").Content);
        Assert.Equal(2, run.GetNodeSnapshot("maquina").ReceivedCount);
        Assert.Equal(1, run.CompletedCount);
        Assert.Equal(5, run.GetNodeSnapshot("cinta").MaxContent);
        Assert.True(run.GetNodeSnapshot("cinta").FullTime > 99);
    }

    [Fact]
    public void After_a_long_stop_parts_leave_one_spacing_apart()
    {
        // The part waiting at the end since 5 goes straight to the machine at 104; the machine then takes one at 204.
        var run = Blocked(4, 1);
        run.RunUntil(204.5);
        Assert.Equal(3, run.GetNodeSnapshot("maquina").ReceivedCount); // 4, 104 and 204
        Assert.Equal(2, run.CompletedCount);
    }

    [Fact]
    public void Spacing_equal_to_length_holds_two()
    {
        var run = Blocked(2, 2);
        run.RunUntil(50);
        Assert.Equal(2, run.GetNodeSnapshot("cinta").Content);
        Assert.Equal(2, run.GetNodeSnapshot("cinta").MaxContent);
    }

    [Fact]
    public void Long_random_run_keeps_invariants()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, new ExponentialDistribution(1), long.MaxValue), RoutingDefinition.To("cinta")),
            new ConveyorNodeDefinition("cinta", new ConveyorDefinition(7, 0.8, 1.3), RoutingDefinition.To("maquina")),
            new ProcessorNodeDefinition("maquina", new ProcessorDefinition(new ExponentialDistribution(0.9))
                { Breakdowns = new BreakdownDefinition(new ExponentialDistribution(60), new ExponentialDistribution(8)) },
                RoutingDefinition.To("cinta2")),
            new ConveyorNodeDefinition("cinta2", new ConveyorDefinition(3, 2, 0.5), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")), seed: 5);
        var capacity = new ConveyorDefinition(7, 0.8, 1.3).Capacity;
        for (var t = 37.3; t <= 20_000; t += 37.3)
        {
            run.RunUntil(t);
                        Assert.InRange(run.GetNodeSnapshot("cinta").Content, 0, capacity);
            Assert.Equal(run.WorkInProcess, new[] { "entrada", "cinta", "maquina", "cinta2" }.Sum(id => (long)run.GetNodeSnapshot(id).Content));
        }
        Assert.Equal(capacity, run.GetNodeSnapshot("cinta").MaxContent);
        // The belt lets at most one part through every s/v = 1,625 s; breakdowns and slow parts take some of that.
        Assert.InRange(run.CompletedCount, 8_000, 20_000 * 0.8 / 1.3 + capacity);
        Assert.True(run.GetStatistics().MeanCompletedTimeInSystem > 7 / 0.8 + 3 / 2d, $"{run.GetStatistics().MeanCompletedTimeInSystem}");
        Assert.Equal(0, run.GetStatistics().MeanCompletedWaitingTime, 12);
    }
}
