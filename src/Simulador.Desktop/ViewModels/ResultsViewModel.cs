using System.Globalization;
using Simulador.Application;
using Simulador.Application.Analysis;
using Simulador.Application.Execution;
using Simulador.Engine;
using Simulador.Model;

namespace Simulador.Desktop.ViewModels;

/// <summary>
/// Presents the last run: summary metrics, one row per element and per type. With replications or
/// warm-up the figures are the replication means over the measured period, as "mean ± half-width";
/// states and contents remain those of replication 1 at the end.
/// </summary>
internal sealed class ResultsViewModel : ObservableObject
{
    internal DurationUnit Unit { get; set; }
    private NetworkSnapshot? _snapshot;
    private ExperimentResult? _experiment;
    private RunSeries? _series;
    private IReadOnlyList<SeriesMeasure> _seriesMeasures = [];
    private SeriesMeasure? _seriesMeasure;
    private double _seriesWarmUp;

    public NetworkSnapshot? Snapshot => _snapshot;
    public bool HasResult => _snapshot is not null;
    /// <summary>Whether the figures come from replications or a warm-up rather than a plain run.</summary>
    public bool IsExperiment => _experiment is { IsReplicated: true };
    public IReadOnlyList<ResultRow> Rows { get; private set; } = [];
    public IReadOnlyList<MachineStateRow> StateRows { get; private set; } = [];
    public IReadOnlyList<TypeResultRow> TypeRows { get; private set; } = [];
    /// <summary>Names of the product types, for the rows of the types table.</summary>
    public IReadOnlyList<EntityTypeDefinition> Catalog { get; set; } = [];
    public IReadOnlyList<ReplicationRow> ReplicationRows { get; private set; } = [];
    /// <summary>Project measures and milestones: from the replications at the end, the milestones so far while it runs.</summary>
    public IReadOnlyList<MeasureResultRow> MeasureRows { get; private set; } = [];
    public bool HasMeasures => MeasureRows.Count > 0;
    public string OutputsText { get; private set; } = "—";
    public string WipText { get; private set; } = "—";
    public string WaitText { get; private set; } = "—";
    public string ResidenceText { get; private set; } = "—";
    public string TimeText { get; private set; } = "Sin ejecutar";
    public string OutputsLabel => IsExperiment ? "Salidas por réplica" : "Salidas";
    public string WipLabel => IsExperiment ? "En el sistema (medio)" : "En el sistema";

    public void Show(NetworkSnapshot? snapshot, ExperimentResult? experiment = null, IReadOnlyList<MachineStateRow>? states = null)
    {
        _snapshot = snapshot;
        _experiment = snapshot is null ? null : experiment;
        if (IsExperiment && _experiment!.Replications.Count > 0) ShowExperiment(snapshot!, _experiment);
        else ShowRun(snapshot);
        var culture = CultureInfo.CurrentCulture;
        Rows = ResultPresentation.Elements(snapshot, _experiment, culture);
        var indicators = ResultPresentation.Indicators(snapshot, _experiment, culture, Unit);
        (OutputsText, WipText, WaitText, ResidenceText) = (indicators.Outputs, indicators.WorkInProcess, indicators.Waiting, indicators.Residence);
        StateRows = states ?? (_experiment is { Replications.Count: > 0 } ? MachineStates.From(_experiment) : []);
        MeasureRows = Measures(snapshot, _experiment);
        foreach (var name in new[] { nameof(Snapshot), nameof(HasResult), nameof(IsExperiment), nameof(Rows), nameof(TypeRows), nameof(StateRows),
                     nameof(MeasureRows), nameof(HasMeasures),
                     nameof(ReplicationRows), nameof(OutputsText), nameof(WipText), nameof(WaitText), nameof(ResidenceText),
                     nameof(TimeText), nameof(OutputsLabel), nameof(WipLabel) })
            Raise(name);
    }

    public void Clear()
    {
        if (_snapshot is not null) Show(null);
        if (_series is not null) ShowSeries(null, 0);
    }

    /// <summary>The run measured in intervals: replication 1 so far while it runs, the mean of the replications at the end.</summary>
    public RunSeries? Series => _series;
    public bool HasSeries => _series is { Count: > 0 };
    public double SeriesWarmUp => _seriesWarmUp;
    public IReadOnlyList<SeriesMeasure> SeriesMeasures => _seriesMeasures;

    /// <summary>The measure drawn; kept while the series grows and across runs of the same plant.</summary>
    public SeriesMeasure? SeriesMeasure
    {
        get => _seriesMeasure;
        set
        {
            if (value is null || EqualityComparer<SeriesMeasure>.Default.Equals(_seriesMeasure, value)) return;
            _seriesMeasure = value;
            foreach (var name in new[] { nameof(SeriesMeasure), nameof(SeriesIndex), nameof(SeriesTitle) }) Raise(name);
        }
    }

    public int SeriesIndex => _seriesMeasure is null ? -1 : _seriesMeasures.ToList().IndexOf(_seriesMeasure);
    public string SeriesTitle => _seriesMeasure is null ? "Series"
        : _seriesMeasure.Label + (_seriesMeasure.Kind == SeriesKind.Utilization ? " (%)" : "");

    public string SeriesNote
    {
        get
        {
            if (_series is not { Count: > 0 } series) return "Cada corrida se mide en 200 intervalos iguales, calentamiento incluido.";
            var interval = $"intervalos de {Duration(series.Interval)}";
            var note = series.Replications > 1 ? $"Media de {series.Replications:N0} réplicas en cada uno de los {interval}"
                : series.Count < RunSeries.Intervals ? $"Réplica 1 hasta t = {Duration(series.End(series.Count - 1))} · {interval}"
                : $"Una réplica · {interval}";
            return note + (_seriesWarmUp > 0 ? " · el calentamiento está sombreado" : "") + " · flechas o ratón para leer cada intervalo";
        }
    }

    public void ShowSeries(RunSeries? series, double warmUp)
    {
        _series = series;
        _seriesWarmUp = warmUp;
        var measures = series?.Measures ?? [];
        // Replace the list only when it changes: a new list would make the choice box drop its selection.
        if (!measures.SequenceEqual(_seriesMeasures)) _seriesMeasures = measures;
        // Without a series the last choice is kept for the next run.
        if (_seriesMeasures.Count > 0 && (_seriesMeasure is null || !_seriesMeasures.Contains(_seriesMeasure))) _seriesMeasure = _seriesMeasures[0];
        foreach (var name in new[] { nameof(Series), nameof(HasSeries), nameof(SeriesWarmUp), nameof(SeriesMeasures), nameof(SeriesMeasure),
                     nameof(SeriesIndex), nameof(SeriesTitle), nameof(SeriesNote) })
            Raise(name);
    }

    private void ShowRun(NetworkSnapshot? snapshot)
    {
        TypeRows = snapshot?.Types.Select(type => new TypeResultRow(TypeLabel(type.Type), Count(type.CreatedCount), Count(type.CompletedCount),
            Count(type.ConsumedCount), Count(type.WorkInProcess), Duration(type.MeanTimeInSystem), Duration(type.MeanWaitingTime))).ToArray() ?? [];
        ReplicationRows = [];
        TimeText = snapshot is null ? "Sin ejecutar" : $"Tiempo simulado: {Duration(snapshot.Time)}";
    }

    private void ShowExperiment(NetworkSnapshot snapshot, ExperimentResult experiment)
    {
        var summary = experiment.Summary;
        TypeRows = summary.Types.Select(type => new TypeResultRow(TypeLabel(type.Type), Plain(type.Created), Plain(type.Completed),
            Plain(type.Consumed), Plain(type.InSystem), Seconds(type.MeanTimeInSystem), Seconds(type.MeanWaitingTime))).ToArray();
        ReplicationRows = experiment.Replications.Select(replication => new ReplicationRow(
            replication.Number.ToString(CultureInfo.CurrentCulture), replication.Seed.ToString(CultureInfo.InvariantCulture),
            replication.Window.Completed.ToString("N0"), Number(replication.Window.MeanWorkInProcess),
            Optional(replication.Window.MeanWaitingTime), Optional(replication.Window.MeanTimeInSystem))).ToArray();
        var count = experiment.Replications.Count;
        TimeText = $"{count:N0} {(count == 1 ? "réplica" : "réplicas")} · medido de {Number(experiment.WarmUp / Unit.Scale())} a {Duration(experiment.Horizon)}"
            + (count > 1 ? " · media ± IC 95 %" : "");
    }

    private IReadOnlyList<MeasureResultRow> Measures(NetworkSnapshot? snapshot, ExperimentResult? experiment)
    {
        if (experiment is { Replications.Count: > 0 })
        {
            var summary = experiment.Summary;
            return
            [
                .. summary.Measures.Select(measure => new MeasureResultRow(measure.Name, "Medida", GoalLabel(measure.Goal), Plain(measure.Value), "")),
                .. summary.Milestones.Select(milestone => new MeasureResultRow(milestone.Name, "Hito", "Menos es mejor",
                    Seconds(milestone.MeanDuration), Plain(milestone.Count)))
            ];
        }
        return snapshot?.Milestones.Select(milestone => new MeasureResultRow(milestone.Name, "Hito", "Menos es mejor",
            Optional(milestone.MeanDuration), Count(milestone.Count))).ToArray() ?? [];
    }

    internal static string GoalLabel(MeasureGoal goal) => goal switch
    {
        MeasureGoal.Maximize => "Más es mejor",
        MeasureGoal.Minimize => "Menos es mejor",
        _ => "—"
    };

    /// <summary>«1 · Tornillo» for a type of the catalog, «Tipo 2» for one without a name.</summary>
    private string TypeLabel(int type) =>
        Catalog.FirstOrDefault(entry => entry.Type == type) is { } named ? $"{type} · {named.Name}" : $"Tipo {type}";

    private static string Count(long value) => value.ToString("N0");

    private string Duration(double value) => Number(value / Unit.Scale()) + " " + Unit.Symbol();
    private string Optional(double value) => double.IsNaN(value) ? "—" : Duration(value);

    // "mean ± half-width"; a single replication has no interval and a measure that never existed shows "—".
    private static string Plain(Estimate estimate) => Format(estimate, percent: false, "");
    private string Seconds(Estimate estimate) => ResultPresentation.Duration(estimate, Unit, CultureInfo.CurrentCulture);
    internal static string Format(Estimate estimate, bool percent, string unit) =>
        ResultPresentation.Format(estimate, percent, unit, CultureInfo.CurrentCulture);

    internal static string Number(double value) => ResultPresentation.Number(value, CultureInfo.CurrentCulture);
}

internal sealed record TypeResultRow(string Type, string Created, string Completed, string Consumed, string InSystem,
    string MeanTimeInSystem, string MeanWaitingTime);

/// <summary>A project measure or a milestone: mean (± IC 95 %) and, for milestones, how many were reached per replication.</summary>
internal sealed record MeasureResultRow(string Name, string Kind, string Goal, string Value, string Reached);

internal sealed record ReplicationRow(string Number, string Seed, string Completed, string MeanWorkInProcess,
    string MeanWaitingTime, string MeanTimeInSystem);
