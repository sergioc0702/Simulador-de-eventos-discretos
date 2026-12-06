using Simulador.Application.Analysis;
using Simulador.Engine;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class CourseChartsTests
{
    [Fact]
    public void HistogramUsesFreedmanDiaconisAndTypeSevenPercentiles()
    {
        var small = CourseCharts.Histogram([1, 2, 2, 3, 10]);
        Assert.Equal(5, small.Count);
        Assert.Equal(3.6, small.Mean, 10);
        Assert.Equal(2, small.P50);
        Assert.Equal(new[] { 3, 1, 0, 0, 0, 0, 0, 1 }, small.Bins.Select(bin => bin.Count));
        var large = CourseCharts.Histogram(Enumerable.Range(1, 100).Select(i => (double)i).ToArray());
        Assert.Equal(90.1, large.P90, 10);
        Assert.Single(CourseCharts.Histogram([2, 2, 2]).Bins);
    }

    [Fact]
    public void HourlyOutputCountsOnlyTheMeasuredWindow()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new(0, 1800, 5), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.StartRecording();
        run.RunUntil(10_800);
        var table = CourseCharts.OutputByPeriod(run.Recording!, 10_800, 1800);
        Assert.Equal(3600, table.Period);
        Assert.Equal(new[] { 1L, 2L, 1L }, table.Rows.Select(row => row.Counts.Values.Single()));
    }

    [Theory]
    [InlineData(false, 3)]
    [InlineData(true, 2)]
    public void OutputDoesNotPresentUnobservedIntervalsAsZeros(bool limited, double through)
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new(0, 1, 10), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.StartRecording(limited ? new Simulador.Engine.Recording.RecordingLimits(MaxCompletions: 2) : null);
        run.RunUntil(3);
        var table = CourseCharts.OutputByPeriod(run.Recording!, 10, 0);
        Assert.Equal(0.5, table.Period);
        Assert.Equal(through, table.Rows[^1].End);
        Assert.Equal(limited ? 2 : 3, table.Rows.Sum(row => row.Counts.Values.Sum()));
    }

    [Fact]
    public void SankeyCountsAndDepthMatchAYShapedNetwork()
    {
        var network = new NetworkDefinition(
            new SourceNodeDefinition("entrada", new(0, 2, 4), RoutingDefinition.To("maquina")),
            new ProcessorNodeDefinition("maquina", new(1), new(RoutingRule.RoundRobin, new("a"), new("b"))),
            new SinkNodeDefinition("a"), new SinkNodeDefinition("b"));
        var run = new NetworkRun(network);
        run.StartRecording();
        run.RunUntil(10);
        var diagram = CourseCharts.Flow(run.Recording!, network);
        Assert.Equal(new[] { 0, 1, 2, 2 }, diagram.Nodes.Select(node => node.Depth));
        Assert.Equal(new[] { 4L, 4L, 2L, 2L }, diagram.Nodes.Select(node => node.Count));
        Assert.Equal(new[] { 4L, 2L, 2L }, diagram.Links.Select(link => link.Count));
    }

    [Fact]
    public void TraceLeavesTheLastTimeOpenForAnUnfinishedPart()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new(0, 2, 1), RoutingDefinition.To("maquina")),
            new ProcessorNodeDefinition("maquina", new(20), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.StartRecording();
        run.RunUntil(10);
        var trace = CourseCharts.Trace(run.Recording!, 1)!;
        Assert.Equal(new[] { "entrada", "maquina" }, trace.Steps.Select(step => step.NodeId));
        Assert.Null(trace.Steps[^1].Left);
        Assert.Null(CourseCharts.Trace(run.Recording!, 2));
        Assert.Null(CourseCharts.LongestStay(run.Recording!, 0));
    }

    [Fact]
    public void GanttUsesTheMachineStateKeys()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new(2, 1, 10), RoutingDefinition.To("maquina")),
            new ProcessorNodeDefinition("maquina", new(1)
            {
                Setup = new(0.5, SetupMode.Always), Shifts = new(20, [new(1, 18)]), Breakdowns = new(7, 2)
            }, RoutingDefinition.To("lenta")),
            new ProcessorNodeDefinition("lenta", new(5), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.StartRecording();
        run.RunUntil(40);
        var bars = CourseCharts.Gantt(run.Recording!, ["maquina"]).Single().Bars;
        Assert.Equal(MachineStates.Keys.OrderBy(key => key.State),
            bars.Select(bar => bar.State).Distinct().OrderBy(key => key.State));
    }

    [Fact]
    public void WalkingOperatorsReportCompletedTrips()
    {
        var network = new NetworkDefinition(
            new SourceNodeDefinition("entrada", new(0, 1, 1), RoutingDefinition.To("maquina")),
            new OperatorPoolNodeDefinition("equipo", new(1) { WalkSpeed = 1, ReturnHome = true }),
            new ProcessorNodeDefinition("maquina", new(1) { Operators = new("equipo", 1) }, RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida"));
        var run = new NetworkRun(network, positions: new Dictionary<string, PlantPoint>
        { ["equipo"] = new(0, 0), ["maquina"] = new(3, 0) });
        run.RunUntil(10);
        var row = CourseCharts.Distances(run.GetSnapshot()).Single();
        Assert.Equal((6d, 2L, 3d), (row.Metres, row.Trips, row.MetresPerTrip));
    }

    [Fact]
    public void AWalkCountsWhenItsOperatorArrivesBeforeTheRestOfTheGroup()
    {
        var network = new NetworkDefinition(
            new SourceNodeDefinition("uno", new(0, 1, 1), RoutingDefinition.To("a")),
            new SourceNodeDefinition("dos", new(10, 1, 1), RoutingDefinition.To("b")),
            new OperatorPoolNodeDefinition("equipo", new(2) { WalkSpeed = 1 }),
            new ProcessorNodeDefinition("a", new(1) { Operators = new("equipo", 1) }, RoutingDefinition.To("salida")),
            new ProcessorNodeDefinition("b", new(1) { Operators = new("equipo", 2) }, RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida"));
        var run = new NetworkRun(network, positions: new Dictionary<string, PlantPoint>
        { ["equipo"] = new(0, 0), ["a"] = new(4, 0), ["b"] = new(10, 0) });
        run.RunUntil(17);
        Assert.Equal(2, CourseCharts.Distances(run.GetSnapshot()).Single().Trips);
        run.RunUntil(22);
        Assert.Equal(3, CourseCharts.Distances(run.GetSnapshot()).Single().Trips);
    }

    [Fact]
    public void DistancesUseTheRunStatistics()
    {
        var fleet = new NodeSnapshot("carros", FlowNodeKind.Transporters, 0, false, false, 0, 0, null, null, null)
        { Distance = 75, Trips = 3 };
        var rows = CourseCharts.Distances(new NetworkSnapshot(10, 0, 0, [fleet], false));
        Assert.Equal((75d, 3L, 25d), (rows[0].Metres, rows[0].Trips, rows[0].MetresPerTrip));
    }
}
