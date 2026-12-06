using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

/// <summary>Version 11: the parametric families, the exponential location and the continuous empirical tables.</summary>
public sealed class FamilyDistributionFormatTests
{
    private static readonly Distribution Gamma = new ParametricDistribution(DistributionFamily.Gamma, 0, 2, 3);

    public static TheoryData<DistributionFamily> Families() => new(Enum.GetValues<DistributionFamily>());

    public static TheoryData<Distribution> NewForms() =>
    [
        new ExponentialDistribution(1.25) { Location = 0.5 },
        new EmpiricalDistribution(new EmpiricalPoint(2, 1), new EmpiricalPoint(5, 3)) { Interpolation = EmpiricalInterpolation.ToNext },
        new EmpiricalDistribution(new EmpiricalPoint(2, 1), new EmpiricalPoint(5, 3)) { Interpolation = EmpiricalInterpolation.FromPrevious }
    ];

    private static SimulationProject Line(Distribution distribution) => new("Familias", new NetworkDefinition(
        new SourceNodeDefinition("s", new SourceDefinition(0, distribution, 10), RoutingDefinition.To("m")),
        new ProcessorNodeDefinition("m", new ProcessorDefinition(distribution), RoutingDefinition.To("out")),
        new SinkNodeDefinition("out")), new RunSettings(100));

    private static async Task<(JsonNode Json, SimulationProject Loaded)> RoundTrip(SimulationProject project)
    {
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        var json = JsonNode.Parse(stream.ToArray())!;
        stream.Position = 0;
        return (json, await codec.ReadAsync(stream));
    }

    [Theory]
    [MemberData(nameof(Families))]
    public async Task Every_family_round_trips_in_version_11(DistributionFamily family)
    {
        var distribution = new ParametricDistribution(family, DistributionFamilies.Example(family));
        var (json, loaded) = await RoundTrip(Line(distribution));
        Assert.Equal(11, (int)json["version"]!);
        Assert.Equal(DistributionFamilies.Info(family).Literal, (string?)json["nodes"]![0]!["source"]!["arrivalInterval"]!["type"]);
        Assert.Equal(distribution, ((SourceNodeDefinition)loaded.Network.Nodes[0]).Source.ArrivalInterval);
        Assert.Equal(distribution, ((ProcessorNodeDefinition)loaded.Network.Nodes[1]).Processor.ProcessingTime);
    }

    [Theory]
    [MemberData(nameof(NewForms))]
    public async Task Location_and_continuous_tables_round_trip_in_version_11(Distribution distribution)
    {
        var (json, loaded) = await RoundTrip(Line(distribution));
        Assert.Equal(11, (int)json["version"]!);
        Assert.Equal(distribution, ((SourceNodeDefinition)loaded.Network.Nodes[0]).Source.ArrivalInterval);
        Assert.Equal(distribution, ((ProcessorNodeDefinition)loaded.Network.Nodes[1]).Processor.ProcessingTime);
    }

    [Fact]
    public async Task Writer_names_every_parameter_in_catalog_order()
    {
        var project = new SimulationProject("Formato", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, new ExponentialDistribution(1.25) { Location = 0.5 }, 1), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(Gamma)
            {
                Setup = new SetupDefinition(new EmpiricalDistribution(new EmpiricalPoint(2, 1), new EmpiricalPoint(5, 3))
                    { Interpolation = EmpiricalInterpolation.ToNext }),
                Breakdowns = new BreakdownDefinition(new ParametricDistribution(DistributionFamily.Binomial, 10, 50),
                    new ParametricDistribution(DistributionFamily.JohnsonBounded, 1, 4, 0.5, 2))
            }, RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")), new RunSettings(1));
        var (json, _) = await RoundTrip(project);
        var machine = json["nodes"]![1]!["processor"]!;
        Assert.Equal("""{"type":"exponential","mean":1.25,"location":0.5}""", json["nodes"]![0]!["source"]!["arrivalInterval"]!.ToJsonString());
        Assert.Equal("""{"type":"gamma","location":0,"scale":2,"shape":3}""", machine["processingTime"]!.ToJsonString());
        Assert.Equal("""{"type":"empirical","points":[{"value":2,"weight":1},{"value":5,"weight":3}],"interpolation":"toNext"}""",
            machine["setup"]!["time"]!.ToJsonString());
        Assert.Equal("""{"type":"binomial","trials":10,"probability":50}""", machine["breakdowns"]!["timeBetweenFailures"]!.ToJsonString());
        Assert.Equal("""{"type":"johnsonBounded","min":1,"max":4,"shape1":0.5,"shape2":2}""", machine["breakdowns"]!["repairTime"]!.ToJsonString());
    }

    [Fact]
    public async Task Old_forms_keep_the_lowest_version()
    {
        var (json, _) = await RoundTrip(Line(new ExponentialDistribution(1.25)));
        Assert.Equal(5, (int)json["version"]!);
        Assert.Equal("""{"type":"exponential","mean":1.25}""", json["nodes"]![0]!["source"]!["arrivalInterval"]!.ToJsonString());
        (json, _) = await RoundTrip(Line(new EmpiricalDistribution(new EmpiricalPoint(2, 1))));
        Assert.Equal(5, (int)json["version"]!);
        Assert.Null(json["nodes"]![0]!["source"]!["arrivalInterval"]!["interpolation"]);
    }

    /// <summary>A new distribution anywhere in the project raises the version, not only in arrivals and machines.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public async Task A_new_distribution_in_any_place_needs_version_11(int place)
    {
        var project = InPlace(place);
        project.Validate();
        var (json, loaded) = await RoundTrip(project);
        Assert.Equal(11, (int)json["version"]!);
        var (again, _) = await RoundTrip(loaded);
        Assert.Equal(json.ToJsonString(), again.ToJsonString());
        Assert.Contains("\"gamma\"", json.ToJsonString());
    }

    private static SimulationProject InPlace(int place)
    {
        Distribution plain = 1;
        var source = new SourceDefinition(0, place == 0 ? Gamma : plain, 10)
        {
            Types = [new TypeShare(1, 1), new TypeShare(2, 1)],
            Attributes = place == 7 ? [new AttributeAssignment("peso", Gamma)] : null
        };
        var processor = new ProcessorDefinition(place == 1 ? Gamma : plain)
        {
            TimesByType = place == 2 ? [new TypeTime(2, Gamma)] : null,
            Breakdowns = place is 3 or 4 ? new BreakdownDefinition(place == 3 ? Gamma : 100, place == 4 ? Gamma : 5) : null,
            Setup = place == 5 ? new SetupDefinition(Gamma) : null
        };
        return new SimulationProject("Lugares", new NetworkDefinition(
            new SourceNodeDefinition("s", source, RoutingDefinition.To("marcar")),
            new AssignNodeDefinition("marcar", new AssignDefinition
            {
                Changes = [new AttributeChange("orden", ChangeOperation.Set, place == 8 ? Gamma : plain)]
            }, RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", processor, RoutingDefinition.To("rack")),
            new StorageNodeDefinition("rack", new StorageDefinition(2, 2, place == 6 ? Gamma : null), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")), new RunSettings(100));
    }

    [Theory]
    [InlineData("""{"type":"gamma","location":0,"scale":2,"shape":3}""", 10, ProjectFormatError.InvalidProject)]
    [InlineData("""{"type":"exponential","mean":1,"location":2}""", 10, ProjectFormatError.InvalidProject)]
    [InlineData("""{"type":"empirical","points":[{"value":1,"weight":1}],"interpolation":"toNext"}""", 10, ProjectFormatError.InvalidProject)]
    [InlineData("""{"type":"gamma","location":0,"scale":2}""", 11, ProjectFormatError.InvalidProject)]
    [InlineData("""{"type":"gamma","location":0,"scale":2,"shape":3,"mean":1}""", 11, ProjectFormatError.InvalidProject)]
    [InlineData("""{"type":"gamma","location":0,"scale":0,"shape":3}""", 11, ProjectFormatError.InvalidProject)]
    [InlineData("""{"type":"logistic","location":-5,"scale":1}""", 11, ProjectFormatError.InvalidProject)]
    [InlineData("""{"type":"poisson","mean":-1}""", 11, ProjectFormatError.InvalidProject)]
    [InlineData("""{"type":"gamma","location":0,"scale":2,"shape":"3"}""", 11, ProjectFormatError.InvalidJson)]
    [InlineData("""{"type":"gamma","location":0,"scale":2,"shape":3,"shape":4}""", 11, ProjectFormatError.InvalidJson)]
    [InlineData("""{"type":"Gamma","location":0,"scale":2,"shape":3}""", 11, ProjectFormatError.InvalidJson)]
    [InlineData("""{"type":"zeta","mean":1}""", 11, ProjectFormatError.InvalidJson)]
    [InlineData("""{"type":"gamma","location":0,"scale":2,"shape":3,"rate":1}""", 11, ProjectFormatError.InvalidJson)]
    [InlineData("""{"type":"uniform","min":1,"max":2,"location":1}""", 11, ProjectFormatError.InvalidProject)]
    [InlineData("""{"type":"exponential","mean":1,"location":-1}""", 11, ProjectFormatError.InvalidProject)]
    [InlineData("""{"type":"uniform","min":1,"max":2,"interpolation":"toNext"}""", 11, ProjectFormatError.InvalidProject)]
    [InlineData("""{"type":"empirical","points":[{"value":1,"weight":1}],"interpolation":"none"}""", 11, ProjectFormatError.InvalidJson)]
    [InlineData("""{"type":"empirical","points":[{"value":1,"weight":1}],"interpolation":2}""", 11, ProjectFormatError.InvalidJson)]
    [InlineData("""{"type":"empirical","points":[{"value":5,"weight":1},{"value":1,"weight":1}],"interpolation":"fromPrevious"}""", 11, ProjectFormatError.InvalidProject)]
    [InlineData("""{"kind":"gamma","location":0,"scale":2,"shape":3}""", 11, ProjectFormatError.InvalidJson)]
    public async Task Invalid_version_11_distributions_are_rejected(string interval, int version, ProjectFormatError expected)
    {
        var root = JsonNode.Parse(ProjectFixture.Json)!;
        root["version"] = version;
        root["layout"] = new JsonArray();
        root["nodes"]![0]!["source"]!["arrivalInterval"] = JsonNode.Parse(interval);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(root.ToJsonString()));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(stream));
        Assert.Equal(expected, error.Error);
        if (version == 10) Assert.Contains("versión 11", error.Message);
    }

    [Fact]
    public async Task Version_11_document_written_by_hand_loads()
    {
        var root = JsonNode.Parse(ProjectFixture.Json)!;
        root["version"] = 11;
        root["layout"] = new JsonArray();
        root["nodes"]![0]!["source"]!["arrivalInterval"] = JsonNode.Parse("""{"shape":3,"type":"gamma","scale":2,"location":0.5}""");
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(root.ToJsonString()));
        var loaded = await new JsonProjectCodec().ReadAsync(stream);
        Assert.Equal(new ParametricDistribution(DistributionFamily.Gamma, 0.5, 2, 3),
            ((SourceNodeDefinition)loaded.Network.Nodes[0]).Source.ArrivalInterval);
    }
}
