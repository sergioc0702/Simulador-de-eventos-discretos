using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class EntityTypeFormatTests
{
    private static SimulationProject Typed() => new("Tipos", new NetworkDefinition(
        new SourceNodeDefinition("s", new SourceDefinition(0, 1, 10) { Types = [new TypeShare(1, 3), new TypeShare(2, 1)] },
            RoutingDefinition.To("q")),
        new QueueNodeDefinition("q", new QueueDefinition(), new RoutingDefinition(RoutingRule.ByType,
            new RouteDefinition("m", Type: 2), new RouteDefinition("out"))),
        new ProcessorNodeDefinition("m", new ProcessorDefinition(4) { TimesByType = [new TypeTime(2, new ExponentialDistribution(1.5))] },
            RoutingDefinition.To("out")),
        new SinkNodeDefinition("out")), new RunSettings(100));

    private static async Task<(string Json, SimulationProject Loaded)> RoundTrip(SimulationProject project)
    {
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        var json = Encoding.UTF8.GetString(stream.ToArray());
        stream.Position = 0;
        return (json, await codec.ReadAsync(stream));
    }

    [Fact]
    public async Task Types_by_type_routes_and_times_round_trip()
    {
        var project = Typed();
        var (json, loaded) = await RoundTrip(project);
        Assert.Contains("\"version\": 5", json);
        Assert.Equal(((SourceNodeDefinition)project.Network.Nodes[0]).Source, ((SourceNodeDefinition)loaded.Network.Nodes[0]).Source);
        Assert.Equal(((ProcessorNodeDefinition)project.Network.Nodes[2]).Processor, ((ProcessorNodeDefinition)loaded.Network.Nodes[2]).Processor);
        Assert.Equal(RoutingRule.ByType, loaded.Network.Nodes[1].Routing.Rule);
        Assert.Equal(project.Network.Nodes[1].Routing.Routes, loaded.Network.Nodes[1].Routing.Routes);
    }

    [Fact]
    public async Task Writer_uses_readable_names_and_omits_unused_fields()
    {
        var (json, _) = await RoundTrip(Typed());
        var root = JsonNode.Parse(json)!;
        Assert.Equal("""[{"type":1,"weight":3},{"type":2,"weight":1}]""", root["nodes"]![0]!["source"]!["types"]!.ToJsonString());
        Assert.Equal("byType", root["nodes"]![1]!["routing"]!["rule"]!.GetValue<string>());
        Assert.Equal("""{"targetId":"m","weight":1,"type":2}""", root["nodes"]![1]!["routing"]!["routes"]![0]!.ToJsonString());
        Assert.Equal("""{"targetId":"out","weight":1}""", root["nodes"]![1]!["routing"]!["routes"]![1]!.ToJsonString());
        Assert.Equal("""[{"type":2,"time":{"type":"exponential","mean":1.5}}]""",
            root["nodes"]![2]!["processor"]!["timesByType"]!.ToJsonString());
        Assert.Null(root["nodes"]![2]!["routing"]!["routes"]![0]!["type"]);
        var (plain, _) = await RoundTrip(ProjectFixture.Create());
        Assert.DoesNotContain("\"types\"", plain);
        Assert.DoesNotContain("timesByType", plain);
    }

    [Theory]
    [InlineData("source", "types", """[{"type":2,"weight":1}]""")]
    [InlineData("processor", "timesByType", """[{"type":2,"time":{"type":"constant","value":1}}]""")]
    public async Task Version_three_files_cannot_carry_type_fields(string section, string property, string value)
    {
        var root = VersionThreeWithProcessor();
        root["nodes"]![section == "source" ? 0 : 1]![section]![property] = JsonNode.Parse(value);
        var error = await ReadFails(root);
        Assert.Equal(ProjectFormatError.InvalidProject, error.Error);
    }

    [Fact]
    public async Task Version_three_files_cannot_use_by_type_routing()
    {
        var root = VersionThreeWithProcessor();
        root["nodes"]![0]!["routing"] = JsonNode.Parse("""{"rule":"byType","routes":[{"targetId":"m","weight":1,"type":1}]}""");
        Assert.Equal(ProjectFormatError.InvalidProject, (await ReadFails(root)).Error);
    }

    [Theory]
    [InlineData("""[{"type":0,"weight":1}]""", ProjectFormatError.InvalidProject)]
    [InlineData("""[{"type":1,"weight":1},{"type":1,"weight":2}]""", ProjectFormatError.InvalidProject)]
    [InlineData("""[{"type":1}]""", ProjectFormatError.InvalidJson)]
    [InlineData("""[{"type":1,"weight":1,"extra":0}]""", ProjectFormatError.InvalidJson)]
    [InlineData("""[{"type":1.5,"weight":1}]""", ProjectFormatError.InvalidJson)]
    [InlineData("""[null]""", ProjectFormatError.InvalidProject)]
    public async Task Invalid_type_shares_are_rejected(string types, ProjectFormatError expected)
    {
        var root = VersionThreeWithProcessor();
        root["version"] = 4;
        root["nodes"]![0]!["source"]!["types"] = JsonNode.Parse(types);
        Assert.Equal(expected, (await ReadFails(root)).Error);
    }

    [Fact]
    public async Task Route_type_outside_by_type_routing_is_rejected()
    {
        var root = VersionThreeWithProcessor();
        root["version"] = 4;
        root["nodes"]![0]!["routing"]!["routes"]![0]!["type"] = 2;
        Assert.Equal(ProjectFormatError.InvalidProject, (await ReadFails(root)).Error);
    }

    private static JsonNode VersionThreeWithProcessor() => JsonNode.Parse("""
        {
          "format": "simulador-project", "version": 3, "name": "Prueba",
          "run": { "horizon": 40, "seed": 42, "maxEventsAtSameTime": 1000000, "maxTransfersAtSameTime": 1000000 },
          "nodes": [
            { "id": "s", "kind": "source",
              "source": { "firstArrivalTime": 0, "arrivalInterval": {"type":"constant","value":10}, "count": 4, "priority": 0 },
              "routing": { "rule": "fixed", "routes": [ { "targetId": "m", "weight": 1 } ] } },
            { "id": "m", "kind": "processor", "processor": { "processingTime": {"type":"constant","value":2} },
              "routing": { "rule": "fixed", "routes": [ { "targetId": "out", "weight": 1 } ] } },
            { "id": "out", "kind": "sink" }
          ],
          "layout": []
        }
        """)!;

    private static async Task<ProjectFormatException> ReadFails(JsonNode root)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(root.ToJsonString()));
        return await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream));
    }
}
