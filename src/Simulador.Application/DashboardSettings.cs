using Simulador.Model;

namespace Simulador.Application;

public enum DashboardChart { Value, Line, Bars, Ring, Histogram }
public sealed record DashboardCard(string NodeId, string Metric, string Title, bool Missing = false,
    string Tab = DashboardSettings.DefaultTab, DashboardChart Chart = DashboardChart.Value, int Height = 94);
public sealed record DashboardMetric(string Key, string Label);

public sealed class DashboardSettings
{
    public static DashboardSettings Empty { get; } = new([], []);
    public IReadOnlyList<DashboardCard> Cards { get; }
    public IReadOnlyList<string> Pins { get; }
    public const string DefaultTab = "Mi tablero";
    public IReadOnlyList<string> Tabs { get; }
    public bool Advanced => Tabs.Count != 1 || Tabs[0] != DefaultTab ||
        Cards.Any(c => c is not null && (c.Chart != DashboardChart.Value || c.Height != 94 || c.Metric == "Blocked"));
    public bool HasContent => Cards.Count + Pins.Count > 0 || Advanced;

    public DashboardSettings(IEnumerable<DashboardCard> cards, IEnumerable<string> pins, IEnumerable<string>? tabs = null)
    {
        Tabs = Array.AsReadOnly(tabs?.ToArray() ?? [DefaultTab]);
        Cards = Array.AsReadOnly(cards.ToArray());
        Pins = Array.AsReadOnly(pins.ToArray());
    }

    public static IEnumerable<DashboardMetric> Options(FlowNodeDefinition node)
    {
        if (node is WaypointNodeDefinition) yield break;
        bool pool = node is OperatorPoolNodeDefinition or TransporterPoolNodeDefinition or ResourceNodeDefinition;
        if (!pool)
        {
            yield return new("Count", node is SinkNodeDefinition ? "Piezas recibidas" : "Salidas");
            yield return new("Rate", "Tasa acumulada por hora");
            yield return new("Interval", "Tasa del último intervalo por hora");
        }
        if (node is SinkNodeDefinition or QueueNodeDefinition)
            yield return new("Time", node is SinkNodeDefinition ? "Permanencia media" : "Espera media");
        if (node is SinkNodeDefinition) yield break;
        yield return new("Content", pool ? "Ocupados" : "Contenido actual");
        yield return new("Mean", pool ? "Ocupación media" : "Contenido medio");
        if (pool || node is ProcessorNodeDefinition) yield return new("Use", "Utilización");
        if (node is ProcessorNodeDefinition) yield return new("Blocked", "Tiempo bloqueado");
        if (pool) yield return new("Requests", "Solicitudes pendientes");
    }

    public static bool Supports(FlowNodeDefinition node, string metric, DashboardChart chart) => chart switch
    {
        DashboardChart.Value => true,
        DashboardChart.Ring => metric is "Use" or "Blocked",
        DashboardChart.Bars or DashboardChart.Line or DashboardChart.Histogram =>
            metric is "Count" or "Rate" or "Interval" or "Use" ||
            (metric == "Mean" && NodeKinds.HoldsParts(NodeKinds.Of(node))),
        _ => false
    };

    public void Validate(SimulationProject project)
    {
        if (!HasContent) return;
        var nodes = project.Network.Nodes.Where(n => n is not WaypointNodeDefinition).ToDictionary(n => n.Id);
        if (Pins.Any(id => id is null || !nodes.ContainsKey(id)) || Pins.Distinct().Count() != Pins.Count)
            throw new ArgumentException("Indicador fijado repetido o sin equipo.");
        if (Tabs.Count == 0 || Tabs.Any(t => string.IsNullOrWhiteSpace(t) || t.Length > 40 || t.Trim() != t) ||
            Tabs.Distinct(StringComparer.OrdinalIgnoreCase).Count() != Tabs.Count)
            throw new ArgumentException("Cada pestaña necesita un nombre único de hasta 40 caracteres.");
        var seen = new HashSet<(string, string, string)>();
        foreach (var card in Cards)
        {
            if (card is null || !Tabs.Contains(card.Tab) || !Enum.IsDefined(card.Chart) || card.Height is < 72 or > 300 || string.IsNullOrWhiteSpace(card.NodeId) || string.IsNullOrWhiteSpace(card.Title)
                || card.Title.Length > 80 || string.IsNullOrWhiteSpace(card.Metric))
                throw new ArgumentException("Tarjeta de tablero incompleta o título demasiado largo.");
            if (!card.Missing && (!nodes.TryGetValue(card.NodeId, out var node)
                || !Options(node).Any(m => m.Key == card.Metric) || !Supports(node, card.Metric, card.Chart)
                || !seen.Add((card.Tab, card.NodeId, card.Metric))))
                throw new ArgumentException($"Indicador incompatible o repetido para {card.NodeId}.");
        }
    }
}
