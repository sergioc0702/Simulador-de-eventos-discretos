using Simulador.Application.Editing;
using Simulador.Application.Execution;
using Simulador.Model;
using Simulador.Model.Expressions;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class ProjectMeasureTests
{
    [Fact]
    public async Task MeasuresReadWhatTheReplicationMeasured()
    {
        var result = await new ProjectRunner().RunAsync(Line() with
        {
            Measures =
            [
                new ProjectMeasure("produccion", "terminadas", MeasureGoal.Maximize),
                new ProjectMeasure("carga", "utilizacion(maquina) * 100"),
                new ProjectMeasure("ciclo", "hito(proceso) + parametro.extra", MeasureGoal.Minimize),
                new ProjectMeasure("ratio", "salidas(maquina) / salidas(entrada)"),
                new ProjectMeasure("por_hora", "salidas_hora / 3600 * tiempo"),
                new ProjectMeasure("contador", "maquina.contador"),
                new ProjectMeasure("cola_media", "si(contenido(cola) < 1; 7; 8)"),
                new ProjectMeasure("nada", "espera_media / 0")
            ]
        });

        var summary = result.Experiment!.Summary.Measures;
        Assert.Equal(["produccion", "carga", "ciclo", "ratio", "por_hora", "contador", "cola_media", "nada"], summary.Select(measure => measure.Name));
        Assert.Equal(20, summary[0].Value.Mean, 9);
        Assert.Equal(MeasureGoal.Maximize, summary[0].Goal);
        Assert.Equal(40, summary[1].Value.Mean, 9);
        Assert.Equal(5, summary[2].Value.Mean, 9);
        Assert.Equal(1, summary[3].Value.Mean, 9);
        Assert.Equal(20, summary[4].Value.Mean, 9);
        Assert.Equal(20, summary[5].Value.Mean, 9);
        Assert.Equal(7, summary[6].Value.Mean, 9);
        Assert.Equal(0, summary[7].Value.Samples);
        Assert.True(double.IsNaN(summary[7].Value.Mean));
        var window = Assert.Single(result.Experiment.Replications).Window;
        Assert.True(double.IsNaN(window.Measures[7].Value));
    }

    [Fact]
    public async Task MeasuresAndMilestonesOnlyCoverWhatFollowsTheWarmUp()
    {
        var project = Line() with
        {
            Run = new RunSettings(200) { WarmUp = 100, Replications = 3 },
            Measures = [new ProjectMeasure("produccion", "terminadas")]
        };
        var summary = (await new ProjectRunner().RunAsync(project)).Experiment!.Summary;
        Assert.Equal(10, summary.Measures[0].Value.Mean, 9);
        Assert.Equal(0, summary.Measures[0].Value.HalfWidth, 9);
        var milestone = Assert.Single(summary.Milestones);
        Assert.Equal("proceso", milestone.Name);
        Assert.Equal(10, milestone.Count.Mean, 9);
        Assert.Equal(4, milestone.MeanDuration.Mean, 9);
    }

    [Fact]
    public async Task EachMeasureHasItsSeries()
    {
        var project = Line() with { Measures = [new ProjectMeasure("produccion", "terminadas"), new ProjectMeasure("espera", "espera_media")] };
        var series = (await new ProjectRunner().RunAsync(project)).Experiment!.Series!;
        var production = series.Measures.ToList().IndexOf(new SeriesMeasure(SeriesKind.Measure, "produccion"));
        Assert.True(production >= 0);
        Assert.Equal("Medida · produccion", series.Measures[production].Label);
        Assert.Equal(20, series.Values[production].Sum(), 9);
        // Intervals without completed parts have no mean wait: they stay out instead of becoming zero.
        var waiting = series.Values[series.Measures.ToList().IndexOf(new SeriesMeasure(SeriesKind.Measure, "espera"))];
        Assert.Contains(waiting, double.IsNaN);
        Assert.Contains(waiting, value => value == 0);
    }

    [Fact]
    public async Task ARunSessionGivesTheSameMeasuresAsTheRunner()
    {
        var project = Line() with
        {
            Run = new RunSettings(200) { Replications = 2 },
            Measures = [new ProjectMeasure("produccion", "terminadas"), new ProjectMeasure("ciclo", "hito(proceso)")]
        };
        var session = new RunSession(project);
        Assert.Equal(RunStop.Finished, await session.RunAsync());
        var stepped = await session.FinishAsync();
        var direct = await new ProjectRunner().RunAsync(project);
        Assert.Equal(direct.Experiment!.Summary.Measures, stepped.Experiment!.Summary.Measures);
        Assert.Equal(direct.Experiment.Summary.Milestones, stepped.Experiment.Summary.Milestones);
        Assert.Equal(direct.Experiment.Series!.Values[^1], stepped.Experiment.Series!.Values[^1]);
    }

    [Fact]
    public async Task VariantsChangeTheFreeValuesMeasuresRead()
    {
        var project = Line() with { Measures = [new ProjectMeasure("ciclo", "hito(proceso) * parametro.extra")] };
        var variant = new ModelScenario("Doble", new Dictionary<string, double> { ["extra"] = 2 }).Materialize(project);
        var result = await new ProjectRunner().RunAsync(variant);
        Assert.Equal(8, result.Experiment!.Summary.Measures[0].Value.Mean, 9);
    }

    [Fact]
    public async Task ScenariosCompareMeasuresWithTheirGoalAndMilestones()
    {
        var project = Line() with
        {
            Run = new RunSettings(200) { Replications = 2 },
            Measures = [new ProjectMeasure("produccion", "terminadas", MeasureGoal.Maximize), new ProjectMeasure("libre", "parametro.extra")]
        };
        var slow = (ProcessorNodeDefinition)project.Network.Nodes[2];
        var slower = project with
        {
            Network = project.Network.WithNodes(project.Network.Nodes.Select(node => node.Id == "maquina"
                ? slow with { Processor = new ProcessorDefinition(8) } : node))
        };
        var scenarios = new[]
        {
            new Analysis.Scenario("Base", (await new ProjectRunner().RunAsync(project)).Experiment!),
            new Analysis.Scenario("Lenta", (await new ProjectRunner().RunAsync(slower)).Experiment!)
        };
        var measures = Analysis.ScenarioComparison.Measures(scenarios);
        Assert.Equal(["Salidas por hora", "En el sistema", "Espera media", "Permanencia media", "produccion", "libre", "Hito · proceso"],
            measures.Take(7).Select(measure => measure.Label));
        var production = measures[4];
        var milestone = measures[6];
        Assert.True(production.HigherIsBetter);
        Assert.Null(measures[5].HigherIsBetter);
        Assert.False(milestone.HigherIsBetter);
        Assert.Equal(" s", milestone.Unit);
        Assert.Same(scenarios[0], Analysis.ScenarioComparison.Best(scenarios, milestone));
        var difference = Analysis.ScenarioComparison.Compare(scenarios[1].Experiment, scenarios[0].Experiment, milestone)!.Value;
        Assert.True(difference.Paired);
        Assert.Equal(4, difference.Mean, 9);

        var culture = System.Globalization.CultureInfo.GetCultureInfo("es-ES");
        var csv = Analysis.ResultsCsv.Measures(scenarios[0].Experiment, culture);
        Assert.Contains("produccion;Medida;maximizar;20;0;;", csv);
        Assert.Contains("proceso;Hito (s);minimizar;4;0;20;0", csv);
        Assert.StartsWith("Réplica;Semilla;Salidas;Salidas por hora;En el sistema (medio);Espera media (s);Permanencia media (s);produccion;libre;Hito · proceso (s)",
            Analysis.ResultsCsv.Replications(scenarios[0].Experiment, culture));
        var snapshot = (await new ProjectRunner().RunAsync(project)).Snapshot;
        var report = Analysis.ResultsReport.Build(project, snapshot, scenarios[0].Experiment,
            DateTimeOffset.UnixEpoch, culture, new Analysis.ReportComparison(scenarios, 0, measures[0], null));
        Assert.Contains("<h2>Medidas e hitos</h2>", report);
        Assert.Contains(System.Net.WebUtility.HtmlEncode("Hito · proceso"), report);
        Assert.Contains(System.Net.WebUtility.HtmlEncode("Medida · produccion"), report);
    }

    [Theory]
    [InlineData("pieza.peso", "no tiene pieza")]
    [InlineData("esta.contador", "no tiene pieza")]
    [InlineData("uniforme(1; 2)", "aleatoria")]
    [InlineData("poisson(3)", "aleatoria")]
    [InlineData("lognormal2(0; 9; 0,5)", "aleatoria")]
    [InlineData("utilizacion(cola)", "no tiene utilización")]
    [InlineData("hito(nada)", "«nada» no existe")]
    [InlineData("parametro.nada", "«nada» no existe")]
    [InlineData("rendimiento", "no es un indicador")]
    [InlineData("salidas(fantasma)", "«fantasma» no existe")]
    [InlineData("cola.nada", "no tiene la etiqueta")]
    [InlineData("1 +", "Columna")]
    [InlineData(" ", "Escribe la expresión")]
    public void InvalidMeasuresNameTheProblem(string expression, string reason)
    {
        var project = Line() with { Measures = [new ProjectMeasure("medida", expression)] };
        var error = Assert.Throws<ArgumentException>(project.Validate);
        Assert.Contains(reason, error.Message);
        if (!string.IsNullOrWhiteSpace(expression)) Assert.StartsWith("Medida «medida»", error.Message);
    }

    [Theory]
    [InlineData("tiempo")]
    [InlineData("con espacio")]
    [InlineData("2x")]
    public void MeasuresNeedAName(string name) =>
        Assert.Throws<ArgumentException>((Line() with { Measures = [new ProjectMeasure(name, "terminadas")] }).Validate);

    [Fact]
    public void MeasureNamesAreUniqueAndLimited()
    {
        var twice = Line() with { Measures = [new ProjectMeasure("produccion", "terminadas"), new ProjectMeasure("Produccion", "1")] };
        Assert.Contains("«Produccion»", Assert.Throws<ArgumentException>(twice.Validate).Message);
        var many = Line() with { Measures = Enumerable.Range(0, ProjectMeasure.MaxCount + 1).Select(i => new ProjectMeasure($"m{i}", "1")).ToArray() };
        Assert.Throws<ArgumentException>(many.Validate);
    }

    [Fact]
    public void TheEditorSetsMeasuresAndMilestonesInOneStepEach()
    {
        var editor = new EditorDocument(Line());
        editor.SetMeasures([new ProjectMeasure("ciclo", "hito(proceso)", MeasureGoal.Minimize)]);
        Assert.Equal("ciclo", Assert.Single(editor.Current.Measures).Name);
        Assert.Throws<ArgumentException>(() => editor.SetMeasures([new ProjectMeasure("mala", "hito(otro)")]));

        var used = Assert.Throws<ArgumentException>(() => editor.SetMilestones([]));
        Assert.Contains("se usa en la medida «ciclo»", used.Message);
        editor.SetMilestones([.. editor.Current.Network.Milestones, new MilestoneDefinition("espera", "cola", "maquina")]);
        Assert.Equal(2, editor.Current.Network.Milestones.Count);

        Assert.True(editor.Undo());
        Assert.Single(editor.Current.Network.Milestones);
        Assert.True(editor.Undo());
        Assert.Empty(editor.Current.Measures);
    }

    [Theory]
    [InlineData("tabla.datos(hito(proceso); 1)")]
    [InlineData("tabla.datos(1; hito(proceso))")]
    public void MilestonesUsedInTableIndicesCannotBeRemoved(string expression)
    {
        var editor = new EditorDocument(Line());
        editor.SetTables([new GlobalTable("datos", [[1d]])]);
        editor.SetMeasures([new ProjectMeasure("indice", expression)]);

        var error = Assert.Throws<ArgumentException>(() => editor.SetMilestones([]));

        Assert.Contains("«indice»", error.Message);
        Assert.Single(editor.Current.Network.Milestones);
    }

    [Fact]
    public void RemovingAnElementRemovesItsMilestonesInTheSameStep()
    {
        var editor = new EditorDocument(Line());
        editor.RemoveNode("cola");
        Assert.Empty(editor.Current.Network.Milestones);
        Assert.True(editor.Undo());
        Assert.Equal("proceso", Assert.Single(editor.Current.Network.Milestones).Name);
        Assert.Contains(editor.Current.Network.Nodes, node => node.Id == "cola");
    }

    // Arrivals every 10 s (20 parts), a 4 s machine: 20 parts finish by t = 194.
    private static SimulationProject Line() => new("Línea", new NetworkDefinition(
        new SourceNodeDefinition("entrada", new SourceDefinition(0, new ConstantDistribution(10), 20), RoutingDefinition.To("cola")),
        new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
        new ProcessorNodeDefinition("maquina", new ProcessorDefinition(4), RoutingDefinition.To("salida"))
        {
            Labels = [new ElementLabel("contador", 0)],
            Triggers = new([new("esta.contador = esta.contador + 1")], [])
        },
        new SinkNodeDefinition("salida"))
    {
        Globals = [new GlobalValue("extra", 1)],
        Milestones = [new MilestoneDefinition("proceso", "cola", "salida")]
    }, new RunSettings(200))
    {
        Parameters = [ModelParameter.Free("extra")]
    };
}
