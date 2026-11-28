using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class ProjectLayoutTests
{
    [Fact]
    public async Task Version_two_preserves_layout_without_changing_simulation()
    {
        var original = ProjectFixture.Create() with
        {
            Layout = new ProjectLayout(new Dictionary<string, NodePosition> { ["entrada"] = new(30, 50), ["out"] = new(700, 100) })
        };
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, original);
        Assert.Contains("\"version\": 2", Encoding.UTF8.GetString(stream.ToArray()));
        stream.Position = 0;
        var loaded = await codec.ReadAsync(stream);
        Assert.Equal(original.Layout.Positions.OrderBy(pair => pair.Key), loaded.Layout!.Positions.OrderBy(pair => pair.Key));
        var service = new ProjectService(new JsonProjectStore());
        var first = service.CreateRun(original);
        var second = service.CreateRun(loaded);
        first.RunUntil(200);
        second.RunUntil(200);
        Assert.Equal(first.GetStatistics(), second.GetStatistics());
    }

    [Fact]
    public async Task Version_one_still_loads_without_layout()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(ProjectFixture.Json));
        var loaded = await new JsonProjectCodec().ReadAsync(stream);
        Assert.Null(loaded.Layout);
    }

    [Theory]
    [InlineData("unknown-id")]
    [InlineData("duplicate-id")]
    [InlineData("negative")]
    public async Task Invalid_layout_is_rejected(string mutation)
    {
        var root = JsonNode.Parse(ProjectFixture.Json)!;
        root["version"] = 2;
        var entry = new JsonObject { ["nodeId"] = "s", ["x"] = 20, ["y"] = 30 };
        root["layout"] = new JsonArray(entry);
        if (mutation == "unknown-id") entry["nodeId"] = "missing";
        if (mutation == "negative") entry["x"] = -1;
        if (mutation == "duplicate-id") root["layout"]!.AsArray().Add(entry.DeepClone());
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(root.ToJsonString()));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream));
        Assert.Equal(ProjectFormatError.InvalidProject, error.Error);
    }
}
