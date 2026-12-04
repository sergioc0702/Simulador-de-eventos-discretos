using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class LayoutUnitsTests
{
    private static JsonNode Project(int version, string interval = "{\"type\":\"constant\",\"value\":10}") => JsonNode.Parse($$"""
        {
          "format": "simulador-project", "version": {{version}}, "name": "Prueba",
          "run": { "horizon": 40, "seed": 42, "maxEventsAtSameTime": 1000000, "maxTransfersAtSameTime": 1000000 },
          "nodes": [
            { "id": "s", "kind": "source",
              "source": { "firstArrivalTime": 0, "arrivalInterval": {{interval}}, "count": 4, "priority": 0 },
              "routing": { "rule": "fixed", "routes": [ { "targetId": "out", "weight": 1 } ] } },
            { "id": "out", "kind": "sink" }
          ],
          "layout": [ { "nodeId": "s", "x": 0, "y": 0 }, { "nodeId": "out", "x": 200, "y": 144 } ]
        }
        """)!;

    private static async Task<SimulationProject> Read(JsonNode root)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(root.ToJsonString()));
        return await new JsonProjectCodec().ReadAsync(stream);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public async Task Older_versions_are_converted_from_pixels_to_metres(int version)
    {
        var layout = (await Read(Project(version, version == 2 ? "10" : "{\"type\":\"constant\",\"value\":10}"))).Layout!.Positions;
        Assert.Equal(new NodePosition(3.8, 2.1), layout["s"]);
        Assert.Equal(new NodePosition(13.8, 9.3), layout["out"]);
    }

    [Fact]
    public async Task Version_four_keeps_centres_in_metres_and_writes_them_back()
    {
        var project = await Read(Project(4));
        Assert.Equal(new NodePosition(200, 144), project.Layout!.Positions["out"]);
        using var stream = new MemoryStream();
        await new JsonProjectCodec().WriteAsync(stream, project);
        stream.Position = 0;
        Assert.Equal(new NodePosition(200, 144), (await new JsonProjectCodec().ReadAsync(stream)).Layout!.Positions["out"]);
    }
}
