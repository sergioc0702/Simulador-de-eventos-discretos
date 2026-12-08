using Simulador.Engine.Recording;
using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class AgvTests
{
    [Fact]
    public void A_vehicle_recharges_proportionally_before_the_next_trip()
    {
        var run = Line(vehicles: 1, requests: 2, new(30, 5, 30, 1));
        run.StartRecording();
        run.RecordEvents(true);
        run.RunUntil(25);
        var fleet = run.GetNodeSnapshot("agv");
        Assert.Equal(1, fleet.ChargingVehicles);
        Assert.Equal(50, fleet.BatteryPercent!.Value, 8);
        Assert.Equal(1, run.CompletedCount);

        run.RunUntil(55);
        Assert.Equal(new[] { 10d, 50d }, run.Recording!.Completions.Select(row => row.Completed));
        Assert.Contains(run.Recording.Events, item => item.Kind == CalendarEventKind.AgvCharged && item.Time == 40);
        run.RunUntil(65);
        Assert.Equal(40, run.GetNodeSnapshot("agv").Distance, 8);
    }

    [Fact]
    public void Two_vehicles_share_one_charging_slot()
    {
        var run = Line(vehicles: 2, requests: 4, new(30, 5, 30, 1));
        run.StartRecording();
        run.RecordEvents(true);
        run.RunUntil(25);
        var fleet = run.GetNodeSnapshot("agv");
        Assert.Equal((1, 1), (fleet.ChargingVehicles, fleet.WaitingForCharger));
        run.RunUntil(75);
        Assert.Equal(new[] { 10d, 10d, 50d, 70d }, run.Recording!.Completions.Select(row => row.Completed));
    }

    [Fact]
    public void A_trip_requires_enough_charge_to_return_with_the_reserve()
    {
        var run = Line(vehicles: 1, requests: 1, new(24, 5, 30, 1));
        var error = Assert.Throws<InvalidOperationException>(() => run.RunUntil(100));
        Assert.Contains("autonomía", error.Message);
        Assert.Contains("regreso", error.Message);
    }

    [Fact]
    public void Waiting_for_an_exclusive_aisle_does_not_spend_battery()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("normal", new SourceDefinition(0, 1, 1),
                new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("salida")) { TransporterId = "carro" }),
            new SourceNodeDefinition("guiado", new SourceDefinition(0, 1, 1),
                new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("salida")) { TransporterId = "agv" }),
            new TransporterPoolNodeDefinition("carro", new TransporterPoolDefinition(1, 1)),
            new TransporterPoolNodeDefinition("agv", new TransporterPoolDefinition(1, 1) { Battery = new(30, 5, 30, 1) }),
            new WaypointNodeDefinition("a", new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("b") { Exclusive = true })),
            new WaypointNodeDefinition("b", RoutingDefinition.None), new SinkNodeDefinition("salida")),
            positions: new Dictionary<string, PlantPoint>
            {
                ["normal"] = new(0, 0), ["guiado"] = new(0, 0), ["carro"] = new(0, 0), ["agv"] = new(0, 0),
                ["a"] = new(0, 0), ["b"] = new(10, 0), ["salida"] = new(10, 0)
            });
        run.RunUntil(5);
        var waiting = Assert.Single(run.GetMotion().Vehicles, vehicle => vehicle.PoolId == "agv");
        Assert.False(waiting.Moving);
        Assert.Equal(100, run.GetNodeSnapshot("agv").BatteryPercent!.Value, 9);
        run.RunUntil(15);
        Assert.Equal(25d / 30 * 100, run.GetNodeSnapshot("agv").BatteryPercent!.Value, 9);
        run.RunUntil(31);
        Assert.Equal(10d / 30 * 100, run.GetNodeSnapshot("agv").BatteryPercent!.Value, 9);
        Assert.Equal(2, run.CompletedCount);
    }

    [Theory]
    [InlineData(0, 0, 30, 1)]
    [InlineData(30, 30, 30, 1)]
    [InlineData(30, -1, 30, 1)]
    [InlineData(30, 5, 0, 1)]
    [InlineData(30, 5, 30, 0)]
    public void Invalid_battery_settings_are_rejected(double range, double reserve, double charge, int slots)
    {
        var battery = new AgvBatteryDefinition(range, reserve, charge, slots);
        Assert.Throws<ArgumentException>(() => Line(vehicles: 1, requests: 1, battery));
    }

    private static NetworkRun Line(int vehicles, int requests, AgvBatteryDefinition battery)
    {
        var nodes = Enumerable.Range(0, requests).Select(i => (FlowNodeDefinition)new SourceNodeDefinition($"entrada{i}",
            new SourceDefinition(i < vehicles ? 0 : 1, 1, 1),
            new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("salida")) { TransporterId = "agv" })).ToList();
        nodes.Add(new TransporterPoolNodeDefinition("agv", new TransporterPoolDefinition(vehicles, 1) { Battery = battery }));
        nodes.Add(new SinkNodeDefinition("salida"));
        var positions = nodes.ToDictionary(node => node.Id, node => new PlantPoint(node.Id == "salida" ? 10 : 0, 0));
        return new(new NetworkDefinition([.. nodes]), positions: positions, inspectEvents: true);
    }
}
