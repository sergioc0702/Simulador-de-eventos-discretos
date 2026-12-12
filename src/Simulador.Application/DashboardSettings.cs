using Simulador.Model;

namespace Simulador.Application;

public sealed record DashboardCard(string NodeId, string Metric, string Title, bool Missing = false);
public sealed record DashboardMetric(string Key, string Label);

public sealed class DashboardSettings
{
    public static DashboardSettings Empty { get; } = new([], []);
    public IReadOnlyList<DashboardCard> Cards { get; }
    public IReadOnlyList<string> Pins { get; }
    public bool HasContent => Cards.Count + Pins.Count > 0;

    public DashboardSettings(IEnumerable<DashboardCard> cards, IEnumerable<string> pins)
    {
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
        if (pool) yield return new("Requests", "Solicitudes pendientes");
    }

    public void Validate(SimulationProject project)
    {
        if (!HasContent) return;
        var nodes = project.Network.Nodes.Where(n => n is not WaypointNodeDefinition).ToDictionary(n => n.Id);
        if (Pins.Any(id => id is null || !nodes.ContainsKey(id)) || Pins.Distinct().Count() != Pins.Count)
            throw new ArgumentException("Indicador fijado repetido o sin equipo.");
        var seen = new HashSet<(string, string)>();
        foreach (var card in Cards)
        {
            if (card is null || string.IsNullOrWhiteSpace(card.NodeId) || string.IsNullOrWhiteSpace(card.Title)
                || card.Title.Length > 80 || string.IsNullOrWhiteSpace(card.Metric))
                throw new ArgumentException("Tarjeta de tablero incompleta o título demasiado largo.");
            if (!card.Missing && (!nodes.TryGetValue(card.NodeId, out var node)
                || !Options(node).Any(m => m.Key == card.Metric) || !seen.Add((card.NodeId, card.Metric))))
                throw new ArgumentException($"Indicador incompatible o repetido para {card.NodeId}.");
        }
    }
}
