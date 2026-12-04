using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class WalkingOperatorFormatTests
{
    private static SimulationProject Project(double? walkSpeed) => new("Personal", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 1, 10), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(2) { Operators = new OperatorUse("gente") }, RoutingDefinition.To("out")),
            new OperatorPoolNodeDefinition("gente", new OperatorPoolDefinition(2, walkSpeed)),
            new SinkNodeDefinition("out")), new RunSettings(100),
        new ProjectLayout([new("s", new(2, 2)), new("m", new(12, 2)), new("gente", new(12, 10)), new("out", new(22, 2))]));

    [Theory]
    [InlineData(1.2, """{"count":2,"walkSpeed":1.2}""")]
    [InlineData(null, """{"count":2}""")]
    public async Task Walking_speed_round_trips_and_is_omitted_when_they_do_not_walk(double? walkSpeed, string json)
    {
        var project = Project(walkSpeed);
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        Assert.Equal(json, JsonNode.Parse(stream.ToArray())!["nodes"]![2]!["operators"]!.ToJsonString());
        stream.Position = 0;
        var loaded = await codec.ReadAsync(stream);
        Assert.Equal(project.Network.Nodes[2], loaded.Network.Nodes[2]);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("\"rápido\"")]
    public async Task Invalid_walking_speeds_are_rejected(string speed)
    {
        using var written = new MemoryStream();
        await new JsonProjectCodec().WriteAsync(written, Project(1));
        var root = JsonNode.Parse(written.ToArray())!;
        root["nodes"]![2]!["operators"]!["walkSpeed"] = JsonNode.Parse(speed);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(root.ToJsonString()));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream));
        Assert.Contains(error.Error, new[] { ProjectFormatError.InvalidProject, ProjectFormatError.InvalidJson });
    }
}
