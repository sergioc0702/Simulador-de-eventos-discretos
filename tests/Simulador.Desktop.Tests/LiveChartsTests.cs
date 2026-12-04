using Simulador.Application.Execution;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class LiveChartsTests
{
    [Fact]
    public async Task ShowsThePlantAndTheSelectionFromThePublishedSeriesWhilePaused()
    {
        var vm = Create();
        vm.LiveChartsExpanded = true;
        vm.StopAt = "21";
        await vm.RunForCaptureAsync();
        Assert.True(vm.IsPaused);
        Assert.True(vm.ShowLiveCharts);
        Assert.Equal("Selecciona un elemento", vm.LiveCharts.SelectionHint);
        Assert.Equal(2, vm.LiveCharts.Charts.Count);

        Assert.True(vm.SelectNode("maquina"));
        Assert.Equal(4, vm.LiveCharts.Charts.Count);
        Assert.Equal([SeriesKind.WorkInProcess, SeriesKind.OutputsPerHour, SeriesKind.Content, SeriesKind.Utilization],
            vm.LiveCharts.Charts.Select(chart => vm.LiveCharts.Series!.Measures[chart.MeasureIndex].Kind));
        Assert.Same(vm.Results.Series, vm.LiveCharts.Series);
        Assert.Equal("maquina", Assert.Single(vm.LiveCharts.StateRows).Id);

        Assert.True(vm.SelectNode("cola"));
        Assert.Contains("cola", vm.LiveCharts.Charts[2].Title);
        Assert.Equal(-1, vm.LiveCharts.Charts[3].MeasureIndex);
    }

    [Fact]
    public async Task FoldingThePanelDropsItsPresentationButKeepsTheSeriesForAnalysis()
    {
        var vm = Create();
        vm.StopAt = "21";
        vm.LiveChartsExpanded = true;
        await vm.RunForCaptureAsync();
        Assert.NotEmpty(vm.LiveCharts.Charts);

        vm.LiveChartsExpanded = false;
        Assert.False(vm.ShowLiveCharts);
        Assert.Empty(vm.LiveCharts.Charts);
        Assert.Empty(vm.LiveCharts.StateRows);
        Assert.Null(vm.LiveCharts.Series);
        Assert.True(vm.Results.HasSeries);
    }

    private static MainViewModel Create() => new(new Dialogs(), TestServices.Projects());

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
