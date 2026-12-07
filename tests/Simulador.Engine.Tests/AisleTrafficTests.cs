using Simulador.Engine.Flow;
using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class AisleTrafficTests
{
    [Fact]
    public void Vehicles_in_opposite_directions_never_share_an_exclusive_aisle()
    {
        var run = new NetworkRun(new NetworkDefinition(
            Source("desdeA", "hastaB", "carroA"), Source("desdeB", "hastaA", "carroB"),
            new SinkNodeDefinition("hastaA"), new SinkNodeDefinition("hastaB"), Fleet("carroA"), Fleet("carroB"),
            Point("a", new RouteDefinition("b") { Exclusive = true }), Point("b")),
            positions: At(("desdeA", 0, 0), ("hastaA", 0, 0), ("carroA", 0, 0), ("a", 0, 0),
                ("desdeB", 10, 0), ("hastaB", 10, 0), ("carroB", 10, 0), ("b", 10, 0)));
        run.StartRecording();
        for (var time = .25; time < 20; time += .5)
        {
            run.RunUntil(time);
            Assert.Single(run.GetMotion().Vehicles, vehicle => vehicle.Position.X is > 0 and < 10);
        }
        run.RunUntil(21);
        Assert.Equal(new[] { 10d, 20d }, run.Recording!.Completions.Select(row => row.Completed));
        Assert.Equal(10, run.GetNodeSnapshot("carroA").Distance, 8);
        Assert.Equal(10, run.GetNodeSnapshot("carroB").Distance, 8);
    }

    [Fact]
    public void An_operator_and_a_vehicle_share_the_same_exclusion()
    {
        var run = new NetworkRun(new NetworkDefinition(
            Source("piezas", "salida", "carro"), new SinkNodeDefinition("salida"), Fleet("carro"),
            new SourceNodeDefinition("trabajo", new(0, 1, 1), RoutingDefinition.To("maquina")),
            new ProcessorNodeDefinition("maquina", new ProcessorDefinition(1) { Operators = new OperatorUse("operarios") },
                RoutingDefinition.To("salida")),
            new OperatorPoolNodeDefinition("operarios", new OperatorPoolDefinition(1, 1)),
            Point("a", new RouteDefinition("b") { Exclusive = true }), Point("b")),
            positions: At(("piezas", 0, 0), ("carro", 0, 0), ("a", 0, 0), ("operarios", 0, 0),
                ("maquina", 10, 0), ("salida", 10, 0), ("b", 10, 0)));
        for (var time = .25; time < 20; time += .5)
        {
            run.RunUntil(time);
            var motion = run.GetMotion();
            var inAisle = motion.Vehicles.Select(vehicle => vehicle.Position).Concat(motion.Operators.Select(person => person.Position))
                .Count(point => point.X is > 0 and < 10);
            Assert.Equal(1, inAisle);
        }
        run.RunUntil(22);
        Assert.Equal(2, run.CompletedCount);
        Assert.Equal(10, run.GetNodeSnapshot("operarios").Distance, 8);
    }

    [Fact]
    public void A_vehicle_uses_the_detour_when_returning_against_one_way()
    {
        var run = new NetworkRun(new NetworkDefinition(
            Source("desdeA", "hastaB", "carro"), new SinkNodeDefinition("hastaB"),
            Fleet("carro", home: true), Point("a", new RouteDefinition("b") { OneWay = true }),
            Point("b", new RouteDefinition("c")), Point("c", new RouteDefinition("a"))),
            positions: At(("desdeA", 0, 0), ("carro", 0, 0), ("a", 0, 0),
                ("hastaB", 10, 0), ("b", 10, 0), ("c", 5, 12)));
        run.RunUntil(23);
        Assert.Equal(new PlantPoint(5, 12), Assert.Single(run.GetMotion().Vehicles).Position);
        run.RunUntil(40);
        Assert.Equal(1, run.CompletedCount);
        Assert.Equal(10, run.GetStatistics().MeanCompletedTimeInSystem, 8);
        Assert.Equal(36, run.GetNodeSnapshot("carro").Distance, 8);
    }

    [Fact]
    public void A_new_request_does_not_turn_a_returning_vehicle_around_inside_an_exclusive_aisle()
    {
        var run = new NetworkRun(new NetworkDefinition(
            Source("desdeA", "hastaB", "carro"), Source("desdeB", "hastaA", "carro", 15),
            new SinkNodeDefinition("hastaA"), new SinkNodeDefinition("hastaB"), Fleet("carro", home: true),
            Point("a", new RouteDefinition("b") { Exclusive = true }), Point("b")),
            positions: At(("desdeA", 0, 0), ("hastaA", 0, 0), ("carro", 0, 0), ("a", 0, 0),
                ("desdeB", 10, 0), ("hastaB", 10, 0), ("b", 10, 0)));
        run.StartRecording();
        run.RunUntil(18);
        Assert.Equal(new PlantPoint(2, 0), Assert.Single(run.GetMotion().Vehicles).Position);
        run.RunUntil(41);
        Assert.Equal(new[] { 10d, 40d }, run.Recording!.Completions.Select(row => row.Completed));
        Assert.Equal(40, run.GetNodeSnapshot("carro").Distance, 8);
    }

    [Fact]
    public void A_trip_against_the_only_allowed_direction_fails_with_the_waypoints()
    {
        var run = new NetworkRun(new NetworkDefinition(
            Source("entrada", "salida", "carro"), new SinkNodeDefinition("salida"), Fleet("carro"),
            Point("a", new RouteDefinition("b") { OneWay = true }), Point("b")),
            positions: At(("entrada", 10, 0), ("carro", 10, 0), ("salida", 0, 0), ("a", 0, 0), ("b", 10, 0)));
        var error = Assert.Throws<InvalidOperationException>(() => run.RunUntil(25));
        Assert.Contains("«b» a «a»", error.Message);
    }

    [Fact]
    public void Road_flags_do_not_belong_to_material_routes_and_a_ruled_aisle_cannot_be_duplicated_in_reverse()
    {
        var source = new SourceNodeDefinition("origen", new SourceDefinition(0, 1, 1),
            new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("salida") { OneWay = true }));
        Assert.Throws<ArgumentException>(() => new NetworkDefinition(source, new SinkNodeDefinition("salida")).Validate());
        Assert.Throws<ArgumentException>(() => new NetworkDefinition(
            Point("a", new RouteDefinition("b") { Exclusive = true }), Point("b", new RouteDefinition("a"))).Validate());
    }

    [Fact]
    public void A_later_request_can_fit_before_a_future_reservation()
    {
        var a = new PlantPoint(0, 0);
        var b = new PlantPoint(10, 0);
        var paths = new PlantPaths([Point("a", new RouteDefinition("b") { Exclusive = true }), Point("b")],
            id => id == "a" ? a : b);
        var route = paths.Route(new PlantSpot(a), b);
        var traffic = new AisleTraffic(paths);
        var scheduled = new TimedTrip(a, 20);
        traffic.Plan(scheduled, route, 1, now: 0);
        var first = new TimedTrip(a, 0);
        traffic.Plan(first, route, 1, now: 0);
        var middle = new TimedTrip(a, 5);
        traffic.Plan(middle, route, 1, now: 0);
        var waiting = new TimedTrip(a, 5);
        traffic.Plan(waiting, route, 1, now: 0);

        Assert.Equal((10d, 20d, 30d, 40d), (first.ArrivesAt, middle.ArrivesAt, scheduled.ArrivesAt, waiting.ArrivesAt));
        Assert.True(waiting.IsWaiting(29.5));
    }

    [Fact]
    public void A_zero_length_connector_keeps_the_identity_of_the_next_exclusive_aisle()
    {
        var locations = At(("inicio", 0, 0), ("a", 2, 0), ("b", 2, 0), ("salida", 10, 0));
        var paths = new PlantPaths([Point("b", new RouteDefinition("salida") { Exclusive = true }),
            Point("a", new RouteDefinition("b")), Point("inicio", new RouteDefinition("a")), Point("salida")],
            id => locations[id]);
        var route = paths.Route(new PlantSpot(locations["inicio"]), locations["salida"]);
        var segment = route.SegmentAt(route.SegmentCount - 1);
        Assert.True(paths.IsExclusive(segment.FromWaypoint, segment.ToWaypoint));
    }

    private static SourceNodeDefinition Source(string id, string target, string fleet, double time = 0) =>
        new(id, new SourceDefinition(time, 1, 1), new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition(target)) { TransporterId = fleet });

    private static TransporterPoolNodeDefinition Fleet(string id, bool home = false) =>
        new(id, new TransporterPoolDefinition(1, 1) { ReturnHome = home });

    private static WaypointNodeDefinition Point(string id, params RouteDefinition[] routes) =>
        new(id, new RoutingDefinition(RoutingRule.RoundRobin, routes));

    private static Dictionary<string, PlantPoint> At(params (string Id, double X, double Y)[] positions) =>
        positions.ToDictionary(point => point.Id, point => new PlantPoint(point.X, point.Y), StringComparer.Ordinal);
}
