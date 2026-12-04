using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class ShiftFormatTests
{
    private static SimulationProject Project(ProcessorDefinition machine) => new("Turnos", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 1, 10), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", machine, RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")), new RunSettings(100),
        new ProjectLayout([new("s", new(2, 2)), new("m", new(12, 2)), new("out", new(22, 2))]));

    private static ShiftDefinition TwoShifts(ShiftEnd end) =>
        new(86400, [new WorkPeriod(6 * 3600, 14 * 3600), new WorkPeriod(14.5 * 3600, 22 * 3600)]) { AtEnd = end };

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
    public async Task Capacity_and_shifts_round_trip()
    {
        var project = Project(new ProcessorDefinition(30) { Capacity = 3, Shifts = TwoShifts(ShiftEnd.Pause) });
        var (json, loaded) = await RoundTrip(project);
        var processor = json["nodes"]![1]!["processor"]!;
        Assert.Equal(3, processor["capacity"]!.GetValue<int>());
        Assert.Equal("""{"cycle":86400,"periods":[{"start":21600,"end":50400},{"start":52200,"end":79200}],"atEnd":"pause"}""",
            processor["shifts"]!.ToJsonString());
        Assert.Equal(((ProcessorNodeDefinition)project.Network.Nodes[1]).Processor, ((ProcessorNodeDefinition)loaded.Network.Nodes[1]).Processor);
    }

    [Fact]
    public async Task Defaults_are_omitted()
    {
        var (json, loaded) = await RoundTrip(Project(new ProcessorDefinition(30) { Shifts = TwoShifts(ShiftEnd.Finish) }));
        var processor = json["nodes"]![1]!["processor"]!.AsObject();
        Assert.False(processor.ContainsKey("capacity"));
        Assert.False(processor["shifts"]!.AsObject().ContainsKey("atEnd"));
        Assert.Equal(ShiftEnd.Finish, ((ProcessorNodeDefinition)loaded.Network.Nodes[1]).Processor.Shifts!.AtEnd);

        (json, _) = await RoundTrip(Project(new ProcessorDefinition(30)));
        Assert.False(json["nodes"]![1]!["processor"]!.AsObject().ContainsKey("shifts"));
    }

    [Theory]
    [InlineData("""{"cycle":100,"periods":[{"start":0,"end":60},{"start":50,"end":80}]}""")] // overlapping
    [InlineData("""{"cycle":100,"periods":[]}""")]
    [InlineData("""{"cycle":0,"periods":[{"start":0,"end":1}]}""")]
    [InlineData("""{"cycle":100,"periods":[{"start":0,"end":60}],"atEnd":"stop"}""")]
    public async Task Invalid_shifts_are_rejected(string shifts)
    {
        var (json, _) = await RoundTrip(Project(new ProcessorDefinition(30)));
        json["nodes"]![1]!["processor"]!["shifts"] = JsonNode.Parse(shifts);
        var error = await Rejected(json);
        Assert.Contains(error.Error, new[] { ProjectFormatError.InvalidProject, ProjectFormatError.InvalidJson });
    }

    [Fact]
    public async Task Several_parts_at_once_cannot_batch()
    {
        var (json, _) = await RoundTrip(Project(new ProcessorDefinition(30) { Batch = new BatchDefinition(2) }));
        json["nodes"]![1]!["processor"]!["capacity"] = 2;
        Assert.Equal(ProjectFormatError.InvalidProject, (await Rejected(json)).Error);
    }

    [Theory]
    [InlineData("capacity", """2""")]
    [InlineData("shifts", """{"cycle":100,"periods":[{"start":0,"end":60}]}""")]
    public async Task Capacity_and_shifts_need_version_4(string field, string value)
    {
        var (json, _) = await RoundTrip(Project(new ProcessorDefinition(30)));
        json["version"] = 3;
        json["nodes"]![1]!["processor"]![field] = JsonNode.Parse(value);
        Assert.Equal($"$.nodes[1].processor.{field}", (await Rejected(json)).JsonPath);
    }
}
