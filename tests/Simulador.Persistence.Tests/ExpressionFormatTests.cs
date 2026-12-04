using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Simulador.Model.Expressions;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class ExpressionFormatTests
{
    [Fact]
    public async Task RoundTripsLabelsTriggersAndOriginalExpressionText()
    {
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, Project());
        var json = JsonNode.Parse(stream.ToArray())!;
        Assert.Equal(9, (int)json["version"]!);
        var wire = json["nodes"]![1]!;
        Assert.Equal(3, (double)wire["labels"]![0]!["value"]!);
        Assert.Equal("esta.contador = 4", (string?)wire["triggers"]!["enter"]![0]);
        Assert.Equal("expression", (string?)wire["processor"]!["processingTime"]!["kind"]);
        Assert.Equal("tiempo >= 4", (string?)wire["routing"]!["routes"]![0]!["conditionText"]);
        stream.Position = 0;

        var restored = await codec.ReadAsync(stream);
        var machine = Assert.IsType<ProcessorNodeDefinition>(restored.Network.Nodes[1]);
        Assert.Equal(new ElementLabel("contador", 3), Assert.Single(machine.Labels));
        Assert.Equal("esta.contador = 4", Assert.Single(machine.Triggers!.Enter).Text);
        Assert.Equal("esta.contador = 0", Assert.Single(machine.Triggers!.BeforeExit).Text);
        Assert.Equal("  esta.contador + 0,5  ", Assert.IsType<ExpressionDistribution>(machine.Processor.ProcessingTime).Text);
        Assert.Equal("tiempo >= 4", machine.Routing.Routes[0].ConditionExpression!.Text);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public async Task ReadsOldVersionsAndWritesTheMinimumVersion(int version)
    {
        var codec = new JsonProjectCodec();
        var json = JsonNode.Parse(ProjectFixture.Json)!;
        json["version"] = version;
        if (version >= 2) json["layout"] = new JsonArray();
        if (version >= 3) json["nodes"]![0]!["source"]!["arrivalInterval"] = new JsonObject { ["type"] = "constant", ["value"] = 10 };
        using var old = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        var project = await codec.ReadAsync(old);
        Assert.All(project.Network.Nodes, node => { Assert.Empty(node.Labels); Assert.Null(node.Triggers); });

        using var rewritten = new MemoryStream();
        await codec.WriteAsync(rewritten, project);
        Assert.Equal(5, (int)JsonNode.Parse(rewritten.ToArray())!["version"]!);
    }

    [Theory]
    [InlineData("version")]
    [InlineData("invalid-trigger")]
    [InlineData("duplicate-condition")]
    [InlineData("hybrid-duration")]
    public async Task RejectsInvalidExpressionWireObjects(string mutation)
    {
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, Project());
        var json = JsonNode.Parse(stream.ToArray())!;
        var node = json["nodes"]![1]!;
        switch (mutation)
        {
            case "version": json["version"] = 8; break;
            case "invalid-trigger": node["triggers"]!["enter"]![0] = "esta.contador = )"; break;
            case "duplicate-condition":
                node["routing"]!["routes"]![0]!["condition"] = new JsonObject
                { ["attribute"] = "x", ["comparison"] = "equal", ["value"] = 2 };
                break;
            case "hybrid-duration": node["processor"]!["processingTime"]!["type"] = "constant"; break;
        }
        using var bad = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        await Assert.ThrowsAsync<ProjectFormatException>(() => codec.ReadAsync(bad));
    }

    private static SimulationProject Project() => new("Con lógica", new NetworkDefinition(
        new SourceNodeDefinition("entrada", new SourceDefinition(0, new ConstantDistribution(10), 2), RoutingDefinition.To("maquina")),
        new ProcessorNodeDefinition("maquina", new ProcessorDefinition(new ExpressionDistribution("  esta.contador + 0,5  ")),
            new RoutingDefinition(RoutingRule.ByAttribute,
                new RouteDefinition("salida") { ConditionExpression = new("tiempo >= 4") }))
        {
            Labels = [new("contador", 3)],
            Triggers = new([new("esta.contador = 4")], [new("esta.contador = 0")])
        },
        new SinkNodeDefinition("salida")), new RunSettings(60, 42, 10000, 10000));
}
