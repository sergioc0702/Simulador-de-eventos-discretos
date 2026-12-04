using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class SetupFormatTests
{
    private static SimulationProject WithSetup(SetupMode mode) => new("Preparación", new NetworkDefinition(
        new SourceNodeDefinition("s", new SourceDefinition(0, 1, 10), RoutingDefinition.To("m")),
        new ProcessorNodeDefinition("m", new ProcessorDefinition(2) { Setup = new SetupDefinition(new UniformDistribution(1, 3), mode) },
            RoutingDefinition.To("out")),
        new SinkNodeDefinition("out")), new RunSettings(100));

    [Theory]
    [InlineData(SetupMode.OnTypeChange, "typeChange")]
    [InlineData(SetupMode.Always, "always")]
    public async Task Setup_round_trips_with_readable_mode(SetupMode mode, string literal)
    {
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, WithSetup(mode));
        var root = JsonNode.Parse(stream.ToArray())!;
        Assert.Equal($$$"""{"mode":"{{{literal}}}","time":{"type":"uniform","min":1,"max":3}}""",
            root["nodes"]![1]!["processor"]!["setup"]!.ToJsonString());
        stream.Position = 0;
        var loaded = await codec.ReadAsync(stream);
        Assert.Equal(((ProcessorNodeDefinition)WithSetup(mode).Network.Nodes[1]).Processor,
            ((ProcessorNodeDefinition)loaded.Network.Nodes[1]).Processor);
    }

    [Theory]
    [InlineData(3, """{"mode":"always","time":{"type":"constant","value":1}}""", ProjectFormatError.InvalidProject)]
    [InlineData(4, """{"mode":"Always","time":{"type":"constant","value":1}}""", ProjectFormatError.InvalidJson)]
    [InlineData(4, """{"mode":"always"}""", ProjectFormatError.InvalidJson)]
    [InlineData(4, """{"time":{"type":"constant","value":1}}""", ProjectFormatError.InvalidJson)]
    [InlineData(4, """{"mode":"always","time":{"type":"constant","value":-1}}""", ProjectFormatError.InvalidProject)]
    public async Task Invalid_setup_is_rejected(int version, string setup, ProjectFormatError expected)
    {
        var root = JsonNode.Parse("""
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
        root["version"] = version;
        root["nodes"]![1]!["processor"]!["setup"] = JsonNode.Parse(setup);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(root.ToJsonString()));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream));
        Assert.Equal(expected, error.Error);
    }
}
