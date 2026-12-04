using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class OperatorFormatTests
{
    [Theory]
    [InlineData(OperatorMode.Processing, "processing")]
    [InlineData(OperatorMode.SetupAndProcessing, "setupAndProcessing")]
    public async Task Operators_round_trip(OperatorMode mode, string literal)
    {
        var project = new SimulationProject("Operarios", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 1, 10), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(2)
                { Setup = new SetupDefinition(1), Operators = new OperatorUse("equipo", 2, mode) }, RoutingDefinition.To("out")),
            new OperatorPoolNodeDefinition("equipo", new OperatorPoolDefinition(3)),
            new SinkNodeDefinition("out")), new RunSettings(100),
            new ProjectLayout([new("s", new(0, 0)), new("m", new(200, 0)), new("equipo", new(200, 150)), new("out", new(400, 0))]));
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        var nodes = JsonNode.Parse(stream.ToArray())!["nodes"]!;
        Assert.Equal($$"""{"poolId":"equipo","count":2,"mode":"{{literal}}"}""", nodes[1]!["processor"]!["operators"]!.ToJsonString());
        Assert.Equal("""{"id":"equipo","kind":"operators","operators":{"count":3}}""", nodes[2]!.ToJsonString());
        stream.Position = 0;
        var loaded = await codec.ReadAsync(stream);
        Assert.Equal(project.Network.Nodes[1], loaded.Network.Nodes[1] with { Routing = project.Network.Nodes[1].Routing });
        Assert.Equal(project.Network.Nodes[2], loaded.Network.Nodes[2]);
        Assert.Equal(new NodePosition(200, 150), loaded.Layout!.Positions["equipo"]);
    }

    [Theory]
    [InlineData(3, """{ "id": "equipo", "kind": "operators", "operators": {"count":1} }""", null, ProjectFormatError.InvalidProject)]
    [InlineData(3, null, """{"poolId":"equipo","count":1,"mode":"processing"}""", ProjectFormatError.InvalidProject)]
    [InlineData(4, """{ "id": "equipo", "kind": "operators", "operators": {"count":0} }""", null, ProjectFormatError.InvalidProject)]
    [InlineData(4, """{ "id": "equipo", "kind": "operators" }""", null, ProjectFormatError.InvalidProject)]
    [InlineData(4, """{ "id": "equipo", "kind": "operators", "operators": {"count":1}, "routing": { "rule": "fixed", "routes": [ { "targetId": "out", "weight": 1 } ] } }""", null, ProjectFormatError.InvalidProject)]
    [InlineData(4, """{ "id": "equipo", "kind": "sink", "operators": {"count":1} }""", null, ProjectFormatError.InvalidProject)]
    [InlineData(4, """{ "id": "equipo", "kind": "operators", "operators": {"count":1} }""", """{"poolId":"nadie","count":1,"mode":"processing"}""", ProjectFormatError.InvalidProject)]
    [InlineData(4, """{ "id": "equipo", "kind": "operators", "operators": {"count":1} }""", """{"poolId":"equipo","count":2,"mode":"processing"}""", ProjectFormatError.InvalidProject)]
    [InlineData(4, """{ "id": "equipo", "kind": "operators", "operators": {"count":1} }""", """{"poolId":"equipo","count":1,"mode":"sometimes"}""", ProjectFormatError.InvalidJson)]
    [InlineData(4, """{ "id": "equipo", "kind": "operators", "operators": {"count":1} }""", """{"poolId":"equipo","count":1}""", ProjectFormatError.InvalidJson)]
    public async Task Invalid_operators_are_rejected(int version, string? pool, string? use, ProjectFormatError expected)
    {
        var root = JsonNode.Parse("""
            {
              "format": "simulador-project", "version": 4, "name": "Prueba",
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
        root["version"] = version;
        if (pool is not null) root["nodes"]!.AsArray().Add(JsonNode.Parse(pool));
        if (use is not null) root["nodes"]![1]!["processor"]!["operators"] = JsonNode.Parse(use);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(root.ToJsonString()));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream));
        Assert.Equal(expected, error.Error);
    }
}
