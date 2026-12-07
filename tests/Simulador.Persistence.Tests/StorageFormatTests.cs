using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class StorageFormatTests
{
    private static SimulationProject Project(Distribution? stay, int capacity) => new("Almacén", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 1, 10), new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("rack")) { TransporterId = "carros" }),
            new StorageNodeDefinition("rack", new StorageDefinition(6, 4, stay), RoutingDefinition.To("out")),
            new TransporterPoolNodeDefinition("carros", new TransporterPoolDefinition(1, 2) { Capacity = capacity }),
            new SinkNodeDefinition("out")), new RunSettings(100),
        new ProjectLayout([new("s", new(2, 2)), new("rack", new(12, 2)), new("carros", new(2, 10)), new("out", new(22, 2))]));

    private static async Task<(JsonNode Json, SimulationProject Loaded)> RoundTrip(SimulationProject project)
    {
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        var json = JsonNode.Parse(stream.ToArray())!;
        stream.Position = 0;
        return (json, await codec.ReadAsync(stream));
    }

    [Fact]
    public async Task A_storage_round_trips_with_and_without_minimum_stay()
    {
        var (json, loaded) = await RoundTrip(Project(new UniformDistribution(5, 10), 1));
        Assert.Equal("storage", json["nodes"]![1]!["kind"]!.GetValue<string>());
        Assert.Equal("""{"bays":6,"levels":4,"minimumStay":{"type":"uniform","min":5,"max":10}}""", json["nodes"]![1]!["storage"]!.ToJsonString());
        Assert.Equal(((StorageNodeDefinition)Project(new UniformDistribution(5, 10), 1).Network.Nodes[1]).Storage, ((StorageNodeDefinition)loaded.Network.Nodes[1]).Storage);
        (json, loaded) = await RoundTrip(Project(null, 1));
        Assert.Equal("""{"bays":6,"levels":4}""", json["nodes"]![1]!["storage"]!.ToJsonString());
        Assert.Null(((StorageNodeDefinition)loaded.Network.Nodes[1]).Storage.MinimumStay);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Picking_round_trips_including_an_empty_plan(bool withOrders)
    {
        var project = Project(null, 1);
        var rack = (StorageNodeDefinition)project.Network.Nodes[1];
        var plan = new StoragePickPlan(withOrders ? [new("Pedido", 12.5, 2, 3)] : []);
        var network = new NetworkDefinition([.. project.Network.Nodes.Select(node => node.Id == rack.Id
            ? rack with { Storage = rack.Storage with { Picking = plan } } : node)]);
        var (json, loaded) = await RoundTrip(project with { Network = network });
        Assert.Equal(19, (int)json["version"]!);
        Assert.Equal(plan, ((StorageNodeDefinition)loaded.Network.Nodes[1]).Storage.Picking);
        json["version"] = 18;
        using var previous = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        Assert.Equal("$.nodes[1].storage.orders", (await Assert.ThrowsAsync<ProjectFormatException>(
            () => new JsonProjectCodec().ReadAsync(previous))).JsonPath);
    }

    [Theory]
    [InlineData(3, """{"count":1,"speed":2,"loadTime":0,"unloadTime":0,"capacity":3}""")]
    [InlineData(1, """{"count":1,"speed":2,"loadTime":0,"unloadTime":0}""")]
    public async Task Vehicle_capacity_round_trips_and_is_omitted_when_one(int capacity, string json)
    {
        var project = Project(null, capacity);
        var (written, loaded) = await RoundTrip(project);
        Assert.Equal(json, written["nodes"]![2]!["transporters"]!.ToJsonString());
        Assert.Equal(project.Network.Nodes[2], loaded.Network.Nodes[2]);
    }

    [Theory]
    [InlineData("bays", "0")]
    [InlineData("levels", "101")]
    [InlineData("bays", "\"muchas\"")]
    public async Task Invalid_storages_are_rejected(string field, string value)
    {
        var (json, _) = await RoundTrip(Project(null, 1));
        json["nodes"]![1]!["storage"]![field] = JsonNode.Parse(value);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream));
        Assert.Contains(error.Error, new[] { ProjectFormatError.InvalidProject, ProjectFormatError.InvalidJson });
    }

    [Fact]
    public async Task Storage_fields_belong_to_storages_and_need_version_4()
    {
        var (json, _) = await RoundTrip(Project(null, 1));
        json["nodes"]![3]!["storage"] = JsonNode.Parse("""{"bays":1,"levels":1}""");
        using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString())))
            Assert.Equal(ProjectFormatError.InvalidProject, (await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream))).Error);

        var (old, _) = await RoundTrip(new SimulationProject("Viejo", new NetworkDefinition(new SinkNodeDefinition("out")), new RunSettings(10)));
        old["version"] = 3;
        old["layout"] = new JsonArray();
        old["nodes"]!.AsArray().Add(JsonNode.Parse("""{"id":"r","kind":"storage","storage":{"bays":1,"levels":1},"routing":{"rule":"fixed","routes":[{"targetId":"out","weight":1}]}}"""));
        using var oldStream = new MemoryStream(Encoding.UTF8.GetBytes(old.ToJsonString()));
        Assert.Equal("$.nodes[1].kind", (await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(oldStream))).JsonPath);
    }
}
