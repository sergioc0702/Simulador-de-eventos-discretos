using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class CalibratedPlanFormatTests
{
    [Fact]
    public async Task Plan_image_annotations_and_views_are_portable_and_use_version_17()
    {
        var codec = new JsonProjectCodec();
        var project = ProjectFixture.Create() with
        {
            Plan = new PlantPlan(new PlanBackground([1, 2, 3], 100, 80, .025),
                [new(new(1, 2), new(3, 4))], [new(new(5, 6), "Recepción")], [new("Entrada", new(7, 8), .8)])
        };
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        stream.Position = 0;
        var restored = (await codec.ReadAsync(stream)).Plan!;
        Assert.Equal(project.Plan!.Background!.Bytes.ToArray(), restored.Background!.Bytes.ToArray());
        Assert.Equal(2.5, restored.Background.WidthMetres);
        Assert.Equal<PlanWall>(project.Plan.Walls, restored.Walls);
        Assert.Equal<PlanLabel>(project.Plan.Labels, restored.Labels);
        Assert.Equal<SavedPlanView>(project.Plan.Views, restored.Views);
        var json = JsonNode.Parse(stream.ToArray())!;
        Assert.Equal(17, (int)json["version"]!);
        json["version"] = 16;
        using var old = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        Assert.Equal("$.plan", (await Assert.ThrowsAsync<ProjectFormatException>(() => codec.ReadAsync(old))).JsonPath);
    }
}
