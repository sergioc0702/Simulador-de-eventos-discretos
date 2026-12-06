using Simulador.Application.Analysis;
using Simulador.Desktop.Controls;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Engine;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class CourseChartsTests
{
    [Fact]
    public async Task SevenPagesUseTheObservedRunAndClearOnRestartOrEdit()
    {
        var view = new MainViewModel(new Dialogs(), TestServices.Projects());
        Assert.Equal(7, view.CourseCharts.Tabs.Count);
        Assert.All(view.CourseCharts.Tabs, tab => Assert.Equal("Ejecuta el modelo para ver esta gráfica.", view.CourseCharts.PageFor(tab.Kind).Message));

        await view.RunForCaptureAsync();
        Assert.True(view.CourseCharts.HasRecording);
        Assert.All(view.CourseCharts.Tabs, tab => Assert.NotNull(view.CourseCharts.PageFor(tab.Kind).Table));
        Assert.NotEmpty(view.CourseCharts.PageFor(CourseTabKind.States).Table!.Rows);
        Assert.NotEmpty(view.CourseCharts.PageFor(CourseTabKind.Output).Table!.Rows);

        view.RestartCommand.Execute(null);
        Assert.False(view.CourseCharts.HasRecording);
        await view.RunForCaptureAsync();
        Assert.True(view.CourseCharts.HasRecording);
        view.AddNode(FlowNodeKind.Queue, new(6, 14));
        Assert.False(view.CourseCharts.HasRecording);
    }

    [Fact]
    public async Task ChoosingAnotherPartUpdatesItsTrace()
    {
        var view = new MainViewModel(new Dialogs(), TestServices.Projects());
        await view.RunForCaptureAsync();
        await view.CourseCharts.FindPartAsync("2");
        Assert.Equal(2, view.CourseCharts.TracedPartId);
        await view.CourseCharts.FindPartAsync("999");
        Assert.Null(view.CourseCharts.TracedPartId);
        Assert.Equal("No hay una pieza con ese número en esta corrida.", view.CourseCharts.PageFor(CourseTabKind.Trace).Message);
    }

    [Fact]
    public void LargeGanttRowsDrawAtMostTwoThousandSpans()
    {
        var keys = MachineStates.Keys;
        var bars = Enumerable.Range(0, 100_000).Select(index => new GanttBar(index, index + 1, keys[index % keys.Count])).ToArray();
        var reduced = GanttChart.VisibleBars(bars, 100_000, 5_000);
        Assert.InRange(reduced.Count, 1, 2_000);
        Assert.Equal(0, reduced[0].Start);
        Assert.Equal(100_000, reduced[^1].End);
    }

    [Fact]
    public async Task TruncatedRecordingShowsWhereTheDataEnds()
    {
        var view = new MainViewModel(new Dialogs(), TestServices.Projects());
        var project = view.Project;
        var run = new NetworkRun(project.Network);
        run.StartRecording(new(MaxSpans: 1, MaxPassages: 2, MaxCompletions: 1));
        run.RunUntil(project.Run.Horizon);
        await view.CourseCharts.SetRunAsync(project, run.GetSnapshot(), run.Recording!.Snapshot(), null, null);
        Assert.Contains("Registro recortado en t =", view.CourseCharts.PageFor(CourseTabKind.States).Message);
        Assert.Contains("Registro recortado en t =", view.CourseCharts.PageFor(CourseTabKind.Histograms).Message);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
