using System.IO;
using Simulador.Application.Execution;
using Simulador.Desktop.Controls;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Xunit;

namespace Simulador.Desktop.Tests;

/// <summary>The reference line: arrivals at 0, 10, 20 and 30 s, a 4 s machine, horizon 40 s.</summary>
public sealed class AnalysisTests
{
    private static MainViewModel Create(string? exportPath = null) => new(new Dialogs(exportPath), TestServices.Projects());

    private static async Task RunAndSave(MainViewModel vm, string? name = null)
    {
        await vm.RunForCaptureAsync();
        if (name is not null) vm.Scenarios.NewName = name;
        vm.SaveScenarioCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
    }

    [Fact]
    public async Task A_finished_run_shows_its_series_and_keeps_the_chosen_measure()
    {
        var vm = Create();
        Assert.Null(vm.Results.Series);
        await vm.RunForCaptureAsync();
        Assert.Equal(RunSeries.Intervals, vm.Results.Series!.Count);
        Assert.Equal(("En el sistema", 0), (vm.Results.SeriesMeasure!.Label, vm.Results.SeriesIndex));
        vm.Results.SeriesMeasure = vm.Results.SeriesMeasures.Single(measure => measure.Label == "Utilización · maquina");
        Assert.Equal("Utilización · maquina (%)", vm.Results.SeriesTitle);
        Assert.Equal(5, vm.Results.SeriesIndex);

        await vm.RunForCaptureAsync();
        Assert.Equal("Utilización · maquina", vm.Results.SeriesMeasure!.Label);
        Assert.StartsWith("Una réplica · intervalos de 0,2 s", vm.Results.SeriesNote);
    }

    [Fact]
    public async Task While_paused_the_series_reaches_the_current_time_and_nothing_can_be_kept_yet()
    {
        var vm = Create();
        vm.StopAt = "20,5";
        await vm.RunForCaptureAsync();
        // Intervals of 0,2 s: 102 of them end by 20,5 s.
        Assert.Equal(102, vm.Results.Series!.Count);
        Assert.StartsWith("Réplica 1 hasta t = 20,4 s", vm.Results.SeriesNote);
        Assert.False(vm.ExportCommand.CanExecute(null));
        Assert.False(vm.SaveScenarioCommand.CanExecute(null));
    }

    [Fact]
    public async Task Exporting_writes_the_tables_next_to_the_chosen_name()
    {
        var folder = Directory.CreateTempSubdirectory("simulador-export");
        try
        {
            var vm = Create(Path.Combine(folder.FullName, "planta.csv"));
            Assert.False(vm.ExportCommand.CanExecute(null));
            await vm.RunForCaptureAsync();
            vm.ExportCommand.Execute(null);
            Assert.False(vm.IsError, vm.Status);
            Assert.StartsWith("Resultados exportados: planta-elementos.csv, planta-tipos.csv, planta-replicas.csv, planta-series.csv", vm.Status);
            Assert.Equal(["planta-elementos.csv", "planta-replicas.csv", "planta-series.csv", "planta-tipos.csv"],
                Directory.GetFiles(folder.FullName).Select(file => Path.GetFileName(file)).Order());

            // A changed model: the run no longer describes it.
            vm.Horizon = "50";
            vm.ApplyProjectCommand.Execute(null);
            Assert.False(vm.ExportCommand.CanExecute(null));
            Assert.Null(vm.Results.Series);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task Scenarios_show_each_figure_with_its_difference_to_the_base()
    {
        var vm = Create();
        vm.Replications = "3";
        vm.ApplyProjectCommand.Execute(null);
        Assert.Equal("Escenario 1", vm.Scenarios.NewName);
        await RunAndSave(vm);
        Assert.Equal("Escenario 2", vm.Scenarios.NewName);
        vm.SaveScenarioCommand.Execute(null);
        Assert.True(vm.IsError);
        Assert.Contains("ya está guardado como «Escenario 1»", vm.Status);

        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.ProcessingTime = "1";
        vm.ApplyCommand.Execute(null);
        await RunAndSave(vm, "Rápida");

        Assert.Equal(["Escenario 1", "Rápida"], vm.Scenarios.Rows.Select(row => row.Name));
        Assert.Equal("Utilización · maquina", vm.Scenarios.ElementHeader);
        var baseline = vm.Scenarios.Rows[0];
        // Three identical replications of a deterministic line: a half-width of 0.
        Assert.Equal((true, "Base", "40,0 % ± 0", ""), (baseline.IsBase, baseline.Clear, baseline.Element.Value, baseline.Element.Delta));
        var faster = vm.Scenarios.Rows[1];
        Assert.Equal("10,0 % ± 0", faster.Element.Value);
        // Same seeds and replications: paired, and the deterministic line leaves no noise.
        Assert.StartsWith("Δ -30,0 %", faster.Element.Delta);
        Assert.True(faster.Element.IsClear);
        Assert.False(faster.Outputs.IsClear);
        Assert.Equal("En el sistema ↓, Permanencia media ↓, Utilización · maquina ↓", faster.Clear);
        Assert.Contains("diferencias pareadas", vm.Scenarios.Summary);

        vm.Scenarios.BaseIndex = 1;
        Assert.True(vm.Scenarios.Rows[1].IsBase);
        Assert.StartsWith("Δ +30,0 %", vm.Scenarios.Rows[0].Element.Delta);
        vm.Scenarios.ElementMeasure = vm.Scenarios.ElementOptions.Single(measure => measure.Label == "Contenido medio · cola");
        Assert.Equal("Contenido medio · cola", vm.Scenarios.ElementHeader);
    }

    [Fact]
    public async Task Up_to_thirty_scenarios_are_kept_and_another_project_starts_without_them()
    {
        var vm = Create();
        for (var seed = 1; seed <= ScenariosViewModel.Limit; seed++)
        {
            vm.Seed = seed.ToString();
            vm.ApplyProjectCommand.Execute(null);
            await RunAndSave(vm);
        }
        vm.Seed = "99";
        vm.ApplyProjectCommand.Execute(null);
        await vm.RunForCaptureAsync();
        vm.SaveScenarioCommand.Execute(null);
        Assert.True(vm.IsError);
        Assert.StartsWith("Hay 30 escenarios, el máximo", vm.Status);

        vm.Scenarios.BaseIndex = 2;
        vm.Scenarios.Rows[0].RemoveCommand.Execute(null);
        Assert.Equal(29, vm.Scenarios.Rows.Count);
        Assert.True(vm.Scenarios.Rows[1].IsBase);
        // Names are never reused while their scenario may still be in an exported table.
        Assert.Equal("Escenario 31", vm.Scenarios.NewName);
        vm.Scenarios.Rows[1].RemoveCommand.Execute(null);
        Assert.True(vm.Scenarios.Rows[0].IsBase);

        vm.NewCommand.Execute(null);
        Assert.Empty(vm.Scenarios.Rows);
        Assert.False(vm.Scenarios.HasScenarios);
    }

    [Fact]
    public void The_chart_uses_round_ticks_and_finds_the_interval_under_the_pointer()
    {
        Assert.Equal([0d, 20, 40, 60, 80, 100], SeriesChart.Ticks(0, 87));
        Assert.Equal([0d, 500, 1000, 1500, 2000], SeriesChart.Ticks(0, 2000, target: 4));
        Assert.Equal(["0,0", "0,2", "0,4", "0,6", "0,8", "1,0"], SeriesChart.Ticks(0, 1).Select(tick => SeriesChart.TickLabel(tick, 0.2)));
        Assert.Equal(("1,25", "20.000"), (SeriesChart.TickLabel(1.25, 0.25), SeriesChart.TickLabel(20000, 5000)));
        Assert.Null(SeriesChart.IntervalAt(5, left: 10, width: 400, count: 200));
        Assert.Equal(0, SeriesChart.IntervalAt(10, left: 10, width: 400, count: 200));
        Assert.Equal(100, SeriesChart.IntervalAt(210.5, left: 10, width: 400, count: 200));
        // Past the intervals measured so far (a paused run): the last one.
        Assert.Equal(49, SeriesChart.IntervalAt(300, left: 10, width: 400, count: 50));
    }

    private sealed class Dialogs(string? exportPath) : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Discard;
        public string? Export() => exportPath;
    }
}
