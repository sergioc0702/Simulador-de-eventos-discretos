using Simulador.Desktop.ViewModels;
using Simulador.Engine;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class ResultsViewModelTests
{
    [Fact]
    public void StartsEmptyWithPlaceholders()
    {
        var results = new ResultsViewModel();
        Assert.Null(results.Snapshot);
        Assert.False(results.HasResult);
        Assert.Empty(results.Rows);
        Assert.Equal("—", results.OutputsText);
        Assert.Equal("Sin ejecutar", results.TimeText);
    }

    [Fact]
    public void ShowsOneRowPerElementAndNotifiesBindings()
    {
        var results = new ResultsViewModel();
        var changed = new List<string?>();
        results.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        results.Show(RunReferenceLine());

        Assert.True(results.HasResult);
        Assert.Equal(["entrada", "cola", "maquina", "salida"], results.Rows.Select(row => row.Element));
        Assert.Equal("4", results.OutputsText);
        Assert.Equal("—", results.Rows[0].Utilization);
        Assert.Equal(0.4.ToString("P1"), results.Rows[2].Utilization);
        Assert.Equal("4", results.Rows[3].Outputs);
        Assert.Contains(nameof(ResultsViewModel.Rows), changed);
        Assert.Contains(nameof(ResultsViewModel.Snapshot), changed);
    }

    [Fact]
    public void InvalidStatisticsAreNotPresentedAsNumbers()
    {
        var results = new ResultsViewModel();
        var snapshot = RunReferenceLine();
        results.Show(snapshot with { Statistics = snapshot.Statistics with { IsValid = false } });
        Assert.Equal("—", results.WaitText);
        Assert.Equal("—", results.ResidenceText);
        Assert.All(results.Rows, row => Assert.Equal("—", row.MeanContent));
    }

    [Fact]
    public void ClearOnlyNotifiesWhenThereIsSomethingToClear()
    {
        var results = new ResultsViewModel();
        var notifications = 0;
        results.PropertyChanged += (_, _) => notifications++;
        results.Clear();
        Assert.Equal(0, notifications);

        results.Show(RunReferenceLine());
        results.Clear();
        Assert.Null(results.Snapshot);
        Assert.Empty(results.Rows);
    }

    private static NetworkSnapshot RunReferenceLine()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 10, 4), RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
            new ProcessorNodeDefinition("maquina", new ProcessorDefinition(4), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.RunUntil(40);
        return run.GetSnapshot();
    }
}
