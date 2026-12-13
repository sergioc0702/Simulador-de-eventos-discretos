using Simulador.Application;
using Simulador.Model;

namespace Simulador.Desktop.ViewModels;

internal sealed partial class MainViewModel
{
    private string _activeBoard = DashboardSettings.DefaultTab;
    private string? _renderedTab;
    public IReadOnlyList<string> BoardTabs => Project.Dashboard.Tabs;
    public string ActiveBoard
    {
        get => BoardTabs.Contains(_activeBoard) ? _activeBoard : BoardTabs[0];
        set
        {
            if (!BoardTabs.Contains(value) || value == _activeBoard) return;
            _activeBoard = value;
            RefreshBoard();
        }
    }

    private IEnumerable<DashboardCard> ActiveCards() => Project.Dashboard.Cards.Where(c => c.Tab == ActiveBoard);
    private void SaveCards(IEnumerable<DashboardCard> cards) => CommitBoard(new(cards, _pins, BoardTabs));

    internal IEnumerable<DashboardChart> ChartOptions(string id, string metric)
    {
        var node = Project.Network.Nodes.FirstOrDefault(n => n.Id == id);
        return node == null ? [] : Enum.GetValues<DashboardChart>().Where(chart => DashboardSettings.Supports(node, metric, chart));
    }

    internal void StyleCard(DashboardCard card, DashboardChart chart, int height)
    {
        height = Math.Clamp(height, 72, 300);
        if (card.Missing || !ChartOptions(card.NodeId, card.Metric).Contains(chart) ||
            (chart == card.Chart && height == card.Height)) return;
        SaveCards(Project.Dashboard.Cards.Select(c => ReferenceEquals(c, card) ? c with { Chart = chart, Height = height } : c));
    }

    internal void CreateBoard(string name, string? template = null)
    {
        name = name.Trim();
        var tabs = BoardTabs.Append(name).ToArray();
        var cards = Project.Dashboard.Cards.ToList();
        int before = cards.Count;
        foreach (var node in Project.Network.Nodes)
        {
            void Include(string key, DashboardChart chart)
            {
                var metric = DashboardSettings.Options(node).FirstOrDefault(m => m.Key == key);
                if (metric != null) cards.Add(new(node.Id, key, metric.Label, Tab: name, Chart: chart));
            }
            switch (template)
            {
                case "Producción" when node is SinkNodeDefinition:
                    Include("Count", DashboardChart.Line);
                    Include("Rate", DashboardChart.Bars);
                    Include("Time", DashboardChart.Value);
                    break;
                case "Recursos": Include("Use", DashboardChart.Ring); break;
                case "Cuellos de botella" when node is QueueNodeDefinition:
                    Include("Mean", DashboardChart.Line);
                    Include("Time", DashboardChart.Value);
                    break;
                case "Cuellos de botella" when node is ProcessorNodeDefinition:
                    Include("Blocked", DashboardChart.Ring);
                    break;
            }
        }
        if (template != null && before == cards.Count)
            throw new ArgumentException("La planta no tiene equipos compatibles con esta plantilla.");
        CommitBoard(new(cards, _pins, tabs));
        ActiveBoard = name;
    }

    internal void RenameBoard(string name)
    {
        var old = ActiveBoard;
        name = name.Trim();
        if (old == name) return;
        CommitBoard(new(Project.Dashboard.Cards.Select(c => c.Tab == old ? c with { Tab = name } : c),
            _pins, BoardTabs.Select(t => t == old ? name : t)));
        ActiveBoard = name;
    }

    internal void RemoveBoard()
    {
        if (BoardTabs.Count < 2) return;
        var old = ActiveBoard;
        CommitBoard(new(Project.Dashboard.Cards.Where(c => c.Tab != old), _pins, BoardTabs.Where(t => t != old)));
    }
}
