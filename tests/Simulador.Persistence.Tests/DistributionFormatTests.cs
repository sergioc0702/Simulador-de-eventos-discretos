using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class DistributionFormatTests
{
    public static TheoryData<Distribution> AllKinds() =>
    [
        new ConstantDistribution(2.5),
        new UniformDistribution(1, 3),
        new ExponentialDistribution(1.25),
        new TriangularDistribution(1, 2, 6),
        new NormalDistribution(4, 0.5),
        new EmpiricalDistribution(new EmpiricalPoint(2, 1), new EmpiricalPoint(5, 3))
    ];

    [Theory]
    [MemberData(nameof(AllKinds))]
    public async Task Every_distribution_round_trips_in_the_current_version(Distribution distribution)
    {
        var project = new SimulationProject("Variabilidad", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, distribution, 10), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(distribution), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")), new RunSettings(100));
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        var json = Encoding.UTF8.GetString(stream.ToArray());
        Assert.Contains("\"version\": 5", json);
        stream.Position = 0;
        var loaded = await codec.ReadAsync(stream);
        Assert.Equal(distribution, ((SourceNodeDefinition)loaded.Network.Nodes[0]).Source.ArrivalInterval);
        Assert.Equal(distribution, ((ProcessorNodeDefinition)loaded.Network.Nodes[1]).Processor.ProcessingTime);
    }

    [Fact]
    public async Task Writer_uses_readable_type_literals_and_parameter_names()
    {
        var project = new SimulationProject("Formato", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, new ExponentialDistribution(1.25), 1), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(new TriangularDistribution(1, 2, 6)), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")), new RunSettings(1));
        using var stream = new MemoryStream();
        await new JsonProjectCodec().WriteAsync(stream, project);
        var root = JsonNode.Parse(stream.ToArray())!;
        Assert.Equal("""{"type":"exponential","mean":1.25}""", root["nodes"]![0]!["source"]!["arrivalInterval"]!.ToJsonString());
        Assert.Equal("""{"type":"triangular","min":1,"mode":2,"max":6}""", root["nodes"]![1]!["processor"]!["processingTime"]!.ToJsonString());
    }

    [Fact]
    public async Task Version_one_numbers_still_load_as_constants()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(ProjectFixture.Json));
        var loaded = await new JsonProjectCodec().ReadAsync(stream);
        Assert.Equal(new ConstantDistribution(10), ((SourceNodeDefinition)loaded.Network.Nodes[0]).Source.ArrivalInterval);
    }

    [Theory]
    [InlineData("""{"type":"constant","value":1}""", 2, ProjectFormatError.InvalidProject)]
    [InlineData("1", 3, ProjectFormatError.InvalidProject)]
    [InlineData("""{"type":"zeta","mean":1}""", 3, ProjectFormatError.InvalidJson)]
    [InlineData("""{"type":"gamma","location":0,"scale":1,"shape":2}""", 3, ProjectFormatError.InvalidProject)]
    [InlineData("""{"type":"uniform","min":1}""", 3, ProjectFormatError.InvalidProject)]
    [InlineData("""{"type":"constant","value":1,"mean":2}""", 3, ProjectFormatError.InvalidProject)]
    [InlineData("""{"type":"constant","value":1,"surprise":2}""", 3, ProjectFormatError.InvalidJson)]
    [InlineData("""{"type":"constant","value":1,"value":2}""", 3, ProjectFormatError.InvalidJson)]
    [InlineData("""{"type":"constant","value":null}""", 3, ProjectFormatError.InvalidJson)]
    [InlineData("""{"type":"constant","value":"1"}""", 3, ProjectFormatError.InvalidJson)]
    [InlineData("""{"value":1}""", 3, ProjectFormatError.InvalidProject)]
    [InlineData("""{"type":"Constant","value":1}""", 3, ProjectFormatError.InvalidJson)]
    [InlineData("""{"type":"uniform","min":5,"max":1}""", 3, ProjectFormatError.InvalidProject)]
    [InlineData("""{"type":"exponential","mean":0}""", 3, ProjectFormatError.InvalidProject)]
    [InlineData("""{"type":"empirical","points":[]}""", 3, ProjectFormatError.InvalidProject)]
    [InlineData("""{"type":"empirical","points":[{"value":1}]}""", 3, ProjectFormatError.InvalidJson)]
    [InlineData("""{"type":"empirical","points":[{"value":1,"weight":1,"extra":0}]}""", 3, ProjectFormatError.InvalidJson)]
    [InlineData("""{"type":"empirical","points":[null]}""", 3, ProjectFormatError.InvalidJson)]
    [InlineData("""{"type":"empirical","points":{"value":1,"weight":1}}""", 3, ProjectFormatError.InvalidJson)]
    [InlineData("[1]", 3, ProjectFormatError.InvalidJson)]
    [InlineData("null", 3, ProjectFormatError.InvalidJson)]
    public async Task Invalid_distribution_documents_are_rejected(string interval, int version, ProjectFormatError expected)
    {
        var root = JsonNode.Parse(ProjectFixture.Json)!;
        root["version"] = version;
        root["layout"] = new JsonArray();
        root["nodes"]![0]!["source"]!["arrivalInterval"] = JsonNode.Parse(interval);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(root.ToJsonString()));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream));
        Assert.Equal(expected, error.Error);
        Assert.False(string.IsNullOrWhiteSpace(error.Message));
    }

    [Fact]
    public async Task Valid_version_three_document_with_every_kind_loads()
    {
        var root = JsonNode.Parse(ProjectFixture.Json)!;
        root["version"] = 3;
        root["layout"] = new JsonArray();
        root["nodes"]![0]!["source"]!["arrivalInterval"] = JsonNode.Parse(
            """{"points":[{"weight":1,"value":2},{"value":5,"weight":3}],"type":"empirical"}""");
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(root.ToJsonString()));
        var loaded = await new JsonProjectCodec().ReadAsync(stream);
        Assert.Equal(new EmpiricalDistribution(new EmpiricalPoint(2, 1), new EmpiricalPoint(5, 3)),
            ((SourceNodeDefinition)loaded.Network.Nodes[0]).Source.ArrivalInterval);
    }
}
