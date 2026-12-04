using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class MultiLoadTests
{
    private static TransporterPoolNodeDefinition Fleet(int capacity, double load, double unload = 1) =>
        new("carros", new TransporterPoolDefinition(1, 1, load, unload) { Capacity = capacity });

    private static Dictionary<string, PlantPoint> At(params (string Id, double X, double Y)[] points) =>
        points.ToDictionary(point => point.Id, point => new PlantPoint(point.X, point.Y), StringComparer.Ordinal);

    /// <summary>All <paramref name="count"/> parts are in the queue «cola» at 0 and leave it by vehicle.</summary>
    private static FlowNodeDefinition[] Waiting(int count, RoutingDefinition routing) =>
    [
        new SourceNodeDefinition("fuente", new SourceDefinition(0, 0, count), RoutingDefinition.To("cola")),
        new QueueNodeDefinition("cola", new QueueDefinition(), routing)
    ];

    private static RoutingDefinition Via(RoutingRule rule, params string[] targets) =>
        new(rule, targets.Select(target => new RouteDefinition(target)).ToArray()) { TransporterId = "carros" };

    [Fact]
    public void Capacity_is_validated()
    {
        foreach (var capacity in new[] { 0, 1001 })
            Assert.ThrowsAny<ArgumentException>(() => new NetworkDefinition(Fleet(capacity, 0)).Validate());
    }

    [Fact]
    public void A_vehicle_loads_what_is_ready_up_to_its_capacity()
    {
        // Capacity 3, 1 s per part to load and unload, 10 m at 1 m/s. Loads parts 1–3 (0–3), unloads them
        // at 13, 14 and 15; back for parts 4 and 5 (16–26), loads them (26–28) and unloads at 38 and 39.
        var run = new NetworkRun(new NetworkDefinition(
                [.. Waiting(5, Via(RoutingRule.Fixed, "salida")), Fleet(3, 1), new SinkNodeDefinition("salida")]),
            positions: At(("cola", 0, 0), ("carros", 0, 0), ("salida", 10, 0)));
        run.RunUntil(5);
        Assert.Equal(new VehicleMotion("carros", 0, new PlantPoint(2, 0), Load: 3, Moving: true), run.GetMotion().Vehicles.Single());
        Assert.Equal(1, run.GetNodeSnapshot("carros").WaitingRequests); // part 4 did not fit
        run.RunUntil(100);
        Assert.Equal(5, run.CompletedCount);
        Assert.Equal((13 + 14 + 15 + 38 + 39) / 5d, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        var fleet = run.GetNodeSnapshot("carros");
        Assert.Equal(2, fleet.Trips);
        Assert.Equal(5, fleet.CarriedCount);
        Assert.Equal(30, fleet.Distance, 12);
    }

    [Fact]
    public void Parts_for_the_same_destination_are_unloaded_at_one_stop()
    {
        // Round robin sends parts 1 and 3 to «a» (10 m) and part 2 to «b» (20 m): stop at «a» for 1 and 3
        // (13–15), then at «b» for 2 (25).
        var run = new NetworkRun(new NetworkDefinition(
                [.. Waiting(3, Via(RoutingRule.RoundRobin, "a", "b")), Fleet(3, 1), new SinkNodeDefinition("a"), new SinkNodeDefinition("b")]),
            positions: At(("cola", 0, 0), ("carros", 0, 0), ("a", 10, 0), ("b", 20, 0)));
        run.RunUntil(20);
        Assert.Equal(2, run.GetNodeSnapshot("a").ReceivedCount);
        Assert.Equal(0, run.GetNodeSnapshot("b").ReceivedCount);
        Assert.Equal(1, run.GetMotion().Vehicles.Single().Load);
        run.RunUntil(100);
        Assert.Equal((13 + 14 + 25) / 3d, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        Assert.Equal(1, run.GetNodeSnapshot("carros").Trips);
    }

    [Fact]
    public void A_part_that_cannot_leave_when_loading_ends_waits_for_another_trip()
    {
        // The machine splits its part in two at 1. Part A loads 1–5 and part B joins, but the machine fails at
        // 4 (repair until 14), so at 5 the vehicle leaves with A (delivered at 15) and B asks again. The vehicle
        // is back at 25 while the machine is in its second repair (18–28): B loads 28–32 and arrives at 42.
        var run = new NetworkRun(new NetworkDefinition(
                new SourceNodeDefinition("fuente", new SourceDefinition(0, 1000, 1), RoutingDefinition.To("m")),
                new ProcessorNodeDefinition("m", new ProcessorDefinition(1)
                {
                    Split = new SplitDefinition(2), Breakdowns = new BreakdownDefinition(4, 10)
                }, new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("salida")) { TransporterId = "carros" }),
                Fleet(2, 4, unload: 0), new SinkNodeDefinition("salida")),
            positions: At(("m", 0, 0), ("carros", 0, 0), ("salida", 10, 0)));
        run.RunUntil(10);
        Assert.Equal(1, run.GetMotion().Vehicles.Single().Load);
        Assert.True(run.GetNodeSnapshot("m").IsWaitingTransport);
        run.RunUntil(100);
        Assert.Equal(2, run.CompletedCount);
        Assert.Equal((15 + 42) / 2d, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        Assert.Equal(2, run.GetNodeSnapshot("carros").Trips);
    }
}
