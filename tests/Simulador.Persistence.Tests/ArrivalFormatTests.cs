using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class ArrivalFormatTests
{
    private static SimulationProject Project(SourceDefinition source) => new("Llegadas", new NetworkDefinition(
            new SourceNodeDefinition("s", source, RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")), new RunSettings(100),
        new ProjectLayout([new("s", new(2, 2)), new("out", new(12, 2))]));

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

    private static SourceDefinition Loaded(SimulationProject project) => ((SourceNodeDefinition)project.Network.Nodes[0]).Source;

    [Fact]
    public async Task A_schedule_round_trips()
    {
        var source = new SourceDefinition(0, new ExponentialDistribution(60), 500)
        {
            Schedule = new ShiftDefinition(86400, [new WorkPeriod(28800, 43200), new WorkPeriod(46800, 61200)])
        };
        var (json, loaded) = await RoundTrip(Project(source));
        Assert.Equal("""{"cycle":86400,"periods":[{"start":28800,"end":43200},{"start":46800,"end":61200}]}""",
            json["nodes"]![0]!["source"]!["schedule"]!.ToJsonString());
        Assert.False(json["nodes"]![0]!["source"]!.AsObject().ContainsKey("table"));
        Assert.Equal(source, Loaded(loaded));
    }

    [Fact]
    public async Task A_table_round_trips_with_optional_types_and_cycle()
    {
        var source = new SourceDefinition(0, 1, 1000)
        {
            Table = new ArrivalTable([new ArrivalRow(21600, 20), new ArrivalRow(36000, 15, 2)]) { Cycle = 86400 }
        };
        var (json, loaded) = await RoundTrip(Project(source));
        Assert.Equal("""{"rows":[{"time":21600,"quantity":20},{"time":36000,"quantity":15,"type":2}],"cycle":86400}""",
            json["nodes"]![0]!["source"]!["table"]!.ToJsonString());
        Assert.Equal(source, Loaded(loaded));

        (json, loaded) = await RoundTrip(Project(source with { Table = new ArrivalTable([new ArrivalRow(5, 1)]) }));
        Assert.False(json["nodes"]![0]!["source"]!["table"]!.AsObject().ContainsKey("cycle"));
        Assert.Null(Loaded(loaded).Table!.Cycle);
        Assert.False(json["nodes"]![0]!["source"]!.AsObject().ContainsKey("schedule"));
    }

    [Theory]
    [InlineData("table", """{"rows":[]}""")]
    [InlineData("table", """{"rows":[{"time":20,"quantity":1},{"time":10,"quantity":1}]}""")]
    [InlineData("table", """{"rows":[{"time":0,"quantity":0}]}""")]
    [InlineData("table", """{"rows":[{"time":100,"quantity":1}],"cycle":100}""")]
    [InlineData("table", """{"rows":[null]}""")]
    [InlineData("schedule", """{"cycle":100,"periods":[{"start":0,"end":50}],"atEnd":"pause"}""")]
    [InlineData("schedule", """{"cycle":100,"periods":[{"start":60,"end":50}]}""")]
    public async Task Invalid_schedules_and_tables_are_rejected(string field, string value)
    {
        var (json, _) = await RoundTrip(Project(new SourceDefinition(0, 1, 10)));
        json["nodes"]![0]!["source"]![field] = JsonNode.Parse(value);
        Assert.Contains((await Rejected(json)).Error, new[] { ProjectFormatError.InvalidProject, ProjectFormatError.InvalidJson });
    }

    [Fact]
    public async Task A_schedule_and_a_table_together_are_rejected()
    {
        var (json, _) = await RoundTrip(Project(new SourceDefinition(0, 1, 10)));
        json["nodes"]![0]!["source"]!["schedule"] = JsonNode.Parse("""{"cycle":100,"periods":[{"start":0,"end":50}]}""");
        json["nodes"]![0]!["source"]!["table"] = JsonNode.Parse("""{"rows":[{"time":0,"quantity":1}]}""");
        Assert.Equal(ProjectFormatError.InvalidProject, (await Rejected(json)).Error);
    }

    [Theory]
    [InlineData("schedule", """{"cycle":100,"periods":[{"start":0,"end":50}]}""")]
    [InlineData("table", """{"rows":[{"time":0,"quantity":1}]}""")]
    public async Task Schedules_and_tables_need_version_4(string field, string value)
    {
        var (json, _) = await RoundTrip(Project(new SourceDefinition(0, 1, 10)));
        json["version"] = 3;
        json["nodes"]![0]!["source"]![field] = JsonNode.Parse(value);
        var error = await Rejected(json);
        Assert.Equal($"$.nodes[0].source.{field}", error.JsonPath);
        Assert.Contains("tablas de llegadas", error.Message);
    }
}
