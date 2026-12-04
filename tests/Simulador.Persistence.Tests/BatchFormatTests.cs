using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class BatchFormatTests
{
    private static SimulationProject WithBatch(BatchDefinition batch) => new("Lotes", new NetworkDefinition(
        new SourceNodeDefinition("s", new SourceDefinition(0, 1, 10), RoutingDefinition.To("m")),
        new ProcessorNodeDefinition("m", new ProcessorDefinition(2) { Batch = batch }, RoutingDefinition.To("out")),
        new SinkNodeDefinition("out")), new RunSettings(100));

    [Theory]
    [InlineData(4, 30.5, """{"size":4,"maxWait":30.5}""")]
    [InlineData(6, null, """{"size":6}""")]
    public async Task Batch_round_trips(int size, double? maxWait, string expected)
    {
        var project = WithBatch(new BatchDefinition(size, maxWait));
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        Assert.Equal(expected, JsonNode.Parse(stream.ToArray())!["nodes"]![1]!["processor"]!["batch"]!.ToJsonString());
        stream.Position = 0;
        var loaded = await codec.ReadAsync(stream);
        Assert.Equal(((ProcessorNodeDefinition)project.Network.Nodes[1]).Processor, ((ProcessorNodeDefinition)loaded.Network.Nodes[1]).Processor);
    }

    [Theory]
    [InlineData(3, """{"size":2}""", ProjectFormatError.InvalidProject)]
    [InlineData(4, """{"size":0}""", ProjectFormatError.InvalidProject)]
    [InlineData(4, """{"size":2,"maxWait":-1}""", ProjectFormatError.InvalidProject)]
    [InlineData(4, """{"maxWait":5}""", ProjectFormatError.InvalidJson)]
    [InlineData(4, """{"size":2.5}""", ProjectFormatError.InvalidJson)]
    [InlineData(4, """{"size":2,"extra":1}""", ProjectFormatError.InvalidJson)]
    public async Task Invalid_batches_are_rejected(int version, string batch, ProjectFormatError expected)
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
        root["nodes"]![1]!["processor"]!["batch"] = JsonNode.Parse(batch);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(root.ToJsonString()));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream));
        Assert.Equal(expected, error.Error);
    }
}
