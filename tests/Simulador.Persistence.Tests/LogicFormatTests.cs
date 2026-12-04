using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class LogicFormatTests
{
    // Every logic block once: orders and pieces meet at «juntar»; a card limits the parts in the machine.
    private static SimulationProject Project() => new("Lógica", new NetworkDefinition(
            new SourceNodeDefinition("pedidos", new SourceDefinition(0, 2, 10), RoutingDefinition.To("marcar")),
            new SourceNodeDefinition("piezas", new SourceDefinition(0, 2, 10), RoutingDefinition.To("juntar")),
            new AssignNodeDefinition("marcar", new AssignDefinition
            {
                Changes = [new AttributeChange("orden", ChangeOperation.Add, 1), new AttributeChange("peso", ChangeOperation.Set, new UniformDistribution(1, 2)) { Type = 2 }],
                NewType = 3
            }, RoutingDefinition.To("juntar")),
            new SynchronizeNodeDefinition("juntar", new SynchronizeDefinition("orden"), RoutingDefinition.To("puerta")),
            new WaitNodeDefinition("puerta", new WaitDefinition(WaitRule.UntilBelow, 3, "maquina", 20), RoutingDefinition.To("tomar")),
            new AcquireNodeDefinition("tomar", new AcquireDefinition("tarjetas", 2, 5), RoutingDefinition.To("maquina")),
            new ProcessorNodeDefinition("maquina", new ProcessorDefinition(1), RoutingDefinition.To("soltar")),
            new ReleaseNodeDefinition("soltar", new ReleaseDefinition("tarjetas"), RoutingDefinition.To("lote")),
            new WaitNodeDefinition("lote", new WaitDefinition(WaitRule.Batch, 4), RoutingDefinition.To("salida")),
            new ResourceNodeDefinition("tarjetas", new ResourceDefinition(3)),
            new SinkNodeDefinition("salida")), new RunSettings(100),
        new ProjectLayout([new("pedidos", new(2, 2)), new("salida", new(30, 2))]));

    private static async Task<(JsonNode Json, SimulationProject Loaded)> RoundTrip(SimulationProject project)
    {
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        var json = JsonNode.Parse(stream.ToArray())!;
        stream.Position = 0;
        return (json, await codec.ReadAsync(stream));
    }

    /// <summary>What can be compared by value: each node's settings and its route targets.</summary>
    private static IEnumerable<object?> Settings(SimulationProject project) => project.Network.Nodes.Select(node => (object?)(node switch
    {
        AssignNodeDefinition assign => assign.Assign,
        WaitNodeDefinition wait => wait.Wait,
        ResourceNodeDefinition resource => resource.Resource,
        AcquireNodeDefinition acquire => acquire.Acquire,
        ReleaseNodeDefinition release => release.Release,
        SynchronizeNodeDefinition synchronize => synchronize.Synchronize,
        _ => node.Id
    })).Concat(project.Network.Nodes.SelectMany(node => node.Routing.Routes.Select(route => (object?)route)));

    private static async Task<ProjectFormatException> Rejected(JsonNode json)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        return await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream));
    }

    [Fact]
    public async Task Every_block_round_trips_in_version_5()
    {
        var project = Project();
        var (json, loaded) = await RoundTrip(project);
        Assert.Equal(5, json["version"]!.GetValue<int>());
        Assert.Equal(Settings(project), Settings(loaded));
        var nodes = json["nodes"]!.AsArray();
        Assert.Equal(["source", "source", "assign", "synchronize", "wait", "acquire", "processor", "release", "wait", "resource", "sink"],
            nodes.Select(node => node!["kind"]!.GetValue<string>()));
        Assert.Equal("""{"changes":[{"name":"orden","operation":"add","value":{"type":"constant","value":1}},{"name":"peso","operation":"set","type":2,"value":{"type":"uniform","min":1,"max":2}}],"newType":3}""",
            nodes[2]!["assign"]!.ToJsonString());
        Assert.Equal("""{"matchAttribute":"orden"}""", nodes[3]!["synchronize"]!.ToJsonString());
        Assert.Equal("""{"rule":"untilBelow","count":3,"watched":"maquina","capacity":20}""", nodes[4]!["wait"]!.ToJsonString());
        Assert.Equal("""{"resource":"tarjetas","units":2,"capacity":5}""", nodes[5]!["acquire"]!.ToJsonString());
        Assert.Equal("""{"resource":"tarjetas"}""", nodes[7]!["release"]!.ToJsonString());
        Assert.Equal("""{"rule":"batch","count":4}""", nodes[8]!["wait"]!.ToJsonString());
        Assert.Equal("""{"count":3}""", nodes[9]!["resource"]!.ToJsonString());
        Assert.Null(nodes[9]!["routing"]);
    }

    [Fact]
    public async Task A_block_without_settings_keeps_an_empty_object()
    {
        var project = new SimulationProject("Vacío", new NetworkDefinition(
            new SourceNodeDefinition("a", new SourceDefinition(0, 1, 1), RoutingDefinition.To("decidir")),
            new SourceNodeDefinition("b", new SourceDefinition(0, 1, 1), RoutingDefinition.To("juntar")),
            new AssignNodeDefinition("decidir", new AssignDefinition(), RoutingDefinition.To("juntar")),
            new SynchronizeNodeDefinition("juntar", new SynchronizeDefinition(), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")), new RunSettings(10), new ProjectLayout([]));
        var (json, loaded) = await RoundTrip(project);
        Assert.Equal("{}", json["nodes"]![2]!["assign"]!.ToJsonString());
        Assert.Equal("{}", json["nodes"]![3]!["synchronize"]!.ToJsonString());
        Assert.Equal(Settings(project), Settings(loaded));
    }

    [Fact]
    public async Task Block_settings_belong_to_their_kind()
    {
        var (json, _) = await RoundTrip(Project());
        json["nodes"]![6]!["wait"] = JsonNode.Parse("""{"rule":"batch","count":2}""");
        Assert.Equal("$.nodes[6]", (await Rejected(json)).JsonPath);

        (json, _) = await RoundTrip(Project());
        json["nodes"]![5]!.AsObject().Remove("acquire");
        Assert.Equal("$.nodes[5]", (await Rejected(json)).JsonPath);

        (json, _) = await RoundTrip(Project());
        json["nodes"]![9]!["routing"] = JsonNode.Parse("""{"rule":"fixed","routes":[{"targetId":"salida","weight":1}]}""");
        Assert.Equal("$.nodes[9]", (await Rejected(json)).JsonPath);
    }

    [Fact]
    public async Task A_file_of_version_4_cannot_have_logic_blocks()
    {
        var (json, _) = await RoundTrip(Project());
        json["version"] = 4;
        var error = await Rejected(json);
        Assert.Equal("$.nodes[2].kind", error.JsonPath);
        Assert.Contains("versión 5", error.Message);
    }

    [Fact]
    public async Task Invalid_blocks_are_rejected_with_the_reason()
    {
        var (json, _) = await RoundTrip(Project());
        json["nodes"]![5]!["acquire"]!["units"] = 4;
        Assert.Equal(ProjectFormatError.InvalidProject, (await Rejected(json)).Error);

        (json, _) = await RoundTrip(Project());
        json["nodes"]![4]!["wait"]!["rule"] = "nunca";
        Assert.Equal(ProjectFormatError.InvalidJson, (await Rejected(json)).Error);

        (json, _) = await RoundTrip(Project());
        json["nodes"]![2]!["assign"]!["changes"]![0]!["operation"] = "multiply";
        Assert.Equal(ProjectFormatError.InvalidJson, (await Rejected(json)).Error);
    }
}
