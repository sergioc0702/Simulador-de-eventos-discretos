using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class TransporterTests
{
    private static RoutingDefinition Via(string target, string fleet = "carros") => new(RoutingRule.Fixed, new RouteDefinition(target)) { TransporterId = fleet };

    private static TransporterPoolNodeDefinition Fleet(int count, double speed, double load = 0, double unload = 0) =>
        new("carros", new TransporterPoolDefinition(count, speed, load, unload));

    private static Dictionary<string, PlantPoint> At(params (string Id, double X, double Y)[] points) =>
        points.ToDictionary(point => point.Id, point => new PlantPoint(point.X, point.Y), StringComparer.Ordinal);

    [Fact]
    public void Transporter_definitions_are_validated()
    {
        foreach (var invalid in new[]
        {
            new TransporterPoolDefinition(0, 1), new TransporterPoolDefinition(1001, 1), new TransporterPoolDefinition(1, 0),
            new TransporterPoolDefinition(1, double.NaN), new TransporterPoolDefinition(1, double.PositiveInfinity),
            new TransporterPoolDefinition(1, 1, -1), new TransporterPoolDefinition(1, 1, 0, double.NaN)
        })
            Assert.ThrowsAny<ArgumentException>(() => new NetworkDefinition(
                new SourceNodeDefinition("entrada", new SourceDefinition(0, 1, 1), Via("salida")),
                new TransporterPoolNodeDefinition("carros", invalid), new SinkNodeDefinition("salida")).Validate());
        // The group must exist, be a transporter group and never be a destination.
        Assert.ThrowsAny<ArgumentException>(() => new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 1, 1), Via("salida", "nadie")), new SinkNodeDefinition("salida")).Validate());
        Assert.ThrowsAny<ArgumentException>(() => new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 1, 1), Via("salida", "equipo")),
            new OperatorPoolNodeDefinition("equipo", new OperatorPoolDefinition(1)), new SinkNodeDefinition("salida")).Validate());
        Assert.ThrowsAny<ArgumentException>(() => new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 1, 1), RoutingDefinition.To("carros")), Fleet(1, 1)).Validate());
        // Positions are needed for the group and for every element it serves.
        var network = new NetworkDefinition(new SourceNodeDefinition("entrada", new SourceDefinition(0, 1, 1), Via("salida")), Fleet(1, 1), new SinkNodeDefinition("salida"));
        Assert.Throws<ArgumentException>(() => new NetworkRun(network));
        Assert.Throws<ArgumentException>(() => new NetworkRun(network, positions: At(("entrada", 0, 0), ("carros", 0, 0))));
        _ = new NetworkRun(network, positions: At(("entrada", 0, 0), ("carros", 0, 0), ("salida", 1, 1)));
    }

    [Fact]
    public void A_trip_takes_the_distances_of_the_plant()
    {
        // Empty 10 m at 2 m/s (0–5), load 3 s (5–8), loaded 30 m (8–23), unload 4 s (23–27).
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 1, 1), Via("salida")),
            Fleet(1, 2, 3, 4), new SinkNodeDefinition("salida")),
            positions: At(("entrada", 0, 0), ("carros", 10, 0), ("salida", 30, 0)));
        run.RunUntil(4);
        var origin = run.GetNodeSnapshot("entrada");
        Assert.True(origin.IsWaitingTransport);
        Assert.Equal(1, origin.Content);
        Assert.Equal(1, run.GetNodeSnapshot("carros").Content);
        run.RunUntil(30);
        Assert.Equal(1, run.CompletedCount);
        Assert.Equal(23, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        origin = run.GetNodeSnapshot("entrada");
        Assert.False(origin.IsWaitingTransport);
        Assert.Equal(5, origin.TransportWaitTime, 12);
        var fleet = run.GetNodeSnapshot("carros");
        Assert.Equal(FlowNodeKind.Transporters, fleet.Kind);
        Assert.Equal((1L, 40d), (fleet.Trips, fleet.Distance));
        Assert.Equal(5, fleet.EmptyTravelTime, 12);
        Assert.Equal(15, fleet.LoadedTravelTime, 12);
        Assert.Equal(7, fleet.HandlingTime, 12);
        Assert.Equal(0, fleet.VehicleWaitTime, 12);
        Assert.Equal(3, fleet.IdleTime, 12);
        Assert.Equal(27 / 30d, fleet.Utilization, 12);
        Assert.Equal(0, fleet.Content);
    }

    [Fact]
    public void The_nearest_free_vehicle_goes_and_vehicles_stay_where_they_unload()
    {
        // Vehicle 0 ends at the sink (30, 0); at 100 vehicle 1, still at home (10, 0), is nearer.
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 100, 2), Via("salida")),
            Fleet(2, 2, 3, 4), new SinkNodeDefinition("salida")),
            positions: At(("entrada", 0, 0), ("carros", 10, 0), ("salida", 30, 0)));
        run.RunUntil(200);
        Assert.Equal(2, run.CompletedCount);
        Assert.Equal(23, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        // With a single vehicle the second trip starts 30 m away: 15 + 3 + 15 = 33.
        var single = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 100, 2), Via("salida")),
            Fleet(1, 2, 3, 4), new SinkNodeDefinition("salida")),
            positions: At(("entrada", 0, 0), ("carros", 10, 0), ("salida", 30, 0)));
        single.RunUntil(200);
        Assert.Equal(28, single.GetStatistics().MeanCompletedTimeInSystem, 12);
    }

    [Fact]
    public void The_place_at_the_destination_is_kept_for_the_entity_on_its_way()
    {
        // Machine of capacity 1: the second part cannot be sent while the first is travelling or processed.
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 1, 2), Via("maquina")),
            Fleet(1, 1), new ProcessorNodeDefinition("maquina", new ProcessorDefinition(50), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")),
            positions: At(("entrada", 0, 0), ("carros", 0, 0), ("maquina", 20, 0), ("salida", 30, 0)));
        run.RunUntil(10);
        var source = run.GetNodeSnapshot("entrada");
        Assert.True(source.IsBlocked);
        Assert.False(source.IsWaitingTransport);
        // First: 0–20 travel, 20–70 process. Second: requested at 70, vehicle 20 m away → 90, delivered 110, done 160.
        run.RunUntil(200);
        Assert.Equal(2, run.CompletedCount);
        Assert.Equal((70 + 159) / 2d, run.GetStatistics().MeanCompletedTimeInSystem, 9);
    }

    [Fact]
    public void A_vehicle_waits_with_its_load_while_the_destination_is_in_repair()
    {
        // The machine fails at 10 and is repaired at 40; the part arrives at 20 and enters at 40.
        var machine = new ProcessorNodeDefinition("maquina", new ProcessorDefinition(5)
        { Breakdowns = new BreakdownDefinition(10, 30) }, RoutingDefinition.To("salida"));
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 1, 1), Via("maquina")),
            Fleet(1, 1), machine, new SinkNodeDefinition("salida")),
            positions: At(("entrada", 0, 0), ("carros", 0, 0), ("maquina", 20, 0), ("salida", 30, 0)));
        run.RunUntil(30);
        Assert.Equal(0, run.GetNodeSnapshot("maquina").Content);
        Assert.Equal(1, run.GetNodeSnapshot("carros").Content);
        run.RunUntil(46);
        Assert.Equal(1, run.CompletedCount);
        Assert.Equal(45, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        Assert.Equal(20, run.GetNodeSnapshot("carros").VehicleWaitTime, 12);
    }

    [Fact]
    public void A_vehicle_waits_at_a_machine_in_repair_before_loading()
    {
        // Processed 0–5, vehicle arrives at 20 (30 m at 2 m/s), machine down 10–40, load at 40, delivered at 45.
        var machine = new ProcessorNodeDefinition("maquina", new ProcessorDefinition(5)
        { Breakdowns = new BreakdownDefinition(10, 30) }, Via("salida"));
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 1, 1), RoutingDefinition.To("maquina")),
            machine, Fleet(1, 2), new SinkNodeDefinition("salida")),
            positions: At(("maquina", 0, 0), ("carros", 30, 0), ("salida", 10, 0)));
        run.RunUntil(46);
        Assert.Equal(1, run.CompletedCount);
        Assert.Equal(45, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        Assert.Equal(20, run.GetNodeSnapshot("carros").VehicleWaitTime, 12);
        Assert.Equal(35, run.GetNodeSnapshot("maquina").TransportWaitTime, 12);
    }

    [Fact]
    public void A_priority_queue_hands_over_the_entity_the_vehicle_came_for()
    {
        // A (priority 5) calls the vehicle at 0; B (priority 0) jumps ahead at 1; the vehicle still takes A.
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("a", new SourceDefinition(0, 1, 1, Priority: 5), RoutingDefinition.To("cola")),
            new SourceNodeDefinition("b", new SourceDefinition(1, 1, 1, Priority: 0), RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(Discipline: QueueDiscipline.Priority), Via("salida")),
            Fleet(1, 1), new SinkNodeDefinition("salida")),
            positions: At(("cola", 0, 0), ("carros", 100, 0), ("salida", 10, 0)));
        run.RunUntil(115);
        var sink = run.GetNodeSnapshot("salida");
        Assert.Equal(1, sink.ReceivedCount);
        Assert.Equal(1, sink.LastReceivedEntityId);
        run.RunUntil(131);
        Assert.Equal(2, run.CompletedCount);
        Assert.Equal(2, run.GetNodeSnapshot("salida").LastReceivedEntityId);
    }

    [Fact]
    public void An_assembly_reserves_by_part_type()
    {
        // One part of each type: the second type 1 part waits upstream while the first travels.
        var assembler = new ProcessorNodeDefinition("ensamble", new ProcessorDefinition(1)
        { Assembly = new AssemblyDefinition(3, new PartCount(1, 1), new PartCount(2, 1)) }, RoutingDefinition.To("salida"));
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("uno", new SourceDefinition(0, 1, 2), Via("ensamble")),
            new SourceNodeDefinition("dos", new SourceDefinition(2, 1, 1) { Types = [new TypeShare(2, 1)] }, Via("ensamble")),
            Fleet(1, 1), assembler, new SinkNodeDefinition("salida")),
            positions: At(("uno", 0, 0), ("dos", 0, 10), ("carros", 0, 0), ("ensamble", 20, 0), ("salida", 30, 0)));
        run.RunUntil(10);
        Assert.True(run.GetNodeSnapshot("uno").IsBlocked);
        Assert.True(run.GetNodeSnapshot("dos").IsWaitingTransport);
        // Product made at 65.7; then the second type 1 part may call the vehicle.
        run.RunUntil(70);
        Assert.Equal(1, run.CompletedCount);
        Assert.True(run.GetNodeSnapshot("uno").IsWaitingTransport);
    }

    [Fact]
    public void A_long_random_run_keeps_every_place_and_vehicle_accounted_for()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, new ExponentialDistribution(3), long.MaxValue), Via("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(4), new RoutingDefinition(RoutingRule.RoundRobin,
                new RouteDefinition("m1"), new RouteDefinition("cinta")) { TransporterId = "carros" }),
            new ProcessorNodeDefinition("m1", new ProcessorDefinition(new ExponentialDistribution(5))
            { Breakdowns = new BreakdownDefinition(new ExponentialDistribution(100), new ExponentialDistribution(10)) }, Via("salida")),
            new ConveyorNodeDefinition("cinta", new ConveyorDefinition(6, 1, 2), RoutingDefinition.To("m2")),
            new ProcessorNodeDefinition("m2", new ProcessorDefinition(new ExponentialDistribution(4)), Via("salida")),
            new TransporterPoolNodeDefinition("carros", new TransporterPoolDefinition(3, 1.5, 1, 1)),
            new SinkNodeDefinition("salida")), seed: 7,
            positions: At(("entrada", 0, 0), ("cola", 8, 0), ("m1", 16, -4), ("cinta", 16, 4), ("m2", 24, 4), ("carros", 12, 8), ("salida", 32, 0)));
        var previous = 0L;
        for (var t = 500; t <= 20_000; t += 500)
        {
            run.RunUntil(t);
            // Never stuck: the vehicles are the bottleneck, but parts keep leaving.
            Assert.True(run.CompletedCount > previous, $"No progress before {t} s.");
            previous = run.CompletedCount;
            var snapshot = run.GetSnapshot();
            Assert.False(snapshot.IsFaulted);
            var nodes = snapshot.Nodes.ToDictionary(node => node.Id);
            Assert.InRange(nodes["cola"].Content, 0, 4);
            Assert.InRange(nodes["m1"].Content, 0, 1);
            Assert.InRange(nodes["cinta"].Content, 0, 4);
            Assert.InRange(nodes["carros"].Content, 0, 3);
            var fleet = nodes["carros"];
            Assert.InRange(fleet.Utilization, 0, 1 + 1e-9);
            var accounted = fleet.EmptyTravelTime + fleet.LoadedTravelTime + fleet.HandlingTime + fleet.VehicleWaitTime + fleet.IdleTime;
            Assert.Equal(3 * snapshot.Time, accounted, 6);
            // Every entity is in an element or on a vehicle.
            var inElements = snapshot.Nodes.Where(node => node.Kind != FlowNodeKind.Transporters).Sum(node => (long)node.Content);
            Assert.InRange(run.WorkInProcess - inElements, 0, 3);
        }
        Assert.InRange(run.GetNodeSnapshot("carros").Utilization, 0.9, 1);
    }
}
