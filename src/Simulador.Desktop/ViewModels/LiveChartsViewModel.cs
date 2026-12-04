using Simulador.Application.Analysis;
using Simulador.Application.Execution;
using Simulador.Engine;

namespace Simulador.Desktop.ViewModels;

internal sealed record LiveChart(string Title, int MeasureIndex, string EmptyMessage);

internal sealed class LiveChartsViewModel : ObservableObject
{
    private IReadOnlyList<LiveChart> _charts = [];
    private IReadOnlyList<MachineStateRow> _stateRows = [];
    private RunSeries? _series;
    private string _selectionHint = "";
    private double _warmUp;
    private NetworkSnapshot? _snapshot;

    public IReadOnlyList<LiveChart> Charts => _charts;
    public IReadOnlyList<MachineStateRow> StateRows => _stateRows;
    public RunSeries? Series => _series;
    public string SelectionHint => _selectionHint;
    public double WarmUp => _warmUp;

    internal void Show(RunSeries? series, NetworkSnapshot? snapshot, string? selected, double warmUp,
        bool hasSelection)
    {
        Set(ref _series, series, nameof(Series));
        Set(ref _warmUp, warmUp, nameof(WarmUp));
        if (!ReferenceEquals(snapshot, _snapshot))
        {
            _snapshot = snapshot;
            Set(ref _stateRows, snapshot is null ? [] : MachineStates.From(snapshot), nameof(StateRows));
        }

        var charts = new List<LiveChart>
        {
            Chart(SeriesKind.WorkInProcess), Chart(SeriesKind.OutputsPerHour)
        };
        if (hasSelection)
        {
            charts.Add(Chart(SeriesKind.Content, selected));
            charts.Add(Chart(SeriesKind.Utilization, selected));
        }
        if (!_charts.SequenceEqual(charts)) Set(ref _charts, charts, nameof(Charts));
        Set(ref _selectionHint, hasSelection ? "" : "Selecciona un elemento", nameof(SelectionHint));

        LiveChart Chart(SeriesKind kind, string? id = null)
        {
            var measure = new SeriesMeasure(kind, id);
            var index = IndexOf(series, measure);
            return new LiveChart(measure.Label, index,
                series is not null && index < 0 ? "Sin esta medida para el elemento." : "Aún no hay intervalos medidos.");
        }
    }

    internal void Clear()
    {
        _snapshot = null;
        Set(ref _series, null, nameof(Series));
        Set(ref _charts, [], nameof(Charts));
        Set(ref _stateRows, [], nameof(StateRows));
        Set(ref _selectionHint, "", nameof(SelectionHint));
    }

    private static int IndexOf(RunSeries? series, SeriesMeasure measure)
    {
        if (series is null) return -1;
        for (var index = 0; index < series.Measures.Count; index++)
            if (series.Measures[index] == measure) return index;
        return -1;
    }
}
