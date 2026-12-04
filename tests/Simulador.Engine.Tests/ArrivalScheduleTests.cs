using Simulador.Engine.Flow;
using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class ArrivalScheduleTests
{
    private const double Hour = 3600;

    private static ShiftDefinition Schedule(double cycle, params (double Start, double End)[] periods) =>
        new(cycle, periods.Select(period => new WorkPeriod(period.Start, period.End)).ToArray());

    /// <summary>«fuente» sends straight to «salida»: each part leaves the moment it arrives.</summary>
    private static NetworkRun Line(SourceDefinition source) => new(new NetworkDefinition(
        new SourceNodeDefinition("fuente", source, RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida")));

    /// <summary>Times at which parts are created from now on, by stepping the run.</summary>
    private static List<double> Arrivals(NetworkRun run, int count)
    {
        var times = new List<double>();
        var created = run.CreatedCount;
        while (times.Count < count && run.Step())
            for (; created < run.CreatedCount; created++) times.Add(run.Now);
        return times;
    }

    [Fact]
    public void The_work_clock_counts_only_the_time_inside_the_periods()
    {
        // [10, 30) and [60, 100) of 100 s, the second up to the end of the cycle: 60 s of work per cycle.
        var clock = new WorkClock(Schedule(100, (10, 30), (60, 100)));
        Assert.Equal(0, clock.WorkBefore(5));
        Assert.Equal(15, clock.WorkBefore(25));
        Assert.Equal(20, clock.WorkBefore(45));
        Assert.Equal(60 + 20 + 5, clock.WorkBefore(165));
        Assert.False(clock.IsWorking(30));
        Assert.True(clock.IsWorking(60));
        Assert.True(clock.IsWorking(99.5));
        Assert.Equal(10, clock.Next(0));
        Assert.Equal(60, clock.Next(30));
        Assert.Equal(25, clock.Next(25));
        Assert.Equal(110, clock.Next(100));
        // From 25: 5 s to 30, then 15 s from 60.
        Assert.Equal(75, clock.Add(25, 20));
        // Exactly the end of a period: the next period's start.
        Assert.Equal(60, clock.Add(25, 5));
        // Many cycles at once: 10 cycles of 60 s, then 20 s in [10, 30) and 10 s from 60.
        Assert.Equal(1000 + 60 + 10, clock.Add(0, 630));
    }

    [Fact]
    public void Arrivals_happen_only_inside_the_schedule_and_the_interval_waits_outside()
    {
        // Every hour, open from 8:00 to 17:00: 8, 9, …, 16 and then 8:00 the next day.
        var run = Line(new SourceDefinition(0, 1 * Hour, 100) { Schedule = Schedule(24 * Hour, (8 * Hour, 17 * Hour)) });
        Assert.Equal([.. Enumerable.Range(8, 9).Select(hour => hour * Hour), 32 * Hour, 33 * Hour], Arrivals(run, 11));

        // A first arrival inside the schedule keeps its time.
        run = Line(new SourceDefinition(9.5 * Hour, 1 * Hour, 100) { Schedule = Schedule(24 * Hour, (8 * Hour, 17 * Hour)) });
        Assert.Equal([9.5 * Hour, 10.5 * Hour], Arrivals(run, 2));

        // Open [0, 50) of 100 s, every 30 s: 0, 30, then 20 s left of the next interval at 100 → 110.
        run = Line(new SourceDefinition(0, 30, 100) { Schedule = Schedule(100, (0, 50)) });
        Assert.Equal([0, 30, 110, 140, 220], Arrivals(run, 5));

        // An interval longer than several cycles of a short schedule: 35 s of work in [0, 10) of 100.
        run = Line(new SourceDefinition(0, 35, 100) { Schedule = Schedule(100, (0, 10)) });
        Assert.Equal([0, 305, 700, 1005], Arrivals(run, 4));
    }

    [Fact]
    public void A_part_that_leaves_after_closing_starts_the_interval_at_the_next_opening()
    {
        // The machine takes 70 s and has no queue in front. Part 1 arrives at 0; part 2 at 10 waits in
        // the source until 70, after closing at 50; the next interval starts at 100 and part 3 arrives at 110.
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("fuente", new SourceDefinition(0, 10, 100) { Schedule = Schedule(100, (0, 50)) }, RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(70), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        Assert.Equal([0, 10, 110], Arrivals(run, 3));
    }

    [Fact]
    public void The_source_reports_the_time_outside_its_schedule()
    {
        var run = Line(new SourceDefinition(0, 30, 100) { Schedule = Schedule(100, (0, 50)) });
        run.RunUntil(170);
        var source = run.GetNodeSnapshot("fuente");
        Assert.True(source.IsOffShift);
        Assert.Equal(50 + 20, source.OffShiftTime, 12);
        run.RunUntil(210);
        Assert.False(run.GetNodeSnapshot("fuente").IsOffShift);

        var always = Line(new SourceDefinition(0, 30, 100));
        always.RunUntil(170);
        Assert.False(always.GetNodeSnapshot("fuente").IsOffShift);
        Assert.Equal(0, always.GetNodeSnapshot("fuente").OffShiftTime);
    }

    [Fact]
    public void A_source_schedule_cannot_pause()
    {
        var pausing = Schedule(100, (0, 50)) with { AtEnd = ShiftEnd.Pause };
        var error = Assert.ThrowsAny<ArgumentException>(() => new NetworkDefinition(
            new SourceNodeDefinition("fuente", new SourceDefinition(0, 30, 100) { Schedule = pausing }, RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")).Validate());
        Assert.Contains("pause", error.Message);
        Assert.ThrowsAny<ArgumentException>(() => new NetworkDefinition(
            new SourceNodeDefinition("fuente", new SourceDefinition(0, 30, 100) { Schedule = Schedule(100, (50, 20)) }, RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")).Validate());
    }
}
