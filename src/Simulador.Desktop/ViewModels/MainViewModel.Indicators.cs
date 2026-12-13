using System.Windows.Input;
using Simulador.Application;
using Simulador.Application.Execution;
using Simulador.Desktop.Commands;
using Simulador.Model;

namespace Simulador.Desktop.ViewModels;

public sealed record IndicatorCard(string Id, PlantIndicator? Data, bool Pinned, string Primary, string Secondary)
{
    internal static IndicatorCard Create(string id, PlantIndicator? data, bool pinned, DurationUnit unit = DurationUnit.Seconds)
    {
        if (data is null) return new(id, null, pinned, "Sin datos", "Sin tiempo medido");
        var window = data.Window;
        var state = data.Current;
        var rate = $"{window.Transferred:N0} · {data.Rate:0.##}/h";
        var time = double.IsFinite(data.MeanTime) ? unit.Display(data.MeanTime, "0.##") : "sin datos";
        var (primary, secondary) = window.Kind switch
        {
            FlowNodeKind.Sink => ($"Recibidas {rate}", $"Permanencia {time}"),
            FlowNodeKind.Queue => ($"Cola {state.Content} · media {window.MeanContent:0.##}", $"Espera {time}"),
            FlowNodeKind.Processor => ($"Uso {window.Utilization:P1}", $"Salidas {rate}"),
            FlowNodeKind.Operators or FlowNodeKind.Resource or FlowNodeKind.Transporters =>
                ($"Uso {window.Utilization:P1}", $"Ocupados {state.Content} · solicitudes {state.WaitingRequests}"),
            FlowNodeKind.Source => ($"Enviadas {rate}", $"Pendientes {state.Content}"),
            _ => ($"Salidas {rate}", $"Contenido {state.Content} · media {window.MeanContent:0.##}")
        };
        return new(id, data, pinned, primary, secondary);
    }
}

internal sealed partial class MainViewModel
{
    private IReadOnlyList<string> _pins => Project.Dashboard.Pins;
    private bool _showIndicators;
    public bool ShowIndicators
    {
        get => _showIndicators;
        set { if (Set(ref _showIndicators, value)) RefreshIndicators(); }
    }
    public bool IndicatorsVisible => IsRunMode && ShowIndicators;
    public IReadOnlyList<IndicatorCard> IndicatorCards { get; private set; } = [];
    public string PinCaption => _selectedId is { } id && _pins.Contains(id) ? "Desfijar" : "Fijar";
    public string IndicatorDetail { get; private set; } = "";
    public string IndicatorWindow { get; private set; } = "";
    public ICommand TogglePinCommand { get; }
    public ICommand ClearPinsCommand { get; }
    public bool HasMachineIndicator => IndicatorCards.Any(c => c.Id == _selectedId && c.Data?.Window.Kind == FlowNodeKind.Processor);
    private bool CanPin => _selectedIds.Count == 1 && Project.Network.Nodes.Any(n => n.Id == _selectedId && n is not WaypointNodeDefinition);

    private void TogglePin()
    {
        if (_selectedId is not { } id) return;
        CommitBoard(new(Project.Dashboard.Cards, _pins.Contains(id) ? _pins.Where(p => p != id) : _pins.Append(id), Project.Dashboard.Tabs));
    }

    private void RefreshIndicators()
    {
        if (_session is { } session) session.MonitorConnections = ShowDiagnostics || IndicatorsVisible;
        RefreshContextMetrics();
        RefreshBoard();
        Raise(nameof(IndicatorsVisible));
        if (!IndicatorsVisible && IndicatorCards.Count == 0) return;
        var ids = new List<string>();
        if (IndicatorsVisible)
        {
            if (CanPin) ids.Add(_selectedId!);
            var primary = ids.FirstOrDefault();
            ids.AddRange(_pins.Where(id => id != primary));
        }
        var data = _session?.Indicators(ids).ToDictionary(c => c.Window.Id);
        IndicatorCards = ids.Select(id => IndicatorCard.Create(id, data?.GetValueOrDefault(id), _pins.Contains(id), ProjectUnit)).ToArray();
        var selected = IndicatorCards.FirstOrDefault(c => c.Id == _selectedId)?.Data;
        var measured = IndicatorCards.FirstOrDefault()?.Data?.Seconds ?? Math.Max(0, (_session?.Now ?? 0) - Project.Run.WarmUp);
        var warmUp = Project.Run.WarmUp;
        IndicatorWindow = $"Réplica 1 · Calentamiento {ProjectUnit.Display(warmUp, "G5")} · Medidos {ProjectUnit.Display(measured)}";
        IndicatorDetail = !CanPin ? "Selecciona un equipo para ver sus indicadores."
            : selected is null ? "Sin datos. Avanza la corrida más allá del calentamiento."
            : Detail(selected);
        Raise(nameof(IndicatorCards)); Raise(nameof(IndicatorWindow)); Raise(nameof(IndicatorDetail));
        Raise(nameof(PinCaption)); Raise(nameof(HasMachineIndicator));
    }

    private string Detail(PlantIndicator data)
    {
        var node = data.Window;
        if (node.Kind is FlowNodeKind.Resource or FlowNodeKind.Transporters or FlowNodeKind.Operators)
            return $"{node.Id} · Ocupación media {node.MeanContent:0.##} · Uso {node.Utilization:P1} · {data.Current.WaitingRequests} solicitudes pendientes";
        var interval = double.IsFinite(data.IntervalRate) ? $"{data.IntervalRate:0.##}/h en {ProjectUnit.Display(data.IntervalSeconds, "G4")}" : "sin datos";
        var detail = $"{node.Id} · {node.Transferred:N0} {(node.Kind == FlowNodeKind.Sink ? "recibidas" : "enviadas")} · Acumulada {data.Rate:0.##}/h · Último intervalo completo {interval}";
        if (node.Kind == FlowNodeKind.Queue)
            detail += $" · Máximo desde el inicio {data.Current.MaxContent}";
        if (node.Kind == FlowNodeKind.Sink && Project.Run.Calendar is not null)
            detail += data.CalendarHour is { } hour
                ? $" · {hour:dd/MM HH:mm}–{hour.AddHours(1):HH:mm} · {data.CalendarCount} recibidas"
                : IsRunning ? " · Pausa para ver la hora de calendario" : " · Sin hora completa registrada";
        if (data.States.Count > 0)
            detail += "\n" + string.Join(" · ", data.States.Where(s => s.Fraction > 0).Select(s => $"{s.Key.Label} {s.Fraction:P1}"));
        if (_session?.Connections is { } report && data.Current.IsBlocked && report.Time == Project.Run.WarmUp + data.Seconds)
        {
            var blocked = report.Rows.Where(r => r.From == node.Id && r.Since.HasValue);
            foreach (var row in blocked.Take(3)) detail += $" · {row.To} ({row.Status}, desde {ProjectUnit.Display(row.Since!.Value, "G5")})";
        }
        return detail;
    }
}
