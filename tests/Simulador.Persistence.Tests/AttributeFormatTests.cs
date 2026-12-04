using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class AttributeFormatTests
{
    private static readonly SourceDefinition Weighed = new(0, 1, 10)
    {
        Types = [new TypeShare(1, 1), new TypeShare(2, 1)],
        Attributes = [new AttributeAssignment("peso", new UniformDistribution(5, 10)), new AttributeAssignment("largo", 3) { Type = 2 }]
    };

    private static SimulationProject Project(SourceDefinition source, RoutingDefinition? routing = null, ProcessorDefinition? machine = null,
        params EntityTypeDefinition[] types) => new("Atributos", new NetworkDefinition(
            new SourceNodeDefinition("s", source, routing ?? RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", machine ?? new ProcessorDefinition(1), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")) { Types = types }, new RunSettings(100),
        new ProjectLayout([new("s", new(2, 2)), new("m", new(8, 2)), new("out", new(14, 2))]));

    private static async Task<(JsonNode Json, SimulationProject Loaded)> RoundTrip(SimulationProject project)
    {
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        var json = JsonNode.Parse(stream.ToArray())!;
        stream.Position = 0;
        return (json, await codec.ReadAsync(stream));
    }

    private static async Task<ProjectFormatException> Rejected(JsonNode json)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        return await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream));
    }

    [Fact]
    public async Task The_type_catalog_round_trips_and_is_left_out_when_empty()
    {
        var (json, loaded) = await RoundTrip(Project(Weighed, types:
            [new EntityTypeDefinition(1, "Tornillo") { Color = "#B03A2E", Priority = 2 }, new EntityTypeDefinition(2, "Tuerca")]));
        Assert.Equal("""[{"type":1,"name":"Tornillo","color":"#B03A2E","priority":2},{"type":2,"name":"Tuerca"}]""", json["types"]!.ToJsonString());
        Assert.Equal(["Tornillo", "Tuerca"], loaded.Network.Types.Select(type => type.Name));
        Assert.Equal(new EntityTypeDefinition(1, "Tornillo") { Color = "#B03A2E", Priority = 2 }, loaded.Network.Types[0]);

        (json, loaded) = await RoundTrip(Project(new SourceDefinition(0, 1, 10)));
        Assert.False(json.AsObject().ContainsKey("types"));
        Assert.Empty(loaded.Network.Types);
    }

    [Fact]
    public async Task Attributes_conditions_and_the_time_attribute_round_trip()
    {
        var routing = new RoutingDefinition(RoutingRule.ByAttribute,
            new RouteDefinition("m") { Condition = new AttributeCondition("peso", Comparison.GreaterOrEqual, 7.5) }, new RouteDefinition("out"));
        var machine = new ProcessorDefinition(2) { TimeAttribute = "largo" };
        var (json, loaded) = await RoundTrip(Project(Weighed, routing, machine));
        var source = json["nodes"]![0]!;
        Assert.Equal("""[{"name":"peso","value":{"type":"uniform","min":5,"max":10}},{"name":"largo","type":2,"value":{"type":"constant","value":3}}]""",
            source["source"]!["attributes"]!.ToJsonString());
        Assert.Equal("""{"rule":"byAttribute","routes":[{"targetId":"m","weight":1,"condition":{"attribute":"peso","comparison":"greaterOrEqual","value":7.5}},{"targetId":"out","weight":1}]}""",
            source["routing"]!.ToJsonString());
        Assert.Equal("largo", json["nodes"]![1]!["processor"]!["timeAttribute"]!.GetValue<string>());
        Assert.Equal(Weighed, ((SourceNodeDefinition)loaded.Network.Nodes[0]).Source);
        Assert.Equal(routing.Routes, loaded.Network.Nodes[0].Routing.Routes);
        Assert.Equal(RoutingRule.ByAttribute, loaded.Network.Nodes[0].Routing.Rule);
        Assert.Equal(machine, ((ProcessorNodeDefinition)loaded.Network.Nodes[1]).Processor);

        (json, _) = await RoundTrip(Project(new SourceDefinition(0, 1, 10)));
        Assert.False(json["nodes"]![0]!["source"]!.AsObject().ContainsKey("attributes"));
        Assert.False(json["nodes"]![1]!["processor"]!.AsObject().ContainsKey("timeAttribute"));
        Assert.False(json["nodes"]![0]!["routing"]!["routes"]![0]!.AsObject().ContainsKey("condition"));
    }

    [Theory]
    [InlineData("less", Comparison.Less)]
    [InlineData("lessOrEqual", Comparison.LessOrEqual)]
    [InlineData("greater", Comparison.Greater)]
    [InlineData("equal", Comparison.Equal)]
    [InlineData("notEqual", Comparison.NotEqual)]
    public async Task Every_comparison_has_a_literal(string literal, Comparison comparison)
    {
        var routing = new RoutingDefinition(RoutingRule.ByAttribute, new RouteDefinition("m") { Condition = new AttributeCondition("peso", comparison, 1) });
        var (json, loaded) = await RoundTrip(Project(Weighed, routing));
        Assert.Equal(literal, json["nodes"]![0]!["routing"]!["routes"]![0]!["condition"]!["comparison"]!.GetValue<string>());
        Assert.Equal(comparison, loaded.Network.Nodes[0].Routing.Routes[0].Condition!.Comparison);
    }

    [Theory]
    [InlineData("$.types", """[null]""")]
    [InlineData("$.types", """[{"type":1,"name":"A"},{"type":1,"name":"B"}]""")]
    [InlineData("$.types", """[{"type":1,"name":"A","color":"rojo"}]""")]
    [InlineData("$.types", """[{"type":1}]""")]
    [InlineData("$.nodes[0].source.attributes", """[null]""")]
    [InlineData("$.nodes[0].source.attributes", """[{"name":"1peso","value":{"type":"constant","value":1}}]""")]
    [InlineData("$.nodes[0].source.attributes", """[{"name":"peso","value":4}]""")]
    [InlineData("$.nodes[1].processor.timeAttribute", "\"pso\"")]
    [InlineData("$.nodes[0].routing", """{"rule":"byAttribute","routes":[{"targetId":"m","weight":1,"condition":{"attribute":"peso","comparison":">","value":1}}]}""")]
    [InlineData("$.nodes[0].routing", """{"rule":"byAttribute","routes":[{"targetId":"m","weight":1,"condition":{"attribute":"pso","comparison":"less","value":1}}]}""")]
    [InlineData("$.nodes[0].routing", """{"rule":"fixed","routes":[{"targetId":"m","weight":1,"condition":{"attribute":"peso","comparison":"less","value":1}}]}""")]
    [InlineData("$.nodes[0].routing", """{"rule":"byAttribute","routes":[{"targetId":"m","weight":1,"condition":{"attribute":"peso","comparison":"less"}}]}""")]
    public async Task Invalid_types_attributes_and_conditions_are_rejected(string path, string value)
    {
        var (json, _) = await RoundTrip(Project(Weighed));
        Set(json, path, JsonNode.Parse(value));
        var error = await Rejected(json);
        Assert.Contains(error.Error, new[] { ProjectFormatError.InvalidProject, ProjectFormatError.InvalidJson });
    }

    [Theory]
    [InlineData("$.types", """[{"type":1,"name":"Tornillo"}]""", "$.types")]
    [InlineData("$.nodes[0].source.attributes", """[{"name":"peso","value":{"type":"constant","value":1}}]""", "$.nodes[0].source.attributes")]
    [InlineData("$.nodes[1].processor.timeAttribute", "\"peso\"", "$.nodes[1].processor.timeAttribute")]
    [InlineData("$.nodes[0].routing", """{"rule":"byAttribute","routes":[{"targetId":"m","weight":1}]}""", "$.nodes[0].routing.rule")]
    [InlineData("$.nodes[0].routing", """{"rule":"fixed","routes":[{"targetId":"m","weight":1,"condition":{"attribute":"peso","comparison":"less","value":1}}]}""",
        "$.nodes[0].routing.routes")]
    public async Task Types_and_attributes_need_version_4(string path, string value, string reported)
    {
        var (json, _) = await RoundTrip(Project(new SourceDefinition(0, 1, 10)));
        json["version"] = 3;
        Set(json, path, JsonNode.Parse(value));
        var error = await Rejected(json);
        Assert.Equal(reported, error.JsonPath);
        Assert.Contains("atributos", error.Message);
    }

    /// <summary>Sets the property a simple path like <c>$.nodes[1].processor.timeAttribute</c> names.</summary>
    private static void Set(JsonNode json, string path, JsonNode? value)
    {
        var parts = path[2..].Split('.');
        var node = json;
        for (var i = 0; i < parts.Length; i++)
        {
            var part = parts[i];
            var index = part.IndexOf('[');
            var name = index < 0 ? part : part[..index];
            if (i == parts.Length - 1 && index < 0)
            {
                node[name] = value;
                return;
            }
            node = node[name]!;
            if (index >= 0) node = node[int.Parse(part[(index + 1)..^1])]!;
        }
    }
}
