using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class ShiftTests
{
    private static ShiftDefinition Shift(double cycle, ShiftEnd end, params (double Start, double End)[] periods) =>
        new(cycle, periods.Select(period => new WorkPeriod(period.Start, period.End)).ToArray()) { AtEnd = end };

    /// <summary>«fuente» puts <paramref name="count"/> parts in «cola» at 0; «cola» feeds the machine «m».</summary>
    private static NetworkRun Line(ProcessorDefinition machine, int count = 100) => new(new NetworkDefinition(
        new SourceNodeDefinition("fuente", new SourceDefinition(0, 0, count), RoutingDefinition.To("cola")),
        new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("m")),
        new ProcessorNodeDefinition("m", machine, RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida")));

    /// <summary>Times at which parts reach the sink from now on, by stepping the run.</summary>
    private static List<double> Exits(NetworkRun run, double until)
    {
        var exits = new List<double>();
        var counted = run.CompletedCount;
        while (run.NextEventTime <= until && run.Step())
            for (; counted < run.CompletedCount; counted++) exits.Add(run.Now);
        return exits;
    }

    private static void Validate(ShiftDefinition shift) => new NetworkDefinition(
        new ProcessorNodeDefinition("m", new ProcessorDefinition(1) { Shifts = shift }, RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida")).Validate();

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Shifts_are_validated(double cycle)
    {
        Assert.ThrowsAny<ArgumentException>(() => Validate(Shift(cycle, ShiftEnd.Finish, (0, 1))));
        foreach (var invalid in new[]
                 {
                     Shift(100, ShiftEnd.Finish),                     // no period
                     Shift(100, ShiftEnd.Finish, (10, 10)),           // empty
                     Shift(100, ShiftEnd.Finish, (50, 110)),          // beyond the cycle
                     Shift(100, ShiftEnd.Finish, (0, 50), (40, 60)),  // overlapping
                     Shift(100, ShiftEnd.Finish, (60, 80), (0, 20))   // out of order
                 })
            Assert.ThrowsAny<ArgumentException>(() => Validate(invalid));
        Validate(Shift(100, ShiftEnd.Finish, (0, 50), (50, 100))); // touching is fine
    }

    [Fact]
    public void At_the_end_of_a_shift_the_part_under_way_is_finished_and_nothing_new_starts()
    {
        // Works [0, 50) of every 100 s, 30 s per part: 0–30, 30–60 (past the end), then 100–130.
        var run = Line(new ProcessorDefinition(30) { Shifts = Shift(100, ShiftEnd.Finish, (0, 50)) });
        Assert.Equal([30, 60, 130], Exits(run, 140));
        run.RunUntil(170);
        var machine = run.GetNodeSnapshot("m");
        Assert.True(machine.IsOffShift);
        Assert.Equal(50 + 20, machine.OffShiftTime, 12);
        // 0–30, 30–60, 100–130 and 130–160, which starts before 150 and runs past it.
        Assert.Equal(120 / 170d, machine.Utilization, 12);
    }

    [Fact]
    public void A_pausing_shift_freezes_the_part_and_goes_on_at_the_next_shift()
    {
        // 0–30; the second part stops at 50 with 10 s left, goes on at 100 and leaves at 110; 110–140.
        var run = Line(new ProcessorDefinition(30) { Shifts = Shift(100, ShiftEnd.Pause, (0, 50)) });
        run.RunUntil(70);
        var machine = run.GetNodeSnapshot("m");
        Assert.True(machine.IsOffShift);
        Assert.False(machine.IsProcessing);
        Assert.Equal(2 / 3d, run.GetMotion().Work.Single().Progress, 12);
        Assert.Equal([110, 140], Exits(run, 150));
    }

    [Fact]
    public void A_late_first_period_and_periods_that_touch_across_the_cycle()
    {
        // Works [20, 60): the parts wait until 20.
        Assert.Equal([50, 80], Exits(Line(new ProcessorDefinition(30) { Shifts = Shift(100, ShiftEnd.Finish, (20, 60)) }), 100));
        // [0, 10) and [90, 100) touch across the end of the cycle: work from 90 to 110 without a break.
        // Pausing: 0–10 + 90–95; 95–110, which finishes just as the shift ends; then 190–205.
        var run = Line(new ProcessorDefinition(15) { Shifts = Shift(100, ShiftEnd.Pause, (0, 10), (90, 100)) });
        Assert.Equal([95, 110, 205], Exits(run, 206));
        Assert.Equal(80 + 80, run.GetNodeSnapshot("m").OffShiftTime, 12);
        // [0, 50) and [50, 80) are one period [0, 80).
        Assert.Equal([30, 60, 90], Exits(Line(new ProcessorDefinition(30) { Shifts = Shift(100, ShiftEnd.Finish, (0, 50), (50, 80)) }), 95));
    }

    [Theory]
    [InlineData(ShiftEnd.Pause, 103)]  // the repair at 65 is off shift: the part goes on at 100
    [InlineData(ShiftEnd.Finish, 68)]  // the part under way goes on as soon as it is repaired
    public void A_repair_off_shift(ShiftEnd end, double exit)
    {
        // 48 s per part from 0; failure at 45 (3 s left), repaired at 65; works [0, 50) of 100.
        var breakdowns = new BreakdownDefinition(new ConstantDistribution(45), new ConstantDistribution(20));
        var run = Line(new ProcessorDefinition(48) { Breakdowns = breakdowns, Shifts = Shift(100, end, (0, 50)) }, count: 1);
        Assert.Equal([exit], Exits(run, 105));
    }

    [Fact]
    public void A_part_waiting_for_operators_when_the_shift_pauses_asks_again_at_the_next_shift()
    {
        // «b» holds the only operator 0–60. «a» (works [0, 50), pausing) waits for it from 0, withdraws at 50,
        // so the operator is free at 60; «a» asks again at 100 and leaves at 110.
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("fb", new SourceDefinition(0, 0, 1), RoutingDefinition.To("b")),
            new SourceNodeDefinition("fa", new SourceDefinition(0, 0, 1), RoutingDefinition.To("a")),
            new ProcessorNodeDefinition("b", new ProcessorDefinition(60) { Operators = new OperatorUse("gente") }, RoutingDefinition.To("salida")),
            new ProcessorNodeDefinition("a", new ProcessorDefinition(10) { Operators = new OperatorUse("gente"), Shifts = Shift(100, ShiftEnd.Pause, (0, 50)) },
                RoutingDefinition.To("salida")),
            new OperatorPoolNodeDefinition("gente", new OperatorPoolDefinition(1)),
            new SinkNodeDefinition("salida")));
        run.RunUntil(70);
        Assert.Equal(0, run.GetNodeSnapshot("gente").Content);
        Assert.Equal(0, run.GetNodeSnapshot("gente").WaitingRequests);
        Assert.False(run.GetNodeSnapshot("a").IsWaitingOperator);
        Assert.Equal(1, run.CompletedCount); // «b» at 60
        Assert.Equal([110], Exits(run, 120));
    }

    [Fact]
    public void A_vehicle_that_arrives_off_shift_waits_with_the_part()
    {
        // The cart takes 60 s to the machine, which works [0, 50): it delivers at 100 and the part leaves at 105.
        var run = new NetworkRun(new NetworkDefinition(
                new SourceNodeDefinition("fuente", new SourceDefinition(0, 0, 1), RoutingDefinition.To("cola")),
                new QueueNodeDefinition("cola", new QueueDefinition(), new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("m")) { TransporterId = "carros" }),
                new TransporterPoolNodeDefinition("carros", new TransporterPoolDefinition(1, 1)),
                new ProcessorNodeDefinition("m", new ProcessorDefinition(5) { Shifts = Shift(100, ShiftEnd.Finish, (0, 50)) }, RoutingDefinition.To("salida")),
                new SinkNodeDefinition("salida")),
            positions: new Dictionary<string, PlantPoint> { ["cola"] = new(0, 0), ["carros"] = new(0, 0), ["m"] = new(60, 0), ["salida"] = new(70, 0) });
        run.RunUntil(80);
        Assert.Equal(1, run.GetNodeSnapshot("carros").Content);
        Assert.Equal(0, run.GetNodeSnapshot("m").Content);
        Assert.Equal([105], Exits(run, 110));
    }

    [Fact]
    public void A_batch_whose_wait_ran_out_off_shift_starts_with_the_next_shift()
    {
        // One part at 45 for a batch of 3 that waits at most 10 s: the wait runs out at 55, off shift;
        // the batch starts at 100 and leaves at 105.
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("fuente", new SourceDefinition(45, 0, 1), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(5) { Batch = new BatchDefinition(3, 10), Shifts = Shift(100, ShiftEnd.Finish, (0, 50)) },
                RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.RunUntil(70);
        Assert.False(run.GetNodeSnapshot("m").IsCollecting);
        Assert.Equal([105], Exits(run, 110));
    }
}
