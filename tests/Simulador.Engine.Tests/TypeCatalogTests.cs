using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class TypeCatalogTests
{
    private static SourceDefinition Of(int type, double first, long count = 1, int priority = 9) =>
        new(first, 1, count, priority) { Types = [new TypeShare(type, 1)] };

    private static NetworkDefinition Catalogued(NetworkDefinition network, params EntityTypeDefinition[] types) =>
        new(network.Nodes.ToArray()) { Types = types };

    [Fact]
    public void The_catalog_is_validated()
    {
        var line = new NetworkDefinition(new SourceNodeDefinition("s", Of(1, 0), RoutingDefinition.To("out")), new SinkNodeDefinition("out"));
        foreach (var invalid in new[]
                 {
                     new[] { new EntityTypeDefinition(0, "Cero") },
                     [new EntityTypeDefinition(1, "A"), new EntityTypeDefinition(1, "B")],
                     [new EntityTypeDefinition(1, " ")],
                     [new EntityTypeDefinition(1, new string('x', EntityTypeDefinition.MaxName + 1))],
                     [new EntityTypeDefinition(1, "Tornillo"), new EntityTypeDefinition(2, "tornillo")],
                     [new EntityTypeDefinition(1, "A") { Color = "#12345" }],
                     [new EntityTypeDefinition(1, "A") { Color = "rojo" }],
                     [null!]
                 })
            Assert.ThrowsAny<ArgumentException>(() => Catalogued(line, invalid).Validate());
        Catalogued(line, new EntityTypeDefinition(1, "Tornillo") { Color = "#b03a2E", Priority = -3 }, new EntityTypeDefinition(7, "Tuerca")).Validate();
        Assert.Empty(line.Types);
    }

    [Fact]
    public void The_priority_of_a_type_replaces_the_one_of_its_source()
    {
        // «a» brings type 1 parts at 0, 1 and 2; «b» a type 2 part at 1.5; all with priority 9, into a
        // priority queue before a machine of 10 s. Type 2 has priority 0 in the catalog: it goes second,
        // at 10–20, instead of third.
        var network = new NetworkDefinition(
            new SourceNodeDefinition("a", Of(1, 0, count: 3), RoutingDefinition.To("cola")),
            new SourceNodeDefinition("b", Of(2, 1.5), RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(Discipline: QueueDiscipline.Priority), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(10), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida"));
        var run = new NetworkRun(Catalogued(network, new EntityTypeDefinition(2, "Urgente") { Priority = 0 }));
        run.RunUntil(100);
        Assert.Equal(20 - 1.5, run.GetTypeStatistics().Single(type => type.Type == 2).MeanTimeInSystem, 12);

        run = new NetworkRun(network);
        run.RunUntil(100);
        Assert.Equal(30 - 1.5, run.GetTypeStatistics().Single(type => type.Type == 2).MeanTimeInSystem, 12);
    }

    [Fact]
    public void Parts_made_by_a_split_take_the_priority_of_their_type()
    {
        // «c» keeps the slow machine busy 0–10. «b» (priority 0) waits from 0.5; «a» is split at 0–1 into
        // two type 3 parts, whose type has priority −1: they go first, at 10–20 and 20–30, before «b».
        var network = new NetworkDefinition(
            new SourceNodeDefinition("c", Of(1, 0), RoutingDefinition.To("cola")),
            new SourceNodeDefinition("b", Of(1, 0.5, priority: 0), RoutingDefinition.To("cola")),
            new SourceNodeDefinition("a", Of(1, 0), RoutingDefinition.To("partir")),
            new ProcessorNodeDefinition("partir", new ProcessorDefinition(1) { Split = new SplitDefinition(2, 3) }, RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(Discipline: QueueDiscipline.Priority), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(10), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida"));
        var run = new NetworkRun(Catalogued(network, new EntityTypeDefinition(3, "Mitad") { Priority = -1 }));
        run.RunUntil(100);
        Assert.Equal((20 + 30) / 2d, run.GetTypeStatistics().Single(type => type.Type == 3).MeanTimeInSystem, 12);
    }

    [Fact]
    public void The_motion_tells_the_types_of_the_parts_it_shows()
    {
        // Two type 2 parts and a type 5 part at 0: one goes into the machine, the others wait in order.
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("fuente", new SourceDefinition(0, 1, 10)
            {
                Table = new ArrivalTable([new ArrivalRow(0, 2, 2), new ArrivalRow(0, 1, 5)])
            }, RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(10), RoutingDefinition.To("cinta")),
            new ConveyorNodeDefinition("cinta", new ConveyorDefinition(10, 1, 1), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.RunUntil(1);
        Assert.Equal([2, 5], run.GetMotion().Waiting.Single(waiting => waiting.NodeId == "cola").Types);
        run.RunUntil(12);
        var belt = run.GetMotion().Belts.Single();
        Assert.Equal(belt.Positions.Count, belt.Types.Count);
        Assert.Equal([2], belt.Types);
    }

    [Fact]
    public void A_vehicle_tells_the_types_it_carries()
    {
        var run = new NetworkRun(new NetworkDefinition(
                new SourceNodeDefinition("fuente", new SourceDefinition(0, 1, 10) { Table = new ArrivalTable([new ArrivalRow(0, 1, 7), new ArrivalRow(0, 1, 8)]) },
                    new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("salida")) { TransporterId = "carros" }),
                new TransporterPoolNodeDefinition("carros", new TransporterPoolDefinition(1, 1, 1, 1) { Capacity = 2 }),
                new SinkNodeDefinition("salida")),
            positions: new Dictionary<string, PlantPoint> { ["fuente"] = new(0, 0), ["carros"] = new(0, 0), ["salida"] = new(10, 0) });
        while (run.Step() && run.GetMotion().Vehicles.Single().Load < 2) { }
        Assert.Equal([7, 8], run.GetMotion().Cargo.Single().Types);
    }
}
