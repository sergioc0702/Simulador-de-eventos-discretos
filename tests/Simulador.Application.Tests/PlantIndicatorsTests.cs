using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public class PlantIndicatorsTests
{
    private static RunSession Line(double horizon, double warmUp, int count = 1) =>
        new(new SimulationProject("Indicadores", new NetworkDefinition(
            new SourceNodeDefinition("a", new SourceDefinition(0, 10, count), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(4), RoutingDefinition.To("fin")),
            new SinkNodeDefinition("fin")), new RunSettings(horizon) { WarmUp = warmUp }));

    [Fact]
    public async Task Sparse_indicators_do_not_allocate_a_window_for_every_unselected_node()
    {
        var nodes = Enumerable.Range(0, 200).SelectMany(i => new FlowNodeDefinition[] {
            new SourceNodeDefinition($"a{i}", new SourceDefinition(0, 10, 4), RoutingDefinition.To($"z{i}")),
            new SinkNodeDefinition($"z{i}") }).ToArray();
        var run = new RunSession(new SimulationProject("Carga", new NetworkDefinition(nodes), new RunSettings(40)));
        await run.RunAsync();
        string[] ids = ["z199", "absent", "a0", "z199"];
        var cards = run.Indicators(ids);
        Assert.Equal(["a0", "z199"], cards.Select(c => c.Window.Id));
        Assert.All(cards, card => Assert.Equal(360, card.Rate));
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 10; i++) run.Indicators(ids);
        Assert.True(GC.GetAllocatedBytesForCurrentThread() - before < 100_000);
    }

    [Fact]
    public async Task Calendar_counts_the_last_complete_civil_hour_excluding_partial_hours()
    {
        var project = new SimulationProject("Turno", new NetworkDefinition(
            new SourceNodeDefinition("a", new SourceDefinition(0, 1800, 4), RoutingDefinition.To("fin")),
            new SinkNodeDefinition("fin")), new RunSettings(5500) {
                Calendar = new ProjectCalendar(new DateTimeOffset(2026, 1, 1, 8, 30, 0, TimeSpan.Zero))
            });
        var session = new RunSession(project);
        await session.RunAsync();
        var card = Assert.Single(session.Indicators(["fin"]));
        Assert.Equal(4, card.Window.Transferred);
        Assert.Equal(2, card.CalendarCount);
        Assert.Equal(9, card.CalendarHour!.Value.Hour);
    }

    [Fact]
    public async Task Rate_uses_measured_seconds_and_distinguishes_the_last_complete_interval()
    {
        var session = Line(30, 0);
        Assert.Empty(session.Indicators(["fin"]));
        await session.RunAsync();
        var sink = Assert.Single(session.Indicators(["fin"]));
        Assert.Equal(1, sink.Window.Transferred);
        Assert.Equal(120, sink.Rate, 8);
        Assert.Equal(30, sink.Seconds);
        Assert.Equal(4, sink.MeanTime);
        Assert.Equal(0, sink.IntervalRate);
        Assert.Equal(0.15, sink.IntervalSeconds, 8);
    }

    [Fact]
    public async Task Warmup_excludes_early_departures_and_states_follow_the_measured_window()
    {
        var session = Line(40, 15, 4);
        await session.StepAsync();
        Assert.Empty(session.Indicators(["m"]));
        await session.RunAsync();
        var cards = session.Indicators(["m", "fin", "removed"]);
        Assert.Equal(2, cards.Count);
        var machine = cards.Single(c => c.Window.Id == "m");
        var sink = cards.Single(c => c.Window.Id == "fin");
        Assert.Equal(2, sink.Window.Transferred);
        Assert.Equal(288, sink.Rate, 8);
        Assert.Equal(8d / 25, machine.Window.Utilization, 8);
        Assert.Equal(1, machine.States.Sum(s => s.Fraction), 8);
        Assert.Equal(4, sink.MeanTime);
    }
}
