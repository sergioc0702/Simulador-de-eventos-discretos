using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class ExperimentFormatTests
{
    private static SimulationProject With(RunSettings run) => new("Réplicas", new NetworkDefinition(
        new SourceNodeDefinition("s", new SourceDefinition(0, 1, 10), RoutingDefinition.To("out")),
        new SinkNodeDefinition("out")), run);

    [Theory]
    [InlineData(0, 1, null, null)]
    [InlineData(120.5, 1, 120.5, null)]
    [InlineData(0, 10, null, 10)]
    [InlineData(300, 25, 300d, 25)]
    public async Task Warm_up_and_replications_round_trip_and_are_omitted_by_default(double warmUp, int replications, double? writtenWarmUp, int? writtenReplications)
    {
        var project = With(new RunSettings(1000) { WarmUp = warmUp, Replications = replications });
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        var run = JsonNode.Parse(stream.ToArray())!["run"]!;
        Assert.Equal(writtenWarmUp, run["warmUp"]?.GetValue<double>());
        Assert.Equal(writtenReplications, run["replications"]?.GetValue<int>());
        stream.Position = 0;
        Assert.Equal(project.Run, (await codec.ReadAsync(stream)).Run);
    }

    [Theory]
    [InlineData(3, "warmUp", "10", ProjectFormatError.InvalidProject)]
    [InlineData(3, "replications", "5", ProjectFormatError.InvalidProject)]
    [InlineData(4, "warmUp", "-1", ProjectFormatError.InvalidProject)]
    [InlineData(4, "warmUp", "40", ProjectFormatError.InvalidProject)]
    [InlineData(4, "replications", "0", ProjectFormatError.InvalidProject)]
    [InlineData(4, "replications", "1001", ProjectFormatError.InvalidProject)]
    [InlineData(4, "replications", "2.5", ProjectFormatError.InvalidJson)]
    public async Task Invalid_values_are_rejected(int version, string field, string value, ProjectFormatError expected)
    {
        var root = JsonNode.Parse("""
            {
              "format": "simulador-project", "version": 4, "name": "Prueba",
              "run": { "horizon": 40, "seed": 42, "maxEventsAtSameTime": 1000000, "maxTransfersAtSameTime": 1000000 },
              "nodes": [
                { "id": "s", "kind": "source",
                  "source": { "firstArrivalTime": 0, "arrivalInterval": {"type":"constant","value":10}, "count": 4, "priority": 0 },
                  "routing": { "rule": "fixed", "routes": [ { "targetId": "out", "weight": 1 } ] } },
                { "id": "out", "kind": "sink" }
              ],
              "layout": []
            }
            """)!;
        root["version"] = version;
        root["run"]![field] = JsonNode.Parse(value);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(root.ToJsonString()));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream));
        Assert.Equal(expected, error.Error);
    }
}
