using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Simulador.Application.Analysis;
using Simulador.Application.Execution;
using Simulador.Desktop.Controls;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class ScenarioChartTests
{
    [Fact]
    public void ChartHasOnePointPerScenarioAndMarksTheBase()
    {
        var model = Comparison();
        model.BaseIndex = 1;
        Assert.Equal([10d, 20d, 14d], model.ChartPoints.Select(point => point.Mean));
        Assert.Equal([false, true, false], model.ChartPoints.Select(point => point.IsBase));
    }

    [Fact]
    public void ChartFollowsTheChosenMeasure()
    {
        var model = Comparison();
        model.ChartMeasure = model.ChartOptions.Single(measure => measure.Kind == ScenarioMeasureKind.WaitingTime);
        Assert.Equal([30d, 10d, 20d], model.ChartPoints.Select(point => point.Mean));
    }

    [Fact]
    public void BestTextNamesTheBestScenario()
    {
        var model = Comparison();
        Assert.Contains("«Rápida»", model.BestText);
        Assert.Contains("(clara)", model.BestText);
    }

    [Fact]
    public void BestTextIsEmptyForUtilization()
    {
        var model = Comparison();
        model.ChartMeasure = model.ChartOptions.Single(measure => measure.Kind == ScenarioMeasureKind.Utilization);
        Assert.Empty(model.BestText);
    }

    [Fact]
    public async Task ChartRendersWithoutErrors()
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var chart = new ScenarioChart
                {
                    Points = [new("Base", 10, 2, true), new("Rápida", 20, 1, false), new("Mixta", 14, double.NaN, false)]
                };
                chart.Measure(new Size(600, 300));
                chart.Arrange(new Rect(0, 0, 600, 300));
                var bitmap = new RenderTargetBitmap(600, 300, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(chart);
                var pixels = new byte[600 * 300 * 4];
                bitmap.CopyPixels(pixels, 600 * 4, 0);
                Assert.Contains(pixels, value => value != 255);
                completion.SetResult();
            }
            catch (Exception error) { completion.SetException(error); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        await completion.Task;
    }

    private static ScenariosViewModel Comparison()
    {
        var model = new ScenariosViewModel();
        model.RecordVariant("Base", Experiment(10, 30));
        model.RecordVariant("Rápida", Experiment(20, 10));
        model.RecordVariant("Mixta", Experiment(14, 20));
        return model;
    }

    private static ExperimentResult Experiment(long completed, double waiting) => new(0, 3600, 3,
        Enumerable.Range(1, 3).Select(seed => new ReplicationResult(seed, seed,
            new WindowStatistics(0, 3600, completed, 4, waiting, 35,
                [new NodeWindow("maquina", FlowNodeKind.Processor, completed, 0.5, 0.5, 0, 0)], []), false)).ToArray());
}
