using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class CostFormatTests
{
    [Fact]
    public async Task CostsRoundTripOnlyInTheRequiredVersion()
    {
        var original = ProjectFixture.Create();
        Assert.Equal(5, (int)(await Write(original))["version"]!);
        var cost = new CostDefinition(PerPart: 3.25);
        var project = original with { Network = original.Network.WithNodes([original.Network.Nodes[0] with { Cost = cost },
            .. original.Network.Nodes.Skip(1)]) };
        var document = await Write(project);
        Assert.Equal(13, (int)document["version"]!);
        Assert.Equal(3.25, (double)document["nodes"]![0]!["cost"]!["perPart"]!);
        Assert.Equal(cost, (await Read(document)).Network.Nodes[0].Cost);

        document["version"] = 12;
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => Read(document));
        Assert.Contains("Los costos requieren la versión 13.", error.Message);
        Assert.Equal("$.nodes[0].cost", error.JsonPath);
    }

    private static async Task<JsonNode> Write(SimulationProject project)
    {
        using var stream = new MemoryStream();
        await new JsonProjectCodec().WriteAsync(stream, project);
        return JsonNode.Parse(stream.ToArray())!;
    }

    private static async Task<SimulationProject> Read(JsonNode json)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        return await new JsonProjectCodec().ReadAsync(stream);
    }
}
