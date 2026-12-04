using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class AssemblySplitFormatTests
{
    private static SimulationProject With(ProcessorDefinition machine) => new("Ensamble", new NetworkDefinition(
        new SourceNodeDefinition("s", new SourceDefinition(0, 1, 10), RoutingDefinition.To("m")),
        new ProcessorNodeDefinition("m", machine, RoutingDefinition.To("out")),
        new SinkNodeDefinition("out")), new RunSettings(100));

    public static TheoryData<string, string> RoundTrips => new()
    {
        { "assembly", """{"outputType":3,"parts":[{"type":1,"count":1},{"type":2,"count":4}]}""" },
        { "split", """{"count":12,"outputType":5}""" },
        { "split", """{"count":3}""" },
    };

    [Theory]
    [MemberData(nameof(RoundTrips))]
    public async Task Assembly_and_split_round_trip(string field, string expected)
    {
        var machine = field == "assembly"
            ? new ProcessorDefinition(2) { Assembly = new AssemblyDefinition(3, new PartCount(1, 1), new PartCount(2, 4)) }
            : new ProcessorDefinition(2) { Split = expected.Contains("outputType") ? new SplitDefinition(12, 5) : new SplitDefinition(3) };
        var project = With(machine);
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        var processor = JsonNode.Parse(stream.ToArray())!["nodes"]![1]!["processor"]!;
        Assert.Equal(expected, processor[field]!.ToJsonString());
        Assert.Null(processor[field == "assembly" ? "split" : "assembly"]);
        stream.Position = 0;
        var loaded = await codec.ReadAsync(stream);
        Assert.Equal(machine, ((ProcessorNodeDefinition)loaded.Network.Nodes[1]).Processor);
    }

    [Theory]
    [InlineData(3, "assembly", """{"outputType":3,"parts":[{"type":1,"count":1}]}""", ProjectFormatError.InvalidProject)]
    [InlineData(3, "split", """{"count":2}""", ProjectFormatError.InvalidProject)]
    [InlineData(4, "assembly", """{"outputType":3,"parts":[]}""", ProjectFormatError.InvalidProject)]
    [InlineData(4, "assembly", """{"outputType":3,"parts":[null]}""", ProjectFormatError.InvalidProject)]
    [InlineData(4, "assembly", """{"outputType":0,"parts":[{"type":1,"count":1}]}""", ProjectFormatError.InvalidProject)]
    [InlineData(4, "assembly", """{"outputType":3,"parts":[{"type":1,"count":0}]}""", ProjectFormatError.InvalidProject)]
    [InlineData(4, "assembly", """{"outputType":3,"parts":[{"type":1,"count":1},{"type":1,"count":2}]}""", ProjectFormatError.InvalidProject)]
    [InlineData(4, "assembly", """{"outputType":3}""", ProjectFormatError.InvalidJson)]
    [InlineData(4, "assembly", """{"outputType":3,"parts":null}""", ProjectFormatError.InvalidJson)]
    [InlineData(4, "assembly", """{"parts":[{"type":1,"count":1}]}""", ProjectFormatError.InvalidJson)]
    [InlineData(4, "assembly", """{"outputType":3,"parts":[{"type":1}]}""", ProjectFormatError.InvalidJson)]
    [InlineData(4, "split", """{"count":0}""", ProjectFormatError.InvalidProject)]
    [InlineData(4, "split", """{"count":2,"outputType":0}""", ProjectFormatError.InvalidProject)]
    [InlineData(4, "split", """{"outputType":2}""", ProjectFormatError.InvalidJson)]
    [InlineData(4, "split", """{"count":2,"extra":1}""", ProjectFormatError.InvalidJson)]
    public async Task Invalid_assembly_and_split_are_rejected(int version, string field, string value, ProjectFormatError expected)
    {
        var root = Document(version);
        root["nodes"]![1]!["processor"]![field] = JsonNode.Parse(value);
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => Read(root));
        Assert.Equal(expected, error.Error);
    }

    [Fact]
    public async Task A_machine_cannot_batch_and_assemble()
    {
        var root = Document(4);
        root["nodes"]![1]!["processor"]!["batch"] = JsonNode.Parse("""{"size":2}""");
        root["nodes"]![1]!["processor"]!["split"] = JsonNode.Parse("""{"count":2}""");
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => Read(root));
        Assert.Equal(ProjectFormatError.InvalidProject, error.Error);
    }

    private static async Task Read(JsonNode root)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(root.ToJsonString()));
        await new JsonProjectCodec().ReadAsync(stream);
    }

    private static JsonNode Document(int version)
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
        return root;
    }
}
