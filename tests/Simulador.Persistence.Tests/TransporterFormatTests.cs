using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class TransporterFormatTests
{
    [Fact]
    public async Task Transporters_round_trip()
    {
        var project = new SimulationProject("Carros", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 1, 10),
                new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("out")) { TransporterId = "carros" }),
            new TransporterPoolNodeDefinition("carros", new TransporterPoolDefinition(3, 1.5, 2, 0.5)),
            new SinkNodeDefinition("out")), new RunSettings(100),
            new ProjectLayout([new("s", new(2, 2)), new("carros", new(10, 6)), new("out", new(20, 2))]));
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        var nodes = JsonNode.Parse(stream.ToArray())!["nodes"]!;
        Assert.Equal("carros", nodes[0]!["routing"]!["transporter"]!.GetValue<string>());
        Assert.Equal("transporters", nodes[1]!["kind"]!.GetValue<string>());
        Assert.Equal("""{"count":3,"speed":1.5,"loadTime":2,"unloadTime":0.5}""", nodes[1]!["transporters"]!.ToJsonString());
        Assert.Null(nodes[1]!["routing"]);
        // Elements that hand over directly do not write the field.
        stream.Position = 0;
        var loaded = await codec.ReadAsync(stream);
        Assert.Equal(project.Network.Nodes[1], loaded.Network.Nodes[1]);
        Assert.Equal("carros", loaded.Network.Nodes[0].Routing.TransporterId);
        Assert.Equal(new NodePosition(10, 6), loaded.Layout!.Positions["carros"]);
    }

    [Fact]
    public async Task Direct_handover_omits_the_transporter()
    {
        var project = new SimulationProject("Directo", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 1, 10), RoutingDefinition.To("out")), new SinkNodeDefinition("out")), new RunSettings(100));
        using var stream = new MemoryStream();
        await new JsonProjectCodec().WriteAsync(stream, project);
        Assert.Null(JsonNode.Parse(stream.ToArray())!["nodes"]![0]!["routing"]!["transporter"]);
    }

    [Fact]
    public async Task Battery_round_trips_and_requires_version_21()
    {
        var battery = new AgvBatteryDefinition(40, 7, 35, 2);
        var project = new SimulationProject("AGV", new NetworkDefinition(
            new TransporterPoolNodeDefinition("flota", new TransporterPoolDefinition(2, 1) { Battery = battery }),
            new SinkNodeDefinition("salida")), new RunSettings(100));
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        var json = JsonNode.Parse(stream.ToArray())!;
        Assert.Equal(21, (int)json["version"]!);
        stream.Position = 0;
        var saved = await codec.ReadAsync(stream);
        Assert.Equal(battery, Assert.IsType<TransporterPoolNodeDefinition>(saved.Network.Nodes[0]).Fleet.Battery);
        json["version"] = 20;
        using var previous = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        Assert.Equal("$.nodes[0].transporters.battery", (await Assert.ThrowsAsync<ProjectFormatException>(
            () => codec.ReadAsync(previous))).JsonPath);
    }

    [Theory]
    [InlineData(true, OperatorDispatchMode.Fifo, 22)]
    [InlineData(false, OperatorDispatchMode.PreemptiveTasks, 28)]
    [InlineData(false, OperatorDispatchMode.Priority, 22)]
    [InlineData(false, OperatorDispatchMode.Fifo, 5)]
    public async Task Operator_transport_and_dispatch_use_the_lowest_compatible_version(
        bool carry, OperatorDispatchMode mode, int version)
    {
        var route = new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("out")) { TransporterId = carry ? "grupo" : null };
        var pool = new OperatorPoolNodeDefinition("grupo", new OperatorPoolDefinition(1, 1) { Dispatch = mode });
        var project = new SimulationProject("Operarios", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 1, 10), route), pool, new SinkNodeDefinition("out")), new RunSettings(100));
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        var json = JsonNode.Parse(stream.ToArray())!;
        Assert.Equal(version, (int)json["version"]!);
        stream.Position = 0;
        var read = await codec.ReadAsync(stream);
        Assert.Equal(route.TransporterId, read.Network.Nodes[0].Routing.TransporterId);
        Assert.Equal(pool, read.Network.Nodes[1]);
        if (version < 22) return;
        json["version"] = 21;
        using var previous = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => codec.ReadAsync(previous));
        Assert.Equal(carry ? "$.nodes[0].routing.transporter" : "$.nodes[1].operators.dispatch", error.JsonPath);
    }

    private const string Fleet = """{ "id": "carros", "kind": "transporters", "transporters": {"count":1,"speed":1,"loadTime":0,"unloadTime":0} }""";

    [Theory]
    [InlineData(3, Fleet, null)]
    [InlineData(3, null, "carros")]
    [InlineData(4, """{ "id": "carros", "kind": "transporters" }""", null)]
    [InlineData(4, """{ "id": "carros", "kind": "transporters", "transporters": {"count":0,"speed":1,"loadTime":0,"unloadTime":0} }""", null)]
    [InlineData(4, """{ "id": "carros", "kind": "transporters", "transporters": {"count":1,"speed":0,"loadTime":0,"unloadTime":0} }""", null)]
    [InlineData(4, """{ "id": "carros", "kind": "transporters", "transporters": {"count":1,"speed":1,"loadTime":-1,"unloadTime":0} }""", null)]
    [InlineData(4, """{ "id": "carros", "kind": "transporters", "transporters": {"count":1,"speed":1,"loadTime":0,"unloadTime":0}, "routing": { "rule": "fixed", "routes": [] } }""", null)]
    [InlineData(4, """{ "id": "carros", "kind": "queue", "queue": {"capacity":null,"discipline":"fifo"}, "transporters": {"count":1,"speed":1,"loadTime":0,"unloadTime":0}, "routing": { "rule": "fixed", "routes": [ { "targetId": "out", "weight": 1 } ] } }""", null)]
    [InlineData(4, null, "nadie")]
    [InlineData(4, null, "out")]
    public async Task Invalid_transporters_are_rejected(int version, string? fleet, string? transporter)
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
        if (version < 4)
        {
            root["nodes"]![0]!["source"]!["arrivalInterval"] = version == 3 ? JsonNode.Parse("""{"type":"constant","value":10}""") : 10;
        }
        if (fleet is not null) root["nodes"]!.AsArray().Insert(1, JsonNode.Parse(fleet));
        if (transporter is not null) root["nodes"]![0]!["routing"]!["transporter"] = transporter;
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(root.ToJsonString()));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream));
        Assert.Contains(error.Error, new[] { ProjectFormatError.InvalidProject, ProjectFormatError.InvalidJson });
    }
}
