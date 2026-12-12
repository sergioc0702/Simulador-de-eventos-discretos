using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using Simulador.Application.Execution;
using Simulador.Desktop.Commands;
using Simulador.Engine.Recording;
using Simulador.Model;
using Simulador.Infrastructure.Spreadsheets;

namespace Simulador.Desktop.ViewModels;

internal sealed record DiagnosticElement(string? Id, string Label);
internal sealed record DiagnosticEventRow(double Time, string Element, string Activity);
internal sealed record DiagnosticBreakpoint(RunBreakpoint Rule)
{
    public string Description => Rule.ElementId is { } id
        ? Rule.Condition is { } condition ? $"{id} · {condition}" : id
        : Rule.Condition ?? "";
}

internal sealed class RunDiagnosticsViewModel : ObservableObject
{
    private static readonly DiagnosticElement AnyElement = new(null, "Cualquier elemento");
    private readonly MainViewModel _owner;
    private readonly ObservableCollection<DiagnosticBreakpoint> _breakpoints = [];
    private NetworkDefinition? _listedNetwork;
    private RunDiagnosticsSnapshot? _snapshot;
    private DiagnosticElement _element = AnyElement;
    private DiagnosticBreakpoint? _selectedBreakpoint;
    private string _condition = "", _error = "";
    private bool _logEvents;

    internal RunDiagnosticsViewModel(MainViewModel owner)
    {
        _owner = owner;
        Breakpoints = new(_breakpoints);
        AddBreakpointCommand = new RelayCommand(Add, () => CanConfigure);
        RemoveBreakpointCommand = new RelayCommand(Remove, () => CanConfigure && SelectedBreakpoint is not null);
    }

    private Simulador.Engine.ConnectionReport? _connections;
    public Simulador.Engine.ConnectionReport? Connections
    {
        get => _connections;
        internal set
        {
            if (ReferenceEquals(value, _connections)) return;
            _connections = value;
            Raise(nameof(Connections));
            Raise(nameof(ConnectionSummary));
            Raise(nameof(ResourceSummary));
        }
    }
    public string ResourceSummary => Connections is not { } report ? "Avanza un evento para consultar recursos."
        : report.Resources.Count == 0 ? "La planta no contiene grupos de operarios ni recursos."
        : $"t = {report.Time:G6} s · {report.Resources.Sum(r => r.Waiting)} solicitudes en espera";
    public string ConnectionSummary => Connections is { } report
        ? $"t = {report.Time:G6} s · {report.Rows.Count(r => r.Since.HasValue)} rutas en espera. {report.Detail}"
        : "Avanza un evento para consultar las conexiones.";

    public bool CanConfigure => !_owner.IsBusy;
    public bool LogEvents { get => _logEvents; set => Set(ref _logEvents, value); }
    public IReadOnlyList<DiagnosticElement> ElementOptions { get; private set; } = [AnyElement];
    public DiagnosticElement Element { get => _element; set => Set(ref _element, value ?? AnyElement); }
    public string Condition { get => _condition; set => Set(ref _condition, value); }
    public string Error { get => _error; private set => Set(ref _error, value); }
    public ReadOnlyObservableCollection<DiagnosticBreakpoint> Breakpoints { get; }
    public DiagnosticBreakpoint? SelectedBreakpoint
    {
        get => _selectedBreakpoint;
        set
        {
            if (Set(ref _selectedBreakpoint, value)) CommandManager.InvalidateRequerySuggested();
        }
    }
    public ICommand AddBreakpointCommand { get; }
    public ICommand RemoveBreakpointCommand { get; }
    public IReadOnlyList<DiagnosticEventRow> Upcoming { get; private set; } = [];
    public IReadOnlyList<DiagnosticEventRow> Journal { get; private set; } = [];
    public bool HasJournal => Journal.Count > 0;
    internal static SpreadsheetTable JournalSpreadsheet(IReadOnlyList<DiagnosticEventRow> newestFirst)
    {
        var rows = new List<IReadOnlyList<object?>> { new object?[] { "Tiempo (s)", "Elemento", "Actividad" } };
        foreach (var entry in newestFirst.Reverse()) rows.Add([entry.Time, entry.Element, entry.Activity]);
        return new("Bitácora", rows);
    }

    public string AgendaText => !CanConfigure
        ? "Pausa la corrida para actualizar la agenda."
        : _snapshot is not { } snapshot ? "Ejecuta o avanza un evento para consultar la agenda."
        : snapshot.PendingCount == 0 ? "El calendario está vacío."
        : snapshot.PendingCount > Upcoming.Count
            ? $"Próximos {Upcoming.Count:N0} de {snapshot.PendingCount:N0} eventos · t = {Seconds(snapshot.Time)} s"
            : snapshot.PendingCount == 1 ? $"1 evento pendiente · t = {Seconds(snapshot.Time)} s"
        : $"{snapshot.PendingCount:N0} eventos pendientes · t = {Seconds(snapshot.Time)} s";
    public string JournalText => _snapshot is { DiscardedEventCount: > 0 } snapshot
        ? $"{Journal.Count:N0} recientes · {snapshot.DiscardedEventCount:N0} descartados"
        : Journal.Count == 1 ? "1 evento registrado"
        : Journal.Count > 1 ? $"{Journal.Count:N0} eventos registrados"
        : "Activa Registrar eventos y avanza la corrida para llenar la bitácora.";
    public string StopText => _snapshot is { Breakpoint: not null } current ? Describe(current) : "";

    internal void LoadElements()
    {
        var network = _owner.Project.Network;
        if (ReferenceEquals(network, _listedNetwork)) return;
        _listedNetwork = network;
        ElementOptions = [AnyElement, .. network.Nodes.Select(node => new DiagnosticElement(node.Id, node.Id))];
        Raise(nameof(ElementOptions));
        Element = AnyElement;
    }

    internal void BusyChanged()
    {
        Raise(nameof(CanConfigure));
        Raise(nameof(AgendaText));
    }

    internal void Configure(RunSession session) =>
        session.ConfigureDiagnostics(LogEvents, _breakpoints.Select(point => point.Rule).ToArray());

    internal void Show(RunDiagnosticsSnapshot? snapshot)
    {
        if (ReferenceEquals(snapshot, _snapshot)) return;
        _snapshot = snapshot;
        Upcoming = snapshot?.Upcoming.Select(Row).ToArray() ?? [];
        Journal = snapshot?.Events.Reverse().Select(Row).ToArray() ?? [];
        Raise(nameof(Upcoming)); Raise(nameof(Journal)); Raise(nameof(HasJournal)); Raise(nameof(AgendaText)); Raise(nameof(JournalText)); Raise(nameof(StopText));
    }

    internal void ResetProject()
    {
        Connections = null;
        _breakpoints.Clear();
        SelectedBreakpoint = null;
        Condition = "";
        Error = "";
        Show(null);
        if (_owner.DiagnosticsExpanded) LoadElements();
    }

    private void Add()
    {
        try
        {
            var rule = new RunBreakpoint(Element.Id, string.IsNullOrWhiteSpace(Condition) ? null : Condition.Trim());
            rule.Validate(_owner.Project.Network);
            if (_breakpoints.Any(point => point.Rule == rule)) throw new ArgumentException("Ese punto de parada ya está en la lista.");
            var point = new DiagnosticBreakpoint(rule);
            _breakpoints.Add(point);
            SelectedBreakpoint = point;
            Condition = "";
            Error = "";
        }
        catch (ArgumentException error) { Error = error.Message; }
    }

    private void Remove()
    {
        if (SelectedBreakpoint is not { } point) return;
        _breakpoints.Remove(point);
        SelectedBreakpoint = null;
        Error = "";
    }

    internal static string Describe(RunDiagnosticsSnapshot snapshot)
    {
        if (snapshot.Breakpoint is not { } hit) return "";
        var location = hit.Event.ElementId is { } element ? $" en «{element}»" : "";
        var message = $"Punto de parada{location} en t = {Seconds(hit.Event.Time)} s.";
        if (snapshot.EvaluationErrors.Count == 0) return message;
        return message + " " + string.Join(" ", snapshot.EvaluationErrors.Select(failure =>
            $"Se desactivó «{failure.Breakpoint.Condition}». {failure.Error}"));
    }

    private static string Seconds(double time) => time.ToString("G9", CultureInfo.CurrentCulture);
    private static DiagnosticEventRow Row(CalendarEntry entry) => new(entry.Time, entry.ElementId ?? "—", entry.Kind switch
    {
        CalendarEventKind.Arrival => "Llegada de piezas",
        CalendarEventKind.ProcessComplete => "Fin de proceso",
        CalendarEventKind.ProcessStageComplete => "Fin de etapa de proceso",
        CalendarEventKind.NodeMessage => "Mensaje recibido",
        CalendarEventKind.NodeTimer => "Temporizador",
        CalendarEventKind.SetupComplete => "Fin de preparación",
        CalendarEventKind.BatchDeadline => "Fin de espera del lote",
        CalendarEventKind.Failure => "Avería",
        CalendarEventKind.Repair => "Reparación",
        CalendarEventKind.ShiftStart => "Inicio de turno",
        CalendarEventKind.ShiftEnd => "Fin de turno",
        CalendarEventKind.ShiftPause => "Pausa del turno",
        CalendarEventKind.BeltReady => "Pieza al final de la cinta",
        CalendarEventKind.BeltRoom => "Espacio al inicio de la cinta",
        CalendarEventKind.BeltMotion => entry.Detail ?? "Avance de la cinta",
        CalendarEventKind.StorageReady => "Pieza lista en el almacén",
        CalendarEventKind.StorageOrder => entry.Detail ?? "Pedido de almacén",
        CalendarEventKind.OperatorArrival => "Llegada de operarios",
        CalendarEventKind.OperatorReturn => "Regreso de un operario",
        CalendarEventKind.OperatorDelivery => "Entrega de un operario",
        CalendarEventKind.VehicleArrival => "Llegada del vehículo",
        CalendarEventKind.VehicleLoaded => "Fin de carga",
        CalendarEventKind.ProcessToken => "Actividad de ficha",
        CalendarEventKind.VehicleUnloaded => "Fin de descarga",
        CalendarEventKind.AgvCharged => entry.Detail ?? "Fin de recarga de AGV",
        _ => "Evento de calendario"
    });
}
