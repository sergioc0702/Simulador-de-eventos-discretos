using Simulador.Application.Analysis;
using Simulador.Application.Execution;
using Simulador.Engine;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class CostSheetTests
{
    [Fact]
    public void RatesMustBeFiniteNonnegativeAndBelongToTheElement()
    {
        foreach (var cost in new[] { new CostDefinition(PerMetre: 1), new CostDefinition(PerPart: -1),
                     new CostDefinition(PerHourIdle: double.PositiveInfinity) })
        {
            var network = new NetworkDefinition(new ProcessorNodeDefinition("maquina", new(1), RoutingDefinition.To("salida")) { Cost = cost },
                new SinkNodeDefinition("salida"));
            Assert.Contains("costo", Assert.ThrowsAny<ArgumentException>(network.Validate).Message, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void CostsMatchTheMeasuredWindow()
    {
        var project = new SimulationProject("costos", new NetworkDefinition(
            new ProcessorNodeDefinition("maquina", new(1), RoutingDefinition.To("salida")) { Cost = new(10, 2, 0.5) },
            new QueueNodeDefinition("cola", new(), RoutingDefinition.To("maquina")) { Cost = new(PerPartHour: 0.1) },
            new TransporterPoolNodeDefinition("carros", new(2, 1)) { Cost = new(PerMetre: 0.125) },
            new SinkNodeDefinition("salida")), new RunSettings());
        var before = new NetworkSnapshot(3600, 0, 10, [
            Node("maquina", FlowNodeKind.Processor) with { BusyTime = 1800, IdleTime = 1800, ProcessedCount = 5 },
            Node("cola", FlowNodeKind.Queue) with { MeanContent = 2 },
            Node("carros", FlowNodeKind.Transporters) with { Distance = 10 }], false);
        var after = new NetworkSnapshot(14_400, 0, 40, [
            Node("maquina", FlowNodeKind.Processor) with { BusyTime = 9000, IdleTime = 5400, ProcessedCount = 35 },
            Node("cola", FlowNodeKind.Queue) with { MeanContent = 3.5 },
            Node("carros", FlowNodeKind.Transporters) with { Distance = 34 }], false);
        var sheet = CostSheet.Between(project, before, after);
        Assert.Equal(37, sheet.Rows.Single(row => row.Id == "maquina").Amount, 10);
        Assert.Equal(1.2, sheet.Rows.Single(row => row.Id == "cola").Amount, 10);
        Assert.Equal(3, sheet.Rows.Single(row => row.Id == "carros").Amount, 10);
        Assert.Equal(41.2, sheet.Total, 10);
        Assert.Equal(41.2 / 30, sheet.PerCompletedPart, 10);
    }

    [Fact]
    public async Task ATripAcrossWarmUpChargesOnlyTheMetresTravelledInTheWindow()
    {
        var route = new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("salida")) { TransporterId = "carros" };
        var network = new NetworkDefinition(new SourceNodeDefinition("entrada", new(0, 1, 1), route),
            new TransporterPoolNodeDefinition("carros", new(1, 10)) { Cost = new(PerMetre: 1) },
            new SinkNodeDefinition("salida"));
        var layout = new ProjectLayout(new Dictionary<string, NodePosition>
        { ["entrada"] = new(0, 0), ["carros"] = new(0, 0), ["salida"] = new(100, 0) });
        var project = new SimulationProject("Viaje", network, new RunSettings(10) { WarmUp = 5 }, layout);
        var session = new RunSession(project);
        Assert.Equal(RunStop.Paused, await session.RunAsync(stopAt: 5));
        Assert.Equal(50, CourseCharts.Distances(session.Latest).Single().Metres, 9);
        Assert.Equal(RunStop.Finished, await session.RunAsync());
        Assert.Equal(50, session.ObservedCosts!.Total, 9);
    }

    [Fact]
    public async Task ReplicationsCalculateTheirOwnCosts()
    {
        var project = new SimulationProject("costos", new NetworkDefinition(
            new SourceNodeDefinition("entrada", new(0, 1, 4), RoutingDefinition.To("salida")) { Cost = new(PerPart: 2) },
            new SinkNodeDefinition("salida") { Cost = new(PerPart: 0.5) }), new RunSettings { Horizon = 10, WarmUp = 1, Replications = 3 });
        var result = (await new ProjectRunner().RunAsync(project)).Experiment!;
        Assert.All(result.Replications, run => Assert.Equal(7.5, run.Costs!.Total));
        Assert.Equal(7.5, result.Summary.CostTotal.Mean);
        Assert.Equal(2.5, result.Summary.CostPerPart.Mean);
    }

    private static NodeSnapshot Node(string id, FlowNodeKind kind) => new(id, kind, 0, false, false, 0, 0, null, null, null);
}
