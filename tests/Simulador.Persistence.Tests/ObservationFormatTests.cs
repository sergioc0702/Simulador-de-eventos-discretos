using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class ObservationFormatTests
{
    [Fact]
    public async Task RoundTripsFreeValuesMilestonesMeasuresAndNewParameterFields()
    {
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, Project());
        var json = JsonNode.Parse(stream.ToArray())!;
        Assert.Equal(10, (int)json["version"]!);
        Assert.Equal("precio", (string?)json["globals"]![0]!["name"]);
        Assert.Equal(-2.5, (double)json["globals"]![0]!["value"]!);
        Assert.Equal("cola", (string?)json["milestones"]![0]!["from"]);
        Assert.Equal("salida", (string?)json["milestones"]![0]!["to"]);
        Assert.Equal("minimize", (string?)json["measures"]![0]!["goal"]);
        Assert.Null(json["measures"]![1]!["goal"]);
        Assert.Equal(["machineCapacity", "queueCapacity", "arrivalMean", "value"],
            json["parameters"]!.AsArray().Select(parameter => (string?)parameter!["field"]));
        stream.Position = 0;

        var restored = await codec.ReadAsync(stream);
        var original = Project();
        Assert.Equal(original.Network.Globals, restored.Network.Globals);
        Assert.Equal(original.Network.Milestones, restored.Network.Milestones);
        Assert.Equal(original.Measures, restored.Measures);
        Assert.Equal(original.Parameters, restored.Parameters);
    }

    [Fact]
    public async Task EachSectionAloneNeedsVersion10()
    {
        var codec = new JsonProjectCodec();
        var line = Project() with { Parameters = [], Measures = [] };
        foreach (var project in new[]
        {
            line with { Network = line.Network.WithGlobals([]) },
            line with { Network = line.Network.WithGlobals([]).WithMilestones([]), Parameters = [new ModelParameter("puestos", "maquina", ModelParameterField.MachineCapacity)] },
            line with { Network = line.Network.WithMilestones([]).WithGlobals([]), Measures = [new ProjectMeasure("produccion", "terminadas")] }
        })
        {
            using var stream = new MemoryStream();
            await codec.WriteAsync(stream, project);
            Assert.Equal(10, (int)JsonNode.Parse(stream.ToArray())!["version"]!);
        }
    }

    [Theory]
    [InlineData("globals")]
    [InlineData("milestones")]
    [InlineData("measures")]
    [InlineData("field")]
    public async Task OlderVersionsCannotCarryThem(string section)
    {
        var json = await Written();
        json["version"] = 9;
        foreach (var name in new[] { "globals", "milestones", "measures" })
            if (name != section) json.AsObject().Remove(name);
        if (section != "field") json.AsObject().Remove("parameters");
        else
        {
            json.AsObject().Remove("globals");
            json["parameters"] = new JsonArray(new JsonObject { ["name"] = "puestos", ["nodeId"] = "maquina", ["field"] = "machineCapacity" });
        }
        using var old = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(old));
        Assert.Contains("versión 10", error.Message);
    }

    [Theory]
    [InlineData("goal-none")]
    [InlineData("unknown-member")]
    [InlineData("null-milestone")]
    [InlineData("missing-element")]
    [InlineData("bad-measure")]
    public async Task RejectsInvalidWireObjects(string mutation)
    {
        var json = await Written();
        switch (mutation)
        {
            case "goal-none": json["measures"]![1]!["goal"] = "none"; break;
            case "unknown-member": json["milestones"]![0]!["extra"] = 1; break;
            case "null-milestone": json["milestones"]![0] = null; break;
            case "missing-element": json["milestones"]![0]!["to"] = "nada"; break;
            case "bad-measure": json["measures"]![0]!["expression"] = "hito(otro)"; break;
        }
        using var bad = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        await Assert.ThrowsAsync<ProjectFormatException>(() => new JsonProjectCodec().ReadAsync(bad));
    }

    private static async Task<JsonNode> Written()
    {
        using var stream = new MemoryStream();
        await new JsonProjectCodec().WriteAsync(stream, Project());
        return JsonNode.Parse(stream.ToArray())!;
    }

    private static SimulationProject Project() => new("Observada", new NetworkDefinition(
        new SourceNodeDefinition("entrada", new SourceDefinition(0, new ExponentialDistribution(10), 20), RoutingDefinition.To("cola")),
        new QueueNodeDefinition("cola", new QueueDefinition(8), RoutingDefinition.To("maquina")),
        new ProcessorNodeDefinition("maquina", new ProcessorDefinition(4), RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida"))
    {
        Globals = [new GlobalValue("precio", -2.5)],
        Milestones = [new MilestoneDefinition("proceso", "cola", "salida"), new MilestoneDefinition("total", "entrada", "salida")]
    }, new RunSettings(600))
    {
        Parameters =
        [
            new ModelParameter("puestos", "maquina", ModelParameterField.MachineCapacity) { Group = "Máquina" },
            new ModelParameter("hueco", "cola", ModelParameterField.QueueCapacity),
            new ModelParameter("llegadas", "entrada", ModelParameterField.ArrivalMean),
            ModelParameter.Free("precio")
        ],
        Measures =
        [
            new ProjectMeasure("ciclo", "hito(proceso)", MeasureGoal.Minimize),
            new ProjectMeasure("ingreso", "terminadas * parametro.precio")
        ]
    };
}
