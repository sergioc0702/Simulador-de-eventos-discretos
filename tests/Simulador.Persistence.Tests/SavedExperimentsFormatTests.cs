using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Application.Execution;
using Simulador.Infrastructure.Projects;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class SavedExperimentsFormatTests
{
    [Fact]
    public async Task A_saved_design_runs_identically_after_the_active_project_changes_and_reopens()
    {
        var project = ProjectFixture.Create() with { Run = new RunSettings(200, int.MaxValue) { WarmUp = 5, Replications = 3 } };
        var design = new SavedExperiment("Turno A", project);
        var initial = design.WithResult((await new ProjectRunner().RunAsync(design.Design)).Experiment!);
        var changed = project with { Run = new RunSettings(30, 99), Experiments = [initial] };

        var document = await Write(changed);
        Assert.Equal(14, (int)document["version"]!);
        Assert.Null(document["experiments"]![0]!["design"]!["experiments"]);
        var recovered = await Read(document);
        Assert.Equal(30, recovered.Run.Horizon);
        var saved = Assert.Single(recovered.Experiments);
        Assert.Equal(project.Run, saved.Design.Run);
        Assert.Equal(new[] { int.MaxValue, int.MinValue, int.MinValue + 1 }, saved.Results.Select(row => row.Seed));
        var repeated = saved.WithResult((await new ProjectRunner().RunAsync(saved.Design)).Experiment!);
        Assert.Equal(initial.Results.Select(MainValues), repeated.Results.Select(MainValues));
        Assert.Equal(initial.Results.Select(MainValues), saved.Results.Select(MainValues));
    }

    [Fact]
    public async Task Missing_indicators_round_trip_and_old_versions_reject_the_catalog()
    {
        var project = ProjectFixture.Create() with
        {
            Run = new RunSettings(0),
            Measures = [new ProjectMeasure("permanencia", "permanencia_media")]
        };
        var design = new SavedExperiment("Sin salidas", project);
        var result = design.WithResult((await new ProjectRunner().RunAsync(design.Design)).Experiment!);
        var document = await Write(project with { Experiments = [result] });
        var saved = Assert.Single((await Read(document)).Experiments);
        var row = Assert.Single(saved.Results);
        Assert.Null(row.MeanTimeInSystem);
        Assert.Null(row.Measures["permanencia"]);
        document["version"] = 13;
        Assert.Equal("$.experiments", (await Assert.ThrowsAsync<ProjectFormatException>(() => Read(document))).JsonPath);
        document["version"] = 14;
        document["experiments"]![0]!["design"]!["experiments"] = new JsonArray();
        Assert.Equal("$.experiments[0].design.experiments",
            (await Assert.ThrowsAsync<ProjectFormatException>(() => Read(document))).JsonPath);
    }

    [Fact]
    public void Catalog_changes_are_undoable_and_names_are_unique()
    {
        var editor = new EditorDocument(ProjectFixture.Create());
        var saved = new SavedExperiment(" Turno ", editor.Current);
        editor.SaveExperiment(null, saved);
        Assert.Throws<ArgumentException>(() => editor.SaveExperiment(null, new SavedExperiment("turno", editor.Current)));
        editor.DeleteExperiment("TURNO");
        Assert.Empty(editor.Current.Experiments);
        editor.Undo();
        Assert.Same(saved, Assert.Single(editor.Current.Experiments));
        editor.Undo();
        Assert.Empty(editor.Current.Experiments);
        editor.Redo();
        Assert.Same(saved, Assert.Single(editor.Current.Experiments));
    }

    private static object MainValues(SavedReplication row) =>
        (row.Number, row.Seed, row.Completed, row.MeanWorkInProcess, row.MeanWaitingTime, row.MeanTimeInSystem);

    private static async Task<JsonNode> Write(SimulationProject project)
    {
        using var stream = new MemoryStream();
        await new JsonProjectCodec().WriteAsync(stream, project);
        return JsonNode.Parse(stream.ToArray())!;
    }

    private static async Task<SimulationProject> Read(JsonNode document)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(document.ToJsonString()));
        return await new JsonProjectCodec().ReadAsync(stream);
    }
}
