using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class BreakdownFormatTests
{
    private static SimulationProject WithBreakdowns() => new("Averías", new NetworkDefinition(
        new SourceNodeDefinition("s", new SourceDefinition(0, 1, 10), RoutingDefinition.To("m")),
        new ProcessorNodeDefinition("m", new ProcessorDefinition(2)
        {
            Breakdowns = new BreakdownDefinition(new ExponentialDistribution(90), new TriangularDistribution(2, 5, 12))
        }, RoutingDefinition.To("out")),
        new SinkNodeDefinition("out")), new RunSettings(100));

    [Fact]
    public async Task Breakdowns_round_trip_with_readable_names()
    {
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, WithBreakdowns());
        var root = JsonNode.Parse(stream.ToArray())!;
        Assert.Equal("""{"timeBetweenFailures":{"type":"exponential","mean":90},"repairTime":{"type":"triangular","min":2,"mode":5,"max":12}}""",
            root["nodes"]![1]!["processor"]!["breakdowns"]!.ToJsonString());
        stream.Position = 0;
        var loaded = await codec.ReadAsync(stream);
        Assert.Equal(((ProcessorNodeDefinition)WithBreakdowns().Network.Nodes[1]).Processor,
            ((ProcessorNodeDefinition)loaded.Network.Nodes[1]).Processor);
    }

    [Fact]
    public async Task Machines_without_breakdowns_omit_the_field()
    {
        using var stream = new MemoryStream();
        await new JsonProjectCodec().WriteAsync(stream, ProjectFixture.Create());
        Assert.DoesNotContain("breakdowns", Encoding.UTF8.GetString(stream.ToArray()));
    }

    [Theory]
    [InlineData(3, """{"timeBetweenFailures":{"type":"constant","value":5},"repairTime":{"type":"constant","value":1}}""", ProjectFormatError.InvalidProject)]
    [InlineData(4, """{"timeBetweenFailures":{"type":"constant","value":0},"repairTime":{"type":"constant","value":1}}""", ProjectFormatError.InvalidProject)]
    [InlineData(4, """{"timeBetweenFailures":{"type":"constant","value":5}}""", ProjectFormatError.InvalidJson)]
    [InlineData(4, """{"timeBetweenFailures":{"type":"constant","value":5},"repairTime":{"type":"constant","value":1},"extra":1}""", ProjectFormatError.InvalidJson)]
    [InlineData(4, """{"timeBetweenFailures":5,"repairTime":{"type":"constant","value":1}}""", ProjectFormatError.InvalidProject)]
    public async Task Invalid_breakdowns_are_rejected(int version, string breakdowns, ProjectFormatError expected)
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
        root["nodes"]![1]!["processor"]!["breakdowns"] = JsonNode.Parse(breakdowns);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(root.ToJsonString()));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream));
        Assert.Equal(expected, error.Error);
    }
}
