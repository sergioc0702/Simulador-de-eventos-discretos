using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class RoutingPullFormatTests
{
    [Theory]
    [InlineData(RoutingRule.FirstAvailable, "firstAvailable", null)]
    [InlineData(RoutingRule.RandomAvailable, "randomAvailable", null)]
    [InlineData(RoutingRule.ByExpression, "byExpression", "pieza.tipo")]
    public async Task RoutingRulesRoundTrip(RoutingRule rule, string literal, string? expression)
    {
        var fixture = ProjectFixture.Create();
        var source = fixture.Network.Nodes[0];
        var project = fixture with { Network = fixture.Network.WithNodes([source with
        {
            Routing = new RoutingDefinition(rule, source.Routing.Routes.ToArray()) { Expression = expression is null ? null : new(expression) }
        }, .. fixture.Network.Nodes.Skip(1)]) };
        var json = await Write(project);
        Assert.Equal(12, (int)json["version"]!);
        Assert.Equal(literal, (string?)json["nodes"]![0]!["routing"]!["rule"]);
        var loaded = await Read(json);
        Assert.Equal(rule, loaded.Network.Nodes[0].Routing.Rule);
        Assert.Equal(expression, loaded.Network.Nodes[0].Routing.Expression?.Text);
        Assert.Equal(json.ToJsonString(), (await Write(loaded)).ToJsonString());
    }

    [Theory]
    [InlineData(PullRule.InputOrder, "inputOrder", null, null)]
    [InlineData(PullRule.InputOrder, "inputOrder", "pieza.tipo = 2", null)]
    [InlineData(PullRule.LongestWaiting, "longestWaiting", null, null)]
    [InlineData(PullRule.LongestWaiting, "longestWaiting", "pieza.tipo = 2", null)]
    [InlineData(PullRule.HighestPriority, "highestPriority", null, null)]
    [InlineData(PullRule.HighestPriority, "highestPriority", "pieza.tipo = 2", null)]
    [InlineData(PullRule.ByExpression, "byExpression", null, "pieza.tipo")]
    [InlineData(PullRule.ByExpression, "byExpression", "pieza.tipo = 2", "pieza.tipo")]
    public async Task PullRulesRoundTrip(PullRule rule, string literal, string? requirement, string? value)
    {
        var fixture = ProjectFixture.Create();
        var pull = new PullDefinition(rule) { Requirement = requirement is null ? null : new(requirement), Value = value is null ? null : new(value) };
        var project = fixture with { Network = fixture.Network.WithNodes(fixture.Network.Nodes.Select((node, index) => index == 1 ? node with { Pull = pull } : node)) };
        var json = await Write(project);
        Assert.Equal(12, (int)json["version"]!);
        Assert.Equal(literal, (string?)json["nodes"]![1]!["pull"]!["rule"]);
        var loaded = await Read(json);
        Assert.Equal(pull, loaded.Network.Nodes[1].Pull);
        Assert.Equal(json.ToJsonString(), (await Write(loaded)).ToJsonString());
    }

    [Theory]
    [InlineData("rule", "\"firstAvailable\"", "$.nodes[0].routing.rule")]
    [InlineData("expression", "\"1\"", "$.nodes[0].routing.expression")]
    [InlineData("pull", "{\"rule\":\"inputOrder\"}", "$.nodes[0].pull")]
    public async Task OlderVersionsRejectTheNewFields(string field, string value, string path)
    {
        var json = await Write(ProjectFixture.Create());
        json["version"] = 11;
        var node = json["nodes"]![0]!;
        var container = field == "pull" ? node : node["routing"]!;
        container[field] = JsonNode.Parse(value);
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => Read(json));
        Assert.Contains("requieren la versión 12", error.Message);
        Assert.Equal(path, error.JsonPath);
    }

    [Fact]
    public async Task ExistingProjectsKeepTheirMinimumVersion()
    {
        var fixture = ProjectFixture.Create();
        Assert.Equal(5, (int)(await Write(fixture))["version"]!);
        var source = Assert.IsType<SourceNodeDefinition>(fixture.Network.Nodes[0]);
        var newSource = source with { Source = source.Source with { ArrivalInterval = new ParametricDistribution(DistributionFamily.Gamma, 0, 2, 3) } };
        var newer = fixture with { Network = fixture.Network.WithNodes([newSource, .. fixture.Network.Nodes.Skip(1)]) };
        Assert.Equal(11, (int)(await Write(newer))["version"]!);
    }

    [Fact]
    public async Task UnknownPullRuleIsRejected()
    {
        var json = await Write(ProjectFixture.Create());
        json["version"] = 12;
        json["nodes"]![1]!["pull"] = new JsonObject { ["rule"] = "lifo" };
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => Read(json));
        Assert.Equal(ProjectFormatError.InvalidJson, error.Error);
        Assert.Equal("$.nodes[1].pull.rule", error.JsonPath);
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
