using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class SeriesTests
{
    // Arrivals at 0, 10, 20, 30; processing 4 s; horizon 40: intervals of 0,2 s.
    private static SimulationProject Reference() => new("Referencia", new NetworkDefinition(
        new SourceNodeDefinition("entrada", new SourceDefinition(0, 10, 4), RoutingDefinition.To("cola")),
        new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
        new ProcessorNodeDefinition("maquina", new ProcessorDefinition(4), RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida")), new RunSettings(40));

    private static SimulationProject Line(double horizon = 2000, double warmUp = 0, int replications = 1, int seed = 11) => new("Línea", new NetworkDefinition(
        new SourceNodeDefinition("s", new SourceDefinition(0, new ExponentialDistribution(3), long.MaxValue), RoutingDefinition.To("q")),
        new QueueNodeDefinition("q", new QueueDefinition(5), RoutingDefinition.To("m")),
        new ProcessorNodeDefinition("m", new ProcessorDefinition(new ExponentialDistribution(2.8)), RoutingDefinition.To("out")),
        new SinkNodeDefinition("out")), new RunSettings(horizon, Seed: seed) { WarmUp = warmUp, Replications = replications });

    private static IReadOnlyList<double> Of(RunSeries series, SeriesKind kind, string? node = null) =>
        series.Values[series.Measures.ToList().IndexOf(new SeriesMeasure(kind, node))];

    private static void Close(IReadOnlyList<double> expected, IReadOnlyList<double> actual)
    {
        Assert.Equal(expected.Count, actual.Count);
        for (var i = 0; i < expected.Count; i++) Assert.Equal(expected[i], actual[i], 9);
    }

    [Fact]
    public async Task The_run_is_measured_in_200_equal_intervals()
    {
        var series = (await new ProjectRunner().RunAsync(Reference())).Experiment!.Series!;
        Assert.Equal((RunSeries.Intervals, 1, 40d, 0.2), (series.Count, series.Replications, series.Horizon, series.Interval));
        Assert.Equal(["En el sistema", "Salidas por hora", "Contenido · entrada", "Contenido · cola", "Contenido · maquina", "Utilización · maquina"],
            series.Measures.Select(measure => measure.Label));
        Assert.All(series.Values, values => Assert.Equal(200, values.Count));
        Assert.Equal((0, 0.2, 39.8, 40), (series.Start(0), series.End(0), series.Start(199), series.End(199)));

        // Each part is in the machine for 4 s from its arrival and leaves at 4, 14, 24 and 34 s.
        var busy = Of(series, SeriesKind.Utilization, "maquina");
        Assert.Equal(1, busy[0], 12);
        Assert.Equal(1, busy[19], 12);
        Assert.Equal(0, busy[20], 12);
        Assert.Equal(1, busy[50], 12);
        Close(busy, Of(series, SeriesKind.WorkInProcess));
        Assert.All(Of(series, SeriesKind.Content, "cola"), value => Assert.Equal(0, value));
        var outputs = Of(series, SeriesKind.OutputsPerHour);
        Assert.Equal([20, 70, 120, 170], outputs.Select((value, index) => (value, index)).Where(item => item.value > 0).Select(item => item.index));
        Assert.Equal(3600 / 0.2, outputs[20], 9);
    }

    [Fact]
    public async Task The_mean_of_the_intervals_is_the_mean_of_the_run()
    {
        var result = await new ProjectRunner().RunAsync(Line());
        var series = result.Experiment!.Series!;
        var window = result.Experiment.Replications.Single().Window;
        Assert.Equal(window.MeanWorkInProcess, Of(series, SeriesKind.WorkInProcess).Average(), 9);
        Assert.Equal(window.ThroughputPerHour, Of(series, SeriesKind.OutputsPerHour).Average(), 9);
        Assert.Equal(window.Nodes.Single(node => node.Id == "m").Utilization, Of(series, SeriesKind.Utilization, "m").Average(), 9);
        Assert.Equal(window.Nodes.Single(node => node.Id == "q").MeanContent, Of(series, SeriesKind.Content, "q").Average(), 9);
    }

    [Fact]
    public async Task With_replications_each_interval_is_the_mean_of_the_replications()
    {
        var series = (await new ProjectRunner().RunAsync(Line(replications: 3))).Experiment!.Series!;
        Assert.Equal(3, series.Replications);
        var singles = new List<RunSeries>();
        foreach (var seed in new[] { 11, 12, 13 }) singles.Add((await new ProjectRunner().RunAsync(Line(seed: seed))).Experiment!.Series!);
        for (var measure = 0; measure < series.Measures.Count; measure++)
            for (var interval = 0; interval < RunSeries.Intervals; interval += 17)
                Assert.Equal(singles.Average(single => single.Values[measure][interval]), series.Values[measure][interval], 9);
    }

    [Fact]
    public async Task Replications_are_added_in_order_whatever_the_scheduling()
    {
        var project = Line(horizon: 600, replications: 12, warmUp: 50);
        var first = (await new ProjectRunner().RunAsync(project)).Experiment!.Series!;
        var second = (await new ProjectRunner().RunAsync(project)).Experiment!.Series!;
        Assert.Equal(first.Values.SelectMany(values => values), second.Values.SelectMany(values => values));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(155)]
    public async Task A_session_paused_and_stepped_records_the_same_series(double warmUp)
    {
        var project = Line(warmUp: warmUp);
        var expected = (await new ProjectRunner().RunAsync(project)).Experiment!.Series!;
        var session = new RunSession(project, TimeSpan.Zero);
        Assert.Equal(0, session.Series.Count);
        while (session.Now < 37) await session.StepAsync();
        // Before each event, the intervals that end at or before it are recorded.
        Assert.Equal((int)Math.Floor(session.Now / 10), session.Series.Count);
        Assert.Equal(RunStop.Paused, await session.RunAsync(stopAt: 1000));
        // At a boundary: the interval that ends there is recorded.
        var partial = session.Series;
        Assert.Equal(100, partial.Count);
        Assert.Equal(expected.Values[0].Take(100), partial.Values[0]);
        await session.RunAsync(stopAt: 1234.5);
        Assert.Equal(RunStop.Finished, await session.RunAsync());
        var finished = await session.FinishAsync();
        Assert.Equal(expected.Values.SelectMany(values => values), session.Series.Values.SelectMany(values => values));
        Assert.Equal(expected.Values.SelectMany(values => values), finished.Experiment!.Series!.Values.SelectMany(values => values));
    }

    [Fact]
    public async Task Groups_report_their_utilization_and_sinks_are_left_out()
    {
        var project = new SimulationProject("Operarios", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 5, 10), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(2) { Operators = new OperatorUse("op", 1, OperatorMode.Processing) }, RoutingDefinition.To("out")),
            new OperatorPoolNodeDefinition("op", new OperatorPoolDefinition(1)),
            new SinkNodeDefinition("out")), new RunSettings(100));
        var series = (await new ProjectRunner().RunAsync(project)).Experiment!.Series!;
        Assert.Equal(["En el sistema", "Salidas por hora", "Contenido · s", "Contenido · m", "Utilización · m", "Utilización · op"],
            series.Measures.Select(measure => measure.Label));
        Close(Of(series, SeriesKind.Utilization, "m"), Of(series, SeriesKind.Utilization, "op"));
    }
}
