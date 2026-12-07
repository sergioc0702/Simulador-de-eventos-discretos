using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class ProcessFlowFormatTests
{
    private static readonly JsonProjectCodec Codec = new();

    private static async Task<JsonNode> Write(SimulationProject project)
    {
        using var output = new MemoryStream();
        await Codec.WriteAsync(output, project);
        return JsonNode.Parse(output.ToArray())!;
    }

    private static async Task<SimulationProject> Read(JsonNode json)
    {
        using var input = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        return await Codec.ReadAsync(input);
    }

    [Fact]
    public async Task Global_table_and_token_flow_share_a_version_16_project()
    {
        var editor = new Simulador.Application.Editing.EditorDocument(ProjectFixture.Create());
        editor.SetTables([new GlobalTable("horario", [[0, 2], [5, 4]])]);
        editor.SetSourceTable("entrada", "horario");
        editor.SetProcessFlows([new("Turno", 0, [new ProcessDelay(2)])]);
        var json = await Write(editor.Current);
        Assert.Equal(16, (int)json["version"]!);
        var restored = await Read(json);
        Assert.Equal(4, restored.Network.FindTable("horario").Read(2, 2));
        Assert.Equal("horario", Assert.IsType<SourceNodeDefinition>(restored.Network.Nodes[0]).Source.TableName);
        Assert.Equal(new ProcessDelay(2), Assert.Single(Assert.Single(restored.ProcessFlows).Activities));
        json["version"] = 15;
        Assert.Equal("$.processFlows", (await Assert.ThrowsAsync<ProjectFormatException>(() => Read(json))).JsonPath);
    }

    [Fact]
    public async Task The_reopened_project_runs_a_token_through_the_normal_run_factory()
    {
        var project = new SimulationProject("Molde", new NetworkDefinition(new ResourceNodeDefinition("R", new(1))), new RunSettings(3))
        {
            ProcessFlows = [new("Turno", 0, [new CallProcess("Tomar"), new ProcessDelay(5), new ReturnResource("R")]),
                new("Tomar", null, [new TakeResource("R", 1)])]
        };
        var recovered = await Read(await Write(project));
        var result = await new ProjectRunner().RunAsync(recovered);
        Assert.Equal(ExecutionStatus.Completed, result.Status);
        Assert.Equal(0, result.Snapshot.CreatedCount);
        Assert.Equal(1, Assert.Single(result.Snapshot.Nodes).Content);
        var end = await new ProjectRunner().RunAsync(recovered with { Run = new(6) });
        Assert.Equal(0, Assert.Single(end.Snapshot.Nodes).Content);
        Assert.Equal(5, Assert.Single(end.Snapshot.Nodes).BusyTime, 8);
    }

    [Fact]
    public async Task Invalid_activity_fields_are_reported_at_the_card()
    {
        var json = await Write(ProjectFixture.Create());
        json["version"] = 16;
        json["processFlows"] = JsonNode.Parse("""[{"name":"Turno","startAt":0,"activities":[{"kind":"delay","seconds":2,"units":1}]}]""");
        Assert.Equal("$.processFlows[0].activities[0]", (await Assert.ThrowsAsync<ProjectFormatException>(() => Read(json))).JsonPath);
    }

    [Fact]
    public async Task Token_flows_round_trip_only_in_version_16()
    {
        var json = await Write(ProjectFixture.Create());
        Assert.Null(json["processFlows"]);
        json["processFlows"] = JsonNode.Parse("""[{"name":"Turno","startAt":0,"activities":[{"kind":"call","target":"Pausa"}]},{"name":"Pausa","activities":[{"kind":"delay","seconds":4}]}]""");
        json["version"] = 16;
        var written = await Write(await Read(json));
        Assert.Equal(16, (int)written["version"]!);
        Assert.True(JsonNode.DeepEquals(json["processFlows"], written["processFlows"]));
        json["version"] = 14;
        Assert.Equal("$.processFlows", (await Assert.ThrowsAsync<ProjectFormatException>(() => Read(json))).JsonPath);
    }
}
