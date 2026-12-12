using System.Globalization;
using System.Windows.Input;
using Simulador.Application;
using Simulador.Application.Analysis;
using Simulador.Application.Execution;
using Simulador.Desktop.Commands;
using Simulador.Engine;
using Simulador.Engine.Recording;
using Simulador.Model;

namespace Simulador.Desktop.ViewModels;

public enum CourseTabKind { States, Trace, Histograms, Output, Flow, Distance, Costs }
public sealed record CourseTab(CourseTabKind Kind, string Label);
public sealed record CourseType(int? Type, string Label);
public sealed record CourseTable(IReadOnlyList<string> Headers, IReadOnlyList<string[]> Rows);
public sealed record CoursePage(object? Graph, CourseTable? Table, string Message, IReadOnlyList<CourseLegend> Legend);
public sealed record CourseLegend(string Label, string Color);
public sealed record TimelinePlot(IReadOnlyList<GanttRow> Rows, double End, double WarmUp);
public sealed record HistogramPlot(Histogram Data, string Axis);
public sealed record CourseBar(double Start, double End, string Label, IReadOnlyList<(double Value, string Color, string Label)> Segments);
public sealed record StackedPlot(IReadOnlyList<CourseBar> Bars, double End, double WarmUp, string Axis, bool TimeAxis);

public sealed class CourseChartsViewModel : ObservableObject
{
    private sealed record Observation(SimulationProject Project, NetworkSnapshot Snapshot, RunRecording Recording,
        CostSheet? Costs, ExperimentSummary? Summary);
    private static readonly CoursePage Empty = new(null, null, "Ejecuta el modelo para ver esta gráfica.", []);
    private static readonly CourseType AllTypes = new(null, "Todos los tipos");
    private readonly Dictionary<CourseTabKind, CoursePage> _pages = [];
    private CourseTab _selectedTab;
    private Observation? _observation;
    private int _revision;
    private string _partNumber = "";
    private CourseType _histogramType = AllTypes;
    private bool _showWaiting, _showTable;
    private string _error = "";

    public CourseChartsViewModel()
    {
        Tabs = Array.AsReadOnly(new CourseTab[]
        {
            new(CourseTabKind.States, "Estados"), new(CourseTabKind.Trace, "Recorrido"),
            new(CourseTabKind.Histograms, "Histogramas"), new(CourseTabKind.Output, "Salida por hora y tipo"),
            new(CourseTabKind.Flow, "Flujo"), new(CourseTabKind.Distance, "Distancia"), new(CourseTabKind.Costs, "Costos")
        });
        _selectedTab = Tabs[0];
        FindPartCommand = new AsyncCommand(() => FindPartAsync(PartNumber), () => HasRecording, ShowError);
        ApplyHistogramCommand = new AsyncCommand(ApplyHistogramAsync, () => HasRecording, ShowError);
    }

    public IReadOnlyList<CourseTab> Tabs { get; }
    public CourseTab SelectedTab
    {
        get => _selectedTab;
        set
        {
            if (value is null || !Set(ref _selectedTab, value)) return;
            Raise(nameof(CurrentPage)); Raise(nameof(ShowTraceOptions)); Raise(nameof(ShowHistogramOptions));
        }
    }
    public CoursePage CurrentPage => PageFor(SelectedTab.Kind);
    public bool HasRecording => _observation is not null;
    public bool ShowTraceOptions => HasRecording && SelectedTab.Kind == CourseTabKind.Trace;
    public bool ShowHistogramOptions => HasRecording && SelectedTab.Kind == CourseTabKind.Histograms;
    public bool ShowTable { get => _showTable; set => Set(ref _showTable, value); }
    public string PartNumber { get => _partNumber; set => Set(ref _partNumber, value); }
    public long? TracedPartId { get; private set; }
    public string Error { get => _error; private set => Set(ref _error, value); }
    public IReadOnlyList<CourseType> HistogramTypes { get; private set; } = [AllTypes];
    public CourseType HistogramType { get => _histogramType; set { if (value is not null) Set(ref _histogramType, value); } }
    public bool ShowWaitingHistogram { get => _showWaiting; set => Set(ref _showWaiting, value); }
    public ICommand FindPartCommand { get; }
    public ICommand ApplyHistogramCommand { get; }

    internal void FocusMachine(string id)
    {
        var page = PageFor(CourseTabKind.States);
        if (page.Graph is not TimelinePlot plot) return;
        _pages[CourseTabKind.States] = page with { Graph = plot with
            { Rows = plot.Rows.OrderByDescending(row => row.Id == id).ToArray() } };
        ShowTable = false;
        SelectedTab = Tabs.Single(t => t.Kind == CourseTabKind.States);
        Raise(nameof(CurrentPage));
    }

    public CoursePage PageFor(CourseTabKind kind) => _pages.GetValueOrDefault(kind) ?? Empty;

    internal void Clear()
    {
        _revision++;
        _observation = null;
        _pages.Clear();
        TracedPartId = null;
        PartNumber = "";
        Error = "";
        NotifyRun();
    }

    internal async Task SetRunAsync(SimulationProject project, NetworkSnapshot snapshot, RunRecording? recording,
        CostSheet? costs, ExperimentSummary? summary)
    {
        if (recording is null) { Clear(); return; }
        var revision = ++_revision;
        var observed = new Observation(project, snapshot, recording, costs, summary);
        var result = await Task.Run(() => BuildPages(observed));
        if (revision != _revision) return;
        _observation = observed;
        _pages.Clear();
        foreach (var (kind, page) in result.Pages) _pages[kind] = page;
        TracedPartId = result.Part;
        PartNumber = result.Part?.ToString(CultureInfo.CurrentCulture) ?? "";
        HistogramTypes = result.Types;
        HistogramType = AllTypes;
        ShowWaitingHistogram = false;
        Error = "";
        NotifyRun();
    }

    internal async Task FindPartAsync(string number)
    {
        if (_observation is not { } observation) return;
        var part = long.TryParse(number, NumberStyles.Integer, CultureInfo.CurrentCulture, out var id) && id > 0 ? id : (long?)null;
        var result = await Task.Run(() => TracePage(observation, part, notFound: true));
        if (!ReferenceEquals(observation, _observation)) return;
        TracedPartId = result.Part;
        Raise(nameof(TracedPartId));
        SetPage(CourseTabKind.Trace, result.Page);
    }

    private async Task ApplyHistogramAsync()
    {
        if (_observation is not { } observation) return;
        var type = HistogramType.Type;
        var waiting = ShowWaitingHistogram;
        var result = await Task.Run(() => HistogramPage(observation, type, waiting));
        if (ReferenceEquals(observation, _observation)) SetPage(CourseTabKind.Histograms, result);
    }

    private void SetPage(CourseTabKind kind, CoursePage page)
    {
        _pages[kind] = page;
        Raise(nameof(CurrentPage));
    }

    private void ShowError(Exception error) => Error = "No se pudo preparar la gráfica. " + error.Message;
    private void NotifyRun()
    {
        Raise(nameof(HasRecording)); Raise(nameof(ShowTraceOptions)); Raise(nameof(ShowHistogramOptions));
        Raise(nameof(HistogramTypes)); Raise(nameof(TracedPartId)); Raise(nameof(CurrentPage));
        CommandManager.InvalidateRequerySuggested();
    }

    private static (Dictionary<CourseTabKind, CoursePage> Pages, long? Part, IReadOnlyList<CourseType> Types)
        BuildPages(Observation observation)
    {
        var recording = observation.Recording;
        var defaultPart = CourseCharts.LongestStay(recording, observation.Project.Run.WarmUp);
        var (trace, part) = TracePage(observation, defaultPart, notFound: false);
        var output = CourseCharts.OutputByPeriod(recording, observation.Project.Run.Horizon, observation.Project.Run.WarmUp);
        var types = new[] { AllTypes }.Concat(output.Types.Select(id => new CourseType(id, TypeName(observation, id)))).ToArray();
        return (new()
        {
            [CourseTabKind.States] = StatesPage(observation),
            [CourseTabKind.Trace] = trace,
            [CourseTabKind.Histograms] = HistogramPage(observation, null, waiting: false),
            [CourseTabKind.Output] = OutputPage(observation, output),
            [CourseTabKind.Flow] = FlowPage(observation),
            [CourseTabKind.Distance] = DistancePage(observation),
            [CourseTabKind.Costs] = CostsPage(observation)
        }, part, Array.AsReadOnly(types));
    }

    private static CoursePage StatesPage(Observation observation)
    {
        var rows = CourseCharts.Gantt(observation.Recording, observation.Project.Network.Nodes.OfType<ProcessorNodeDefinition>().Select(node => node.Id));
        var legend = MachineStates.Keys.Where(key => rows.Any(row => row.Bars.Any(bar => bar.State == key)))
            .Select(key => new CourseLegend(key.Label, key.Color)).ToArray();
        return new(new TimelinePlot(rows, observation.Snapshot.Time, observation.Project.Run.WarmUp),
            Table(["Máquina", "Actividad", "Duración (s)"], rows.SelectMany(row => row.Bars.GroupBy(bar => bar.State)
                .Select(group => new[] { row.Id, group.Key.Label, Number(group.Sum(bar => bar.End - bar.Start)) }))),
            Notice(observation.Recording.SpansCutAt, rows.Count == 0 ? "Esta planta no tiene máquinas." : ""), legend);
    }

    private static (CoursePage Page, long? Part) TracePage(Observation observation, long? entityId, bool notFound)
    {
        if (entityId is not { } id || CourseCharts.Trace(observation.Recording, id) is not { } trace)
        {
            var missing = notFound ? "No hay una pieza con ese número en esta corrida." : "Escribe el número de una pieza para buscar su recorrido.";
            return (new(null, Table(["Elemento", "Entrada (s)", "Salida (s)", "Estancia (s)"], []),
                Notice(observation.Recording.PassagesCutAt, missing), []), null);
        }
        var key = new MachineStateKey(MachineLight.Working, "Estancia", "#1F6FB2");
        var end = observation.Recording.PassagesCutAt ?? observation.Snapshot.Time;
        var rows = trace.Steps.Select(step => new GanttRow(step.NodeId,
            [new GanttBar(step.Entered, step.Left ?? end, key)])).ToArray();
        var table = Table(["Elemento", "Entrada (s)", "Salida (s)", "Estancia (s)"], trace.Steps.Select(step =>
            new[] { step.NodeId, Number(step.Entered), step.Left is { } leave ? Number(leave) : "—",
                Number((step.Left ?? end) - step.Entered) }));
        var last = trace.Steps[^1];
        var completion = observation.Recording.Completions.FirstOrDefault(item => item.EntityId == id);
        var description = completion.EntityId == id
            ? $"Pieza {id:N0} · {TypeName(observation, completion.Type)} · {Number(completion.Completed - completion.Created)} s en el sistema."
            : last.Left is null && observation.Recording.PassagesCutAt is null
                ? $"Pieza {id:N0} · sigue en {last.NodeId}."
                : $"Pieza {id:N0} · último paso registrado en {last.NodeId}.";
        return (new(new TimelinePlot(rows, observation.Snapshot.Time, observation.Project.Run.WarmUp),
            table, Notice(observation.Recording.PassagesCutAt, description), []), id);
    }

    private static CoursePage HistogramPage(Observation observation, int? type, bool waiting)
    {
        var label = waiting ? "Espera en colas (s)" : "Tiempo en el sistema (s)";
        var histogram = CourseCharts.Histogram(observation.Recording.Completions
            .Where(part => part.Completed >= observation.Project.Run.WarmUp && (type is null || part.Type == type))
            .Select(part => waiting ? part.Waiting : part.Completed - part.Created).ToArray());
        var description = histogram.Count == 0 ? "Aún no hay piezas terminadas en el período medido."
            : $"{histogram.Count:N0} piezas del período medido · Media {Number(histogram.Mean)} s · P50 {Number(histogram.P50)} s · P90 {Number(histogram.P90)} s · P95 {Number(histogram.P95)} s";
        return new(new HistogramPlot(histogram, label), Table(["Desde (s)", "Hasta (s)", "Piezas"],
            histogram.Bins.Select(bin => new[] { Number(bin.From), Number(bin.To), bin.Count.ToString("N0") })),
            Notice(observation.Recording.CompletionsCutAt, description), []);
    }

    private static CoursePage OutputPage(Observation observation, OutputTable output)
    {
        var byType = observation.Project.Network.Types.ToDictionary(type => type.Type);
        string Name(int type) => byType.GetValueOrDefault(type)?.Name ?? $"Tipo {type:N0}";
        var legend = output.Types.Select(type => new CourseLegend(Name(type),
            CoursePalette.TypeColor(byType.GetValueOrDefault(type), type))).ToArray();
        var typeIndices = output.Types.Select((id, index) => KeyValuePair.Create(id, index)).ToDictionary();
        var bars = output.Rows.Where(row => row.Counts.Count != 0).Select(row => new CourseBar(row.Start, row.End,
            $"{Number(row.Start)}–{Number(row.End)} s", row.Counts.OrderBy(pair => typeIndices[pair.Key])
                .Select(pair => ((double)pair.Value, legend[typeIndices[pair.Key]].Color, legend[typeIndices[pair.Key]].Label)).ToArray())).ToArray();
        var table = Table(["Desde (s)", "Hasta (s)", "Tipo", "Piezas"], output.Rows.SelectMany(row =>
            row.Counts.Count == 0 ? new[] { new[] { Number(row.Start), Number(row.End), "—", "0" } }
                : row.Counts.OrderBy(pair => pair.Key).Select(pair => new[] { Number(row.Start), Number(row.End),
                    Name(pair.Key), pair.Value.ToString("N0") })));
        var note = $"Intervalos de {Number(output.Period)} s · Piezas terminadas desde el calentamiento.";
        if (observation.Snapshot.Time < output.Horizon) note += $" Observado hasta t = {Number(observation.Snapshot.Time)} s.";
        if (output.Horizon / output.Period > 10_000) note += " La tabla muestra los intervalos con salidas.";
        return new(new StackedPlot(bars, output.Horizon, output.WarmUp, "Piezas", TimeAxis: true), table,
            Notice(observation.Recording.CompletionsCutAt, note), legend);
    }

    private static CoursePage FlowPage(Observation observation)
    {
        var flow = CourseCharts.Flow(observation.Recording, observation.Project.Network);
        return new(flow, Table(["Origen", "Destino", "Piezas"], flow.Links.Select(link =>
            new[] { link.From, link.To, link.Count.ToString("N0") })),
            flow.Links.Count == 0 ? "Aún no hay transferencias." : "Transferencias completadas desde el inicio de la corrida.", []);
    }

    private static CoursePage DistancePage(Observation observation)
    {
        var distances = CourseCharts.Distances(observation.Snapshot, observation.Project.Network);
        return new(Bars(distances.Select(row => (row.Id, row.Metres)), "Metros"),
            Table(["Grupo", "Metros", "Viajes", "Metros por viaje"], distances.Select(row =>
                new[] { row.Id, Number(row.Metres), row.Trips.ToString("N0"), Number(row.MetresPerTrip) })),
            distances.Count == 0 ? "Esta planta no tiene transportadores ni operarios que caminan."
                : "Distancia de la corrida y viajes completados.", []);
    }

    private static CoursePage CostsPage(Observation observation)
    {
        var costs = observation.Costs;
        var rows = costs?.Rows ?? [];
        var note = costs is null ? "Configura costos en el inspector y ejecuta hasta después del calentamiento."
            : $"Período medido · Total {Number(costs.Total)} · Por pieza terminada {Number(costs.PerCompletedPart)}";
        if (observation.Summary is { CostTotal.Samples: > 1 } summary)
            note += $" · Media por réplica {ResultsViewModel.Format(summary.CostTotal, false, "")} · Por pieza {ResultsViewModel.Format(summary.CostPerPart, false, "")}";
        return new(Bars(rows.Select(row => (row.Id, row.Amount)), "Unidades de costo"), Table(["Elemento", "Costo", "Detalle"],
            rows.Select(row => new[] { row.Id, Number(row.Amount), row.Detail })), note, []);
    }

    private static StackedPlot Bars(IEnumerable<(string Id, double Value)> values, string axis)
    {
        var rows = values.Select((row, index) => new CourseBar(index, index + 1, row.Id,
            [(row.Value, "#1F6FB2", axis)])).ToArray();
        return new(rows, rows.Length, 0, axis, TimeAxis: false);
    }

    private static CourseTable Table(string[] headers, IEnumerable<string[]> rows) => new(headers, rows.ToArray());
    private static string Number(double value) => double.IsNaN(value) ? "—" : ResultPresentation.Number(value, CultureInfo.CurrentCulture);
    private static string TypeName(Observation observation, int id) =>
        observation.Project.Network.Types.FirstOrDefault(type => type.Type == id)?.Name ?? $"Tipo {id:N0}";
    private static string Notice(double? cut, string text) => cut is { } at
        ? $"Registro recortado en t = {Number(at)} s; se muestran los datos hasta ese instante.{(text.Length == 0 ? "" : " " + text)}"
        : text;
}
