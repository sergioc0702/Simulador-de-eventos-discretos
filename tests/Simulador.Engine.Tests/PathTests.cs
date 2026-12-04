using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class PathTests
{
    private static RoutingDefinition Via(string target) => new(RoutingRule.Fixed, new RouteDefinition(target)) { TransporterId = "carros" };

    private static WaypointNodeDefinition Waypoint(string id, params string[] aisles) =>
        new(id, new RoutingDefinition(RoutingRule.RoundRobin, aisles.Select(target => new RouteDefinition(target)).ToArray()));

    private static TransporterPoolNodeDefinition Fleet(int count, double speed, bool home = false) =>
        new("carros", new TransporterPoolDefinition(count, speed) { ReturnHome = home });

    private static SourceNodeDefinition Source(string id, double first, double interval, long count, RoutingDefinition routing) =>
        new(id, new SourceDefinition(first, interval, count), routing);

    /// <summary>Parts reach the queue «entrada» at <paramref name="first"/> and every <paramref name="interval"/> s, then go by vehicle.</summary>
    private static FlowNodeDefinition[] Arrivals(double first, double interval, long count) =>
    [
        Source("fuente", first, interval, count, RoutingDefinition.To("entrada")),
        new QueueNodeDefinition("entrada", new QueueDefinition(), Via("salida"))
    ];

    private static Dictionary<string, PlantPoint> At(params (string Id, double X, double Y)[] points) =>
        points.ToDictionary(point => point.Id, point => new PlantPoint(point.X, point.Y), StringComparer.Ordinal);

    private static VehicleMotion Vehicle(NetworkRun run) => run.GetMotion().Vehicles.Single();

    [Fact]
    public void Waypoints_and_return_home_are_validated()
    {
        // Aisles join waypoints only, nothing sends entities to a waypoint and only walking operators go home.
        Assert.ThrowsAny<ArgumentException>(() => new NetworkDefinition(Waypoint("p1", "salida"), new SinkNodeDefinition("salida")).Validate());
        Assert.ThrowsAny<ArgumentException>(() => new NetworkDefinition(Waypoint("p1", "p1")).Validate());
        Assert.ThrowsAny<ArgumentException>(() => new NetworkDefinition(Waypoint("p1", "p2", "p2"), Waypoint("p2")).Validate());
        Assert.ThrowsAny<ArgumentException>(() => new NetworkDefinition(Waypoint("p1", "nadie")).Validate());
        Assert.ThrowsAny<ArgumentException>(() => new NetworkDefinition(
            Source("entrada", 0, 1, 1, RoutingDefinition.To("p1")), Waypoint("p1")).Validate());
        Assert.ThrowsAny<ArgumentException>(() => new NetworkDefinition(
            new WaypointNodeDefinition("p1", new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("p2")) { TransporterId = "carros" }),
            Waypoint("p2"), Fleet(1, 1)).Validate());
        Assert.ThrowsAny<ArgumentException>(() => new NetworkDefinition(
            new OperatorPoolNodeDefinition("operarios", new OperatorPoolDefinition(1) { ReturnHome = true })).Validate());
        new NetworkDefinition(Waypoint("p1", "p2"), Waypoint("p2", "p1"), Waypoint("p3"),
            new OperatorPoolNodeDefinition("operarios", new OperatorPoolDefinition(1, 1) { ReturnHome = true }), Fleet(1, 1, home: true)).Validate();
    }

    [Fact]
    public void A_trip_goes_through_the_nearest_waypoints_by_the_shortest_aisles()
    {
        // entrada (0,0) → p1 (0,5) → p2 (10,5) → p3 (20,5) → salida (20,0): 30 m at 2 m/s. The way
        // round by p4 (10,15) would be 28,3 m between p1 and p3 instead of 20.
        var run = new NetworkRun(new NetworkDefinition(
                Source("entrada", 0, 1, 1, Via("salida")), Fleet(1, 2), new SinkNodeDefinition("salida"),
                Waypoint("p1", "p2", "p4"), Waypoint("p2", "p3"), Waypoint("p3"), Waypoint("p4", "p3")),
            positions: At(("entrada", 0, 0), ("carros", 0, 0), ("salida", 20, 0),
                ("p1", 0, 5), ("p2", 10, 5), ("p3", 20, 5), ("p4", 10, 15)));
        run.RunUntil(1);
        Assert.Equal(new VehicleMotion("carros", 0, new PlantPoint(0, 2), Load: 1, Moving: true), Vehicle(run));
        run.RunUntil(5);
        Assert.Equal(new PlantPoint(5, 5), Vehicle(run).Position);
        run.RunUntil(14);
        Assert.Equal(new PlantPoint(20, 2), Vehicle(run).Position);
        run.RunUntil(50);
        Assert.Equal(1, run.CompletedCount);
        Assert.Equal(15, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        Assert.Equal(30, run.GetNodeSnapshot("carros").Distance, 12);
        Assert.Equal(new VehicleMotion("carros", 0, new PlantPoint(20, 0), Load: 0, Moving: false), Vehicle(run));
        Assert.Equal(FlowNodeKind.Waypoint, run.GetNodeSnapshot("p1").Kind);
    }

    [Fact]
    public void Origin_and_destination_with_the_same_waypoint_go_through_it()
    {
        // entrada (0,0) → p (3,4) → salida (6,0): 5 + 5 m instead of 6 in a straight line.
        var run = new NetworkRun(new NetworkDefinition(
                Source("entrada", 0, 1, 1, Via("salida")), Fleet(1, 1), new SinkNodeDefinition("salida"), Waypoint("p")),
            positions: At(("entrada", 0, 0), ("carros", 0, 0), ("salida", 6, 0), ("p", 3, 4)));
        run.RunUntil(50);
        Assert.Equal(10, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        Assert.Equal(10, run.GetNodeSnapshot("carros").Distance, 12);
    }

    [Fact]
    public void Waypoints_that_leave_a_group_cut_off_are_rejected()
    {
        // The source reaches p1 and the sink p2, but no aisle joins them.
        var network = new NetworkDefinition(
            Source("entrada", 0, 1, 1, Via("salida")), Fleet(1, 1), new SinkNodeDefinition("salida"), Waypoint("p1"), Waypoint("p2"));
        var error = Assert.Throws<ArgumentException>(() => new NetworkRun(network,
            positions: At(("entrada", 0, 0), ("carros", 0, 0), ("salida", 20, 0), ("p1", 0, 2), ("p2", 20, 2))));
        Assert.Contains("aisle", error.Message);
        // Waypoints need positions like everything else that uses distances.
        Assert.Throws<ArgumentException>(() => new NetworkRun(network, positions: At(("entrada", 0, 0), ("carros", 0, 0), ("salida", 20, 0))));
    }

    [Fact]
    public void A_vehicle_goes_home_and_a_request_on_the_way_leaves_from_where_it_is()
    {
        // In a straight line at 1 m/s: 0–10 to entrada, 10–20 to salida, then home (20 m) from 20. At 35
        // it is at x = 5 and goes back to entrada (5 m, 35–40), to salida (40–50) and home again (50–70).
        var run = new NetworkRun(new NetworkDefinition(
                [.. Arrivals(0, 35, 2), Fleet(1, 1, home: true), new SinkNodeDefinition("salida")]),
            positions: At(("carros", 0, 0), ("entrada", 10, 0), ("salida", 20, 0)));
        run.RunUntil(30);
        Assert.Equal(new VehicleMotion("carros", 0, new PlantPoint(10, 0), Load: 0, Moving: true), Vehicle(run));
        Assert.Equal(0, run.GetNodeSnapshot("carros").Content); // going home is not busy
        run.RunUntil(37);
        Assert.Equal(new PlantPoint(7, 0), Vehicle(run).Position);
        run.RunUntil(100);
        Assert.Equal(2, run.CompletedCount);
        Assert.Equal((20 + 15) / 2d, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        Assert.Equal(new VehicleMotion("carros", 0, new PlantPoint(0, 0), Load: 0, Moving: false), Vehicle(run));
        var fleet = run.GetNodeSnapshot("carros");
        Assert.Equal(10 + 10 + 15 + 5 + 10 + 20, fleet.Distance, 12);
        Assert.Equal(15 + 20, fleet.ReturnTime, 12);
        Assert.Equal(35 / 100d, fleet.Utilization, 12);
        Assert.Equal(30, fleet.IdleTime, 12);
    }

    [Fact]
    public void A_vehicle_stopped_on_an_aisle_takes_the_nearer_end_of_it()
    {
        // Home (0,0) reaches the aisle at a (0,2); entrada (20,0) and salida (20,4) reach it at b (20,2).
        // Going home it is at (15,2) at 35: back by b (5 + 2 m) rather than by the closer waypoint c.
        var run = new NetworkRun(new NetworkDefinition(
                [.. Arrivals(0, 35, 2), Fleet(1, 1, home: true), new SinkNodeDefinition("salida"),
                Waypoint("a", "b"), Waypoint("b", "c"), Waypoint("c")]),
            positions: At(("carros", 0, 0), ("entrada", 20, 0), ("salida", 20, 4), ("a", 0, 2), ("b", 20, 2), ("c", 15, 6)));
        run.RunUntil(10);
        Assert.Equal(new PlantPoint(8, 2), Vehicle(run).Position); // 2 m up to a, then 8 m along the aisle
        run.RunUntil(41);
        Assert.Equal(new PlantPoint(20, 1), Vehicle(run).Position);
        run.RunUntil(100);
        Assert.Equal((28 + 11) / 2d, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        Assert.Equal(24 + 4 + 7 + 7 + 4 + 24, run.GetNodeSnapshot("carros").Distance, 12);
        Assert.Equal(new PlantPoint(0, 0), Vehicle(run).Position);
    }

    [Fact]
    public void An_operator_walks_home_and_a_machine_on_the_way_calls_him_from_where_he_is()
    {
        // 1 m/s: walks 0–10, works 10–14 and heads home. At 20 he is at x = 4: back 6 m (20–26), works 26–30
        // and walks home again (30–40).
        var run = new NetworkRun(new NetworkDefinition(
                Source("a", 0, 20, 2, RoutingDefinition.To("m")),
                new ProcessorNodeDefinition("m", new ProcessorDefinition(4) { Operators = new OperatorUse("operarios") }, RoutingDefinition.To("salida")),
                new OperatorPoolNodeDefinition("operarios", new OperatorPoolDefinition(1, 1) { ReturnHome = true }),
                new SinkNodeDefinition("salida")),
            positions: At(("operarios", 0, 0), ("m", 10, 0)));
        run.RunUntil(17);
        Assert.Equal(new OperatorMotion("operarios", 0, new PlantPoint(7, 0), Walking: true), run.GetMotion().Operators.Single());
        Assert.Equal(0, run.GetNodeSnapshot("operarios").Content);
        run.RunUntil(100);
        Assert.Equal((14 + 10) / 2d, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        Assert.Equal(new OperatorMotion("operarios", 0, new PlantPoint(0, 0), Walking: false), run.GetMotion().Operators.Single());
        var pool = run.GetNodeSnapshot("operarios");
        Assert.Equal(10 + 6 + 6 + 10, pool.WalkTime, 12);
        Assert.Equal(32, pool.Distance, 12);
        Assert.Equal(24 / 100d, pool.Utilization, 12); // assigned 0–14 and 20–30; going home is not busy
    }

    [Fact]
    public void Walking_operators_follow_the_aisles_too()
    {
        // Home (0,0) → a (0,4) → b (10,4) → m (10,0): 18 m at 2 m/s, so the part waits 9 s.
        var run = new NetworkRun(new NetworkDefinition(
                Source("a1", 0, 1, 1, RoutingDefinition.To("m")),
                new ProcessorNodeDefinition("m", new ProcessorDefinition(1) { Operators = new OperatorUse("operarios") }, RoutingDefinition.To("salida")),
                new OperatorPoolNodeDefinition("operarios", new OperatorPoolDefinition(1, 2)),
                new SinkNodeDefinition("salida"), Waypoint("a", "b"), Waypoint("b")),
            positions: At(("operarios", 0, 0), ("m", 10, 0), ("a", 0, 4), ("b", 10, 4)));
        run.RunUntil(4);
        Assert.Equal(new PlantPoint(4, 4), run.GetMotion().Operators.Single().Position);
        run.RunUntil(50);
        Assert.Equal(10, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        Assert.Equal(18, run.GetNodeSnapshot("operarios").Distance, 12);
    }
}
