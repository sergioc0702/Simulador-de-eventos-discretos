using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class StorageTests
{
    private static SourceNodeDefinition Source(double interval, long count, string target = "almacen") =>
        new("fuente", new SourceDefinition(0, interval, count), RoutingDefinition.To(target));

    private static StorageNodeDefinition Storage(int bays, int levels, Distribution? stay = null, string target = "salida") =>
        new("almacen", new StorageDefinition(bays, levels, stay), RoutingDefinition.To(target));

    [Fact]
    public void Storage_definitions_are_validated()
    {
        foreach (var invalid in new[]
        {
            new StorageDefinition(0, 1), new StorageDefinition(1001, 1), new StorageDefinition(1, 0), new StorageDefinition(1, 101),
            new StorageDefinition(1, 1, new UniformDistribution(5, 1))
        })
            Assert.ThrowsAny<ArgumentException>(() => new NetworkDefinition(
                new StorageNodeDefinition("almacen", invalid, RoutingDefinition.To("salida")), new SinkNodeDefinition("salida")).Validate());
        Assert.Equal(100_000, new StorageDefinition(1000, 100).Capacity);
    }

    [Fact]
    public void A_full_storage_holds_back_what_feeds_it()
    {
        // Two slots in front of a 10 s machine: at 1 the machine has one part, the storage two and the
        // source waits with the fourth.
        var run = new NetworkRun(new NetworkDefinition(
            Source(0, 5), Storage(2, 1, target: "m"),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(10), RoutingDefinition.To("salida")), new SinkNodeDefinition("salida")));
        run.RunUntil(1);
        var storage = run.GetNodeSnapshot("almacen");
        Assert.Equal(2, storage.Content);
        Assert.True(storage.IsFull);
        Assert.Equal(2, storage.ReadyCount);
        Assert.True(run.GetNodeSnapshot("fuente").IsBlocked);
        run.RunUntil(100);
        Assert.Equal(5, run.CompletedCount);
        Assert.Equal(2, run.GetNodeSnapshot("almacen").MaxContent);
    }

    [Fact]
    public void Each_part_stays_at_least_the_minimum()
    {
        // 5 s minimum: parts that arrive at 0 and 1 leave at 5 and 6.
        var run = new NetworkRun(new NetworkDefinition(Source(1, 2), Storage(4, 3, 5), new SinkNodeDefinition("salida")));
        run.RunUntil(5.5);
        var storage = run.GetNodeSnapshot("almacen");
        Assert.Equal(1, storage.Content);
        Assert.Equal(0, storage.ReadyCount);
        run.RunUntil(50);
        Assert.Equal(5, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        storage = run.GetNodeSnapshot("almacen");
        Assert.Equal(5, storage.MeanStayTime, 12);
        Assert.Equal(0, storage.MeanWaitingTime, 12);
    }

    [Fact]
    public void Ready_parts_never_wait_for_one_still_staying()
    {
        // 30 parts arrive together with stays between 0 and 20 s: each leaves as soon as its own stay ends,
        // whatever the order they came in.
        var run = new NetworkRun(new NetworkDefinition(Source(0, 30), Storage(10, 3, new UniformDistribution(0, 20)), new SinkNodeDefinition("salida")));
        run.RunUntil(100);
        Assert.Equal(30, run.CompletedCount);
        var storage = run.GetNodeSnapshot("almacen");
        Assert.Equal(0, storage.MeanWaitingTime, 12);
        Assert.Equal(storage.MeanStayTime, run.GetStatistics().MeanCompletedTimeInSystem, 9);
        Assert.InRange(storage.MeanStayTime, 5, 15);
    }

    [Fact]
    public void Places_promised_to_a_vehicle_count_as_taken()
    {
        // A vehicle for three parts, but the storage has two slots: the third part stays in the queue.
        var run = new NetworkRun(new NetworkDefinition(
                Source(0, 3, "cola"),
                new QueueNodeDefinition("cola", new QueueDefinition(), new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("almacen")) { TransporterId = "carros" }),
                new TransporterPoolNodeDefinition("carros", new TransporterPoolDefinition(1, 1) { Capacity = 3 }),
                Storage(2, 1, 1000), new SinkNodeDefinition("salida")),
            positions: new Dictionary<string, PlantPoint> { ["cola"] = new(0, 0), ["carros"] = new(0, 0), ["almacen"] = new(10, 0) });
        run.RunUntil(100);
        Assert.Equal(2, run.GetNodeSnapshot("almacen").Content);
        Assert.Equal(1, run.GetNodeSnapshot("cola").Content);
        var fleet = run.GetNodeSnapshot("carros");
        Assert.Equal((1, 2), (fleet.Trips, fleet.CarriedCount));
    }
}
