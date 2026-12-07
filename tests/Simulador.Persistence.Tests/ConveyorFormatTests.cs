using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class ConveyorFormatTests
{
    [Fact]
    public async Task Conveyors_round_trip()
    {
        var project = new SimulationProject("Cintas", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 1, 10), RoutingDefinition.To("cinta")),
            new ConveyorNodeDefinition("cinta", new ConveyorDefinition(12.5, 0.5, 1.25), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")), new RunSettings(100),
            new ProjectLayout([new("s", new(0, 0)), new("cinta", new(200, 0)), new("out", new(400, 0))]));
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        var node = JsonNode.Parse(stream.ToArray())!["nodes"]![1]!;
        Assert.Equal("conveyor", node["kind"]!.GetValue<string>());
        Assert.Equal("""{"length":12.5,"speed":0.5,"spacing":1.25}""", node["conveyor"]!.ToJsonString());
        Assert.NotNull(node["routing"]);
        stream.Position = 0;
        var loaded = await codec.ReadAsync(stream);
        Assert.Equal(project.Network.Nodes[1] with { Routing = RoutingDefinition.None }, loaded.Network.Nodes[1] with { Routing = RoutingDefinition.None });
        Assert.Equal("out", Assert.Single(loaded.Network.Nodes[1].Routing.Routes).TargetId);
    }

    [Fact]
    public async Task Only_advanced_conveyors_require_version_18()
    {
        var project = new SimulationProject("Cintas", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 1, 10), RoutingDefinition.To("cinta")),
            new ConveyorNodeDefinition("cinta", new ConveyorDefinition(10, 1, 1) { Checkpoints = [new("Control", 2, 3)] },
                RoutingDefinition.To("out")) { Pull = new(PullRule.HighestPriority) },
            new SinkNodeDefinition("out")), new RunSettings(100));
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        stream.Position = 0;
        var loaded = await codec.ReadAsync(stream);
        var belt = Assert.IsType<ConveyorNodeDefinition>(loaded.Network.Nodes[1]);
        Assert.Equal(((ConveyorNodeDefinition)project.Network.Nodes[1]).Conveyor, belt.Conveyor);
        Assert.Equal(new ConveyorCheckpoint("Control", 2, 3), Assert.Single(belt.Conveyor.Checkpoints));
        Assert.Equal(PullRule.HighestPriority, belt.Pull?.Rule);
        var json = JsonNode.Parse(stream.ToArray())!;
        Assert.Equal(18, (int)json["version"]!);
        json["version"] = 17;
        using var previous = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        Assert.Equal("$.nodes[1].conveyor", (await Assert.ThrowsAsync<ProjectFormatException>(() => codec.ReadAsync(previous))).JsonPath);
    }

    private const string Routing = """ "routing": { "rule": "fixed", "routes": [ { "targetId": "out", "weight": 1 } ] } """;

    [Theory]
    [InlineData(3, $$"""{ "id": "c", "kind": "conveyor", "conveyor": {"length":10,"speed":1,"spacing":1}, {{Routing}} }""", ProjectFormatError.InvalidProject)]
    [InlineData(4, $$"""{ "id": "c", "kind": "conveyor", {{Routing}} }""", ProjectFormatError.InvalidProject)]
    [InlineData(4, """{ "id": "c", "kind": "conveyor", "conveyor": {"length":10,"speed":1,"spacing":1} }""", ProjectFormatError.InvalidProject)]
    [InlineData(4, $$"""{ "id": "c", "kind": "conveyor", "conveyor": {"length":10,"speed":1,"spacing":11}, {{Routing}} }""", ProjectFormatError.InvalidProject)]
    [InlineData(4, $$"""{ "id": "c", "kind": "conveyor", "conveyor": {"length":10,"speed":0,"spacing":1}, {{Routing}} }""", ProjectFormatError.InvalidProject)]
    [InlineData(4, $$"""{ "id": "c", "kind": "conveyor", "conveyor": {"length":10,"speed":1}, {{Routing}} }""", ProjectFormatError.InvalidJson)]
    [InlineData(4, $$"""{ "id": "c", "kind": "queue", "queue": {"capacity":null,"discipline":"fifo"}, "conveyor": {"length":10,"speed":1,"spacing":1}, {{Routing}} }""", ProjectFormatError.InvalidProject)]
    [InlineData(4, $$"""{ "id": "c", "kind": "conveyor", "conveyor": {"length":10,"speed":1,"spacing":1}, "queue": {"capacity":null,"discipline":"fifo"}, {{Routing}} }""", ProjectFormatError.InvalidProject)]
    public async Task Invalid_conveyors_are_rejected(int version, string conveyor, ProjectFormatError expected)
    {
        var root = JsonNode.Parse("""
            {
              "format": "simulador-project", "version": 4, "name": "Prueba",
              "run": { "horizon": 40, "seed": 42, "maxEventsAtSameTime": 1000000, "maxTransfersAtSameTime": 1000000 },
              "nodes": [
                { "id": "s", "kind": "source",
                  "source": { "firstArrivalTime": 0, "arrivalInterval": {"type":"constant","value":10}, "count": 4, "priority": 0 },
                  "routing": { "rule": "fixed", "routes": [ { "targetId": "c", "weight": 1 } ] } },
                { "id": "out", "kind": "sink" }
              ],
              "layout": []
            }
            """)!;
        root["version"] = version;
        root["nodes"]!.AsArray().Insert(1, JsonNode.Parse(conveyor));
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(root.ToJsonString()));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream));
        Assert.Equal(expected, error.Error);
    }
}
