using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class ContainerFormatTests
{
    [Fact]
    public async Task Processing_stages_and_containers_round_trip_and_require_version_23()
    {
        var pack = new ProcessorDefinition(2)
        {
            Stages = [new("Sellado", new UniformDistribution(2, 4))],
            Assembly = new AssemblyDefinition(2, new PartCount(2, 1), new PartCount(1, 5)) { PackIntoContainer = true }
        };
        var unpack = new ProcessorDefinition(1) { Split = new SplitDefinition(1) { UnpackContainer = true } };
        var project = new SimulationProject("Cajas", new NetworkDefinition(
            new ProcessorNodeDefinition("pack", pack, RoutingDefinition.To("unpack")),
            new ProcessorNodeDefinition("unpack", unpack, RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")), new RunSettings(60));
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        var json = JsonNode.Parse(stream.ToArray())!;
        Assert.Equal(23, (int)json["version"]!);
        stream.Position = 0;
        var read = await codec.ReadAsync(stream);
        Assert.Equal(pack, Assert.IsType<ProcessorNodeDefinition>(read.Network.Nodes[0]).Processor);
        Assert.Equal(unpack, Assert.IsType<ProcessorNodeDefinition>(read.Network.Nodes[1]).Processor);
        json["version"] = 22;
        using var previous = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => codec.ReadAsync(previous));
        Assert.Equal("$.nodes[0].processor.stages", error.JsonPath);
    }
}
