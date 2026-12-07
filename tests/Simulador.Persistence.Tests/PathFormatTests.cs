using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class PathFormatTests
{
    private static SimulationProject Project(bool home) => new("Pasillos", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 1, 10), new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("m")) { TransporterId = "carros" }),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(2) { Operators = new OperatorUse("gente") }, RoutingDefinition.To("out")),
            new OperatorPoolNodeDefinition("gente", new OperatorPoolDefinition(2, 1.2) { ReturnHome = home }),
            new TransporterPoolNodeDefinition("carros", new TransporterPoolDefinition(1, 2) { ReturnHome = home }),
            new SinkNodeDefinition("out"),
            new WaypointNodeDefinition("paso_1", RoutingDefinition.To("paso_2")),
            new WaypointNodeDefinition("paso_2", RoutingDefinition.None)), new RunSettings(100),
        new ProjectLayout([
            new("s", new(2, 2)), new("m", new(12, 2)), new("gente", new(12, 10)), new("carros", new(2, 10)), new("out", new(22, 2)),
            new("paso_1", new(2, 5)), new("paso_2", new(12, 5))
        ]));

    private static async Task<(JsonNode Json, SimulationProject Loaded)> RoundTrip(SimulationProject project)
    {
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        var json = JsonNode.Parse(stream.ToArray())!;
        stream.Position = 0;
        return (json, await codec.ReadAsync(stream));
    }

    [Fact]
    public async Task Waypoints_and_their_aisles_round_trip()
    {
        var project = Project(home: true);
        var (json, loaded) = await RoundTrip(project);
        Assert.Equal("""{"id":"paso_1","kind":"waypoint","routing":{"rule":"fixed","routes":[{"targetId":"paso_2","weight":1}]}}""",
            json["nodes"]![5]!.ToJsonString());
        Assert.Equal("""{"id":"paso_2","kind":"waypoint","routing":{"rule":"fixed","routes":[]}}""", json["nodes"]![6]!.ToJsonString());
        Assert.Equal(project.Network.Nodes.Count, loaded.Network.Nodes.Count);
        for (var i = 0; i < project.Network.Nodes.Count; i++)
        {
            Assert.Equal(project.Network.Nodes[i].GetType(), loaded.Network.Nodes[i].GetType());
            Assert.Equal(project.Network.Nodes[i].Routing.Routes, loaded.Network.Nodes[i].Routing.Routes);
        }
    }

    [Theory]
    [InlineData(true, """{"count":2,"walkSpeed":1.2,"returnHome":true}""", """{"count":1,"speed":2,"loadTime":0,"unloadTime":0,"returnHome":true}""")]
    [InlineData(false, """{"count":2,"walkSpeed":1.2}""", """{"count":1,"speed":2,"loadTime":0,"unloadTime":0}""")]
    public async Task Return_home_round_trips_and_is_omitted_when_off(bool home, string operators, string transporters)
    {
        var project = Project(home);
        var (json, loaded) = await RoundTrip(project);
        Assert.Equal(operators, json["nodes"]![2]!["operators"]!.ToJsonString());
        Assert.Equal(transporters, json["nodes"]![3]!["transporters"]!.ToJsonString());
        Assert.Equal(project.Network.Nodes[2], loaded.Network.Nodes[2]);
        Assert.Equal(project.Network.Nodes[3], loaded.Network.Nodes[3]);
    }

    [Theory]
    [InlineData("""{"id":"p","kind":"waypoint"}""")] // aisles are routing: it must be there
    [InlineData("""{"id":"p","kind":"waypoint","routing":{"rule":"fixed","routes":[{"targetId":"out","weight":1}]}}""")]
    [InlineData("""{"id":"p","kind":"waypoint","queue":{"discipline":"fifo"},"routing":{"rule":"fixed","routes":[]}}""")]
    public async Task Invalid_waypoints_are_rejected(string node)
    {
        var (json, _) = await RoundTrip(Project(home: false));
        json["nodes"]!.AsArray().Add(JsonNode.Parse(node));
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream));
        Assert.Contains(error.Error, new[] { ProjectFormatError.InvalidProject, ProjectFormatError.InvalidJson });
    }

    [Fact]
    public async Task Only_walking_operators_go_home()
    {
        var (json, _) = await RoundTrip(Project(home: true));
        json["nodes"]![2]!["operators"]!.AsObject().Remove("walkSpeed");
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream));
        Assert.Equal(ProjectFormatError.InvalidProject, error.Error);
    }

    [Fact]
    public async Task Only_aisles_with_rules_require_version_20()
    {
        var project = Project(home: false);
        var (plain, _) = await RoundTrip(project);
        Assert.NotEqual(20, (int)plain["version"]!);
        Assert.Null(plain["nodes"]![5]!["routing"]!["routes"]![0]!["oneWay"]);
        var waypoint = (WaypointNodeDefinition)project.Network.Nodes[5];
        var route = new RouteDefinition("paso_2") { OneWay = true, Exclusive = true };
        var edited = waypoint with { Routing = waypoint.Routing.With(waypoint.Routing.Rule, [route]) };
        var network = new NetworkDefinition([.. project.Network.Nodes.Select(node => node.Id == edited.Id ? edited : node)]);
        var (json, loaded) = await RoundTrip(project with { Network = network });
        Assert.Equal(20, (int)json["version"]!);
        Assert.Equal(route, Assert.Single(loaded.Network.Nodes[5].Routing.Routes));
        json["version"] = 19;
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream));
        Assert.Equal("$.nodes[5].routing.routes[0]", error.JsonPath);
    }

    [Fact]
    public async Task Waypoints_need_version_4()
    {
        var (json, _) = await RoundTrip(new SimulationProject("Viejo", new NetworkDefinition(new SinkNodeDefinition("out")), new RunSettings(10)));
        json["version"] = 3;
        json["layout"] = new JsonArray();
        json["nodes"]!.AsArray().Add(JsonNode.Parse("""{"id":"p","kind":"waypoint","routing":{"rule":"fixed","routes":[]}}"""));
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream));
        Assert.Equal("$.nodes[1].kind", error.JsonPath);
    }
}
