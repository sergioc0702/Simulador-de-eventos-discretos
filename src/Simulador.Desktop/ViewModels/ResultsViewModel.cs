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
    public string OutputsText { get; private set; } = "—";
    public string WipText { get; private set; } = "—";
    public string WaitText { get; private set; } = "—";
    public string ResidenceText { get; private set; } = "—";
    public string TimeText { get; private set; } = "Sin ejecutar";
    public string OutputsLabel => IsExperiment ? "Salidas por réplica" : "Salidas";
    public string WipLabel => IsExperiment ? "En el sistema (medio)" : "En el sistema";

    public void Show(NetworkSnapshot? snapshot, ExperimentResult? experiment = null)
    {
        _snapshot = snapshot;
        _experiment = snapshot is null ? null : experiment;
        if (IsExperiment && _experiment!.Replications.Count > 0) ShowExperiment(snapshot!, _experiment);
        else ShowRun(snapshot);
        StateRows = _experiment is { Replications.Count: > 0 } ? MachineStates.From(_experiment) : [];
        foreach (var name in new[] { nameof(Snapshot), nameof(HasResult), nameof(IsExperiment), nameof(Rows), nameof(TypeRows), nameof(StateRows),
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
            var interval = $"intervalos de {Number(series.Interval)} s";
            var note = series.Replications > 1 ? $"Media de {series.Replications:N0} réplicas en cada uno de los {interval}"
                : series.Count < RunSeries.Intervals ? $"Réplica 1 hasta t = {Number(series.End(series.Count - 1))} s · {interval}"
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
        var valid = snapshot is { Statistics.IsValid: true };
        Rows = snapshot?.Nodes.Where(Shown).Select(node => CreateRow(node, valid, snapshot.Time)).ToArray() ?? [];
        TypeRows = snapshot?.Types.Select(type => new TypeResultRow(TypeLabel(type.Type), Count(type.CreatedCount), Count(type.CompletedCount),
            Count(type.ConsumedCount), Count(type.WorkInProcess), Number(type.MeanTimeInSystem) + " s", Number(type.MeanWaitingTime) + " s")).ToArray() ?? [];
        ReplicationRows = [];
        OutputsText = snapshot?.CompletedCount.ToString("N0") ?? "—";
        WipText = snapshot?.Statistics.WorkInProcess.ToString("N0") ?? "—";
        WaitText = valid ? Number(snapshot!.Statistics.MeanCompletedWaitingTime) + " s" : "—";
        ResidenceText = valid ? Number(snapshot!.Statistics.MeanCompletedTimeInSystem) + " s" : "—";
        TimeText = snapshot is null ? "Sin ejecutar" : $"Tiempo simulado: {Number(snapshot.Time)} s";
    }

    private void ShowExperiment(NetworkSnapshot snapshot, ExperimentResult experiment)
    {
        var summary = experiment.Summary;
        var nodes = summary.Nodes.ToDictionary(node => node.Id, StringComparer.Ordinal);
        Rows = snapshot.Nodes.Where(Shown).Select(node =>
        {
            var measured = nodes[node.Id];
            var machine = node.Kind == FlowNodeKind.Processor;
            var fleet = node.Kind == FlowNodeKind.Transporters;
            return new ResultRow(node.Id, StateOf(node), node.Content, fleet ? Trips(node) : NodeKinds.PassesParts(node.Kind) ? Plain(measured.Transferred) : "—",
                Plain(measured.MeanContent), NodeKinds.MeasuresUtilization(node.Kind) ? Percent(measured.Utilization) : "—",
                machine && measured.DownFraction.Mean > 0 ? Percent(measured.DownFraction) : "—",
                machine && measured.SetupFraction.Mean > 0 ? Percent(measured.SetupFraction) : "—",
                (machine || node.Kind == FlowNodeKind.Source) && measured.OffShiftFraction.Mean > 0 ? Percent(measured.OffShiftFraction) : "—");
        }).ToArray();
        TypeRows = summary.Types.Select(type => new TypeResultRow(TypeLabel(type.Type), Plain(type.Created), Plain(type.Completed),
            Plain(type.Consumed), Plain(type.InSystem), Seconds(type.MeanTimeInSystem), Seconds(type.MeanWaitingTime))).ToArray();
        ReplicationRows = experiment.Replications.Select(replication => new ReplicationRow(
            replication.Number.ToString(CultureInfo.CurrentCulture), replication.Seed.ToString(CultureInfo.InvariantCulture),
            replication.Window.Completed.ToString("N0"), Number(replication.Window.MeanWorkInProcess),
            Optional(replication.Window.MeanWaitingTime), Optional(replication.Window.MeanTimeInSystem))).ToArray();
        OutputsText = Plain(summary.Completed);
        WipText = Plain(summary.MeanWorkInProcess);
        WaitText = Seconds(summary.MeanWaitingTime);
        ResidenceText = Seconds(summary.MeanTimeInSystem);
        var count = experiment.Replications.Count;
        TimeText = $"{count:N0} {(count == 1 ? "réplica" : "réplicas")} · medido de {Number(experiment.WarmUp)} a {Number(experiment.Horizon)} s"
            + (count > 1 ? " · media ± IC 95 %" : "");
    }

    /// <summary>«1 · Tornillo» for a type of the catalog, «Tipo 2» for one without a name.</summary>
    private string TypeLabel(int type) =>
        Catalog.FirstOrDefault(entry => entry.Type == type) is { } named ? $"{type} · {named.Name}" : $"Tipo {type}";

    /// <summary>Waypoints only shape the aisles: they never hold or send parts, so they have no row.</summary>
    private static bool Shown(NodeSnapshot node) => node.Kind != FlowNodeKind.Waypoint;

    private static ResultRow CreateRow(NodeSnapshot node, bool statisticsValid, double time)
    {
        var transferred = node.Kind == FlowNodeKind.Sink ? node.ReceivedCount : node.DepartedCount;
        var meanContent = statisticsValid ? Number(node.MeanContent) : "—";
        var utilization = statisticsValid && NodeKinds.MeasuresUtilization(node.Kind) ? node.Utilization.ToString("P1") : "—";
        var failures = node.Kind == FlowNodeKind.Processor && (node.FailureCount > 0 || node.DownTime > 0)
            ? $"{node.FailureCount:N0} · " + (statisticsValid && time > 0 ? (node.DownTime / time).ToString("P1") : "—")
            : "—";
        var setups = node.Kind == FlowNodeKind.Processor && node.SetupCount > 0
            ? $"{node.SetupCount:N0} · " + (statisticsValid && time > 0 ? (node.SetupTime / time).ToString("P1") : "—")
            : "—";
        var offShift = node.Kind is FlowNodeKind.Processor or FlowNodeKind.Source && node.OffShiftTime > 0
            ? statisticsValid && time > 0 ? (node.OffShiftTime / time).ToString("P1") : "—"
            : "—";
        return new ResultRow(node.Id, StateOf(node), node.Content,
            node.Kind == FlowNodeKind.Transporters ? Trips(node) : NodeKinds.PassesParts(node.Kind) ? Count(transferred) : "—",
            meanContent, utilization, failures, setups, offShift);
    }

    private static string StateOf(NodeSnapshot node) => node.Kind == FlowNodeKind.Operators
        ? (node.WaitingRequests > 0 ? $"{node.WaitingRequests:N0} en espera" : node.Content > 0 ? "Trabajando" : "Libres")
        : node.Kind == FlowNodeKind.Transporters
            ? (node.WaitingRequests > 0 ? $"{node.WaitingRequests:N0} pedidos en espera" : node.Content > 0 ? "Transportando" : "Libres")
        : node.Kind == FlowNodeKind.Resource
            ? (node.WaitingRequests > 0 ? $"{node.WaitingRequests:N0} en espera" : node.Content > 0 ? $"{node.Content:N0} en uso" : "Libres")
        : node.IsWaitingTransport ? "Esperando transporte"
        : node.Kind == FlowNodeKind.Conveyor
            ? (node.IsFull ? "Llena" : node.IsBlocked ? "Bloqueada" : node.Content > 0 ? "Moviendo" : "Vacía")
        : node.Kind == FlowNodeKind.Storage
            ? (node.IsBlocked ? "Bloqueado" : node.IsFull ? "Lleno" : node.Content > 0 ? $"{node.Content:N0} guardadas" : "Vacío")
        : node.IsDown ? "En avería"
        : node.IsOffShift && node.Kind == FlowNodeKind.Source && node.Content == 0 ? "Fuera de horario"
        : node.IsOffShift && !node.IsProcessing && !node.IsSettingUp ? "Fuera de turno"
        : node.IsWaitingOperator ? (node.IsOperatorComing ? "Operario en camino" : "Esperando operario")
        : node.IsSettingUp ? "Preparando"
        : node.IsCollecting ? (node.Assembles ? "Juntando piezas" : "Juntando lote")
        : node.IsWaitingCondition ? node.Kind switch
        {
            FlowNodeKind.Acquire => "Esperando unidades", FlowNodeKind.Synchronize => "Esperando piezas", _ => "Esperando condición"
        }
        : node.IsBlocked ? "Bloqueado"
        : node.IsProcessing ? "Procesando"
        : node.Content > 0 ? "En espera"
        : "Libre";

    private static string Count(long value) => value.ToString("N0");

    /// <summary>Transporters move pieces without holding them: their column counts trips, and the pieces when a trip carried several.</summary>
    private static string Trips(NodeSnapshot node) =>
        node.CarriedCount > node.Trips ? $"{Count(node.Trips)} · {Count(node.CarriedCount)} piezas" : Count(node.Trips);
    private static string Optional(double value) => double.IsNaN(value) ? "—" : Number(value) + " s";

    // "mean ± half-width"; a single replication has no interval and a measure that never existed shows "—".
    private static string Plain(Estimate estimate) => Format(estimate, percent: false, "");
    private static string Seconds(Estimate estimate) => Format(estimate, percent: false, " s");
    private static string Percent(Estimate estimate) => Format(estimate, percent: true, "");

    /// <summary>The half-width with two significant digits and the mean rounded to the same decimal place.</summary>
    internal static string Format(Estimate estimate, bool percent, string unit)
    {
        if (estimate.Samples == 0) return "—";
        var (mean, half) = (estimate.Mean, estimate.HalfWidth);
        if (!double.IsFinite(mean)) return "Fuera de rango";
        // Identical replications leave only rounding noise (around 1e-17) in the half-width: that is 0.
        if (half <= Math.Abs(mean) * 1e-12) half = 0;
        if (double.IsNaN(half) || half == 0)
        {
            var single = percent ? mean.ToString("P1", CultureInfo.CurrentCulture) : Number(mean);
            return double.IsNaN(half) ? single + unit : $"{single} ± 0{unit}";
        }
        if (!double.IsFinite(half)) return "Fuera de rango";
        var shown = percent ? half * 100 : half;
        var decimals = Math.Clamp(1 - (int)Math.Floor(Math.Log10(shown)), 0, 12).ToString(CultureInfo.InvariantCulture);
        var format = (percent ? "P" : "N") + decimals;
        return $"{mean.ToString(format, CultureInfo.CurrentCulture)} ± {half.ToString(format, CultureInfo.CurrentCulture)}{unit}";
    }

    internal static string Number(double value) =>
        double.IsFinite(value) ? value.ToString("G5", CultureInfo.CurrentCulture) : "Fuera de rango";
}

internal sealed record TypeResultRow(string Type, string Created, string Completed, string Consumed, string InSystem,
    string MeanTimeInSystem, string MeanWaitingTime);

internal sealed record ResultRow(string Element, string State, int Content, string Outputs, string MeanContent, string Utilization,
    string Failures = "—", string Setups = "—", string OffShift = "—");

internal sealed record ReplicationRow(string Number, string Seed, string Completed, string MeanWorkInProcess,
    string MeanWaitingTime, string MeanTimeInSystem);
