using Simulador.Application;
using Simulador.Model;
using Simulador.Application.Execution;

namespace Simulador.Desktop.ViewModels;

internal sealed class CardReading(DashboardCard card) : ObservableObject
{
    public DashboardCard Card { get; } = card;
    private string _value = "Sin datos";
    public string Value { get => _value; private set => Set(ref _value, value); }

    internal void Update(PlantIndicator? data, DurationUnit unit = DurationUnit.Seconds)
    {
        Value = Card.Missing ? "Objeto eliminado" : data is null ? "Sin datos" : Card.Metric switch
        {
            "Rate" => $"{data.Rate:0.##}/h",
            "Interval" when double.IsFinite(data.IntervalRate) => $"{data.IntervalRate:0.##}/h",
            "Count" => $"{data.Window.Transferred:N0}",
            "Use" => $"{data.Window.Utilization:P1}",
            "Content" => $"{data.Current.Content:N0}",
            "Mean" => $"{data.Window.MeanContent:0.##}",
            "Requests" => $"{data.Current.WaitingRequests:N0}",
            "Time" when double.IsFinite(data.MeanTime) => unit.Display(data.MeanTime, "0.##"),
            _ => "Sin datos"
        };
    }
}

internal sealed partial class MainViewModel
{
    private bool _dashboardExpanded;
    private DashboardSettings? _displayedBoard;
    public bool DashboardExpanded
    {
        get => _dashboardExpanded;
        set
        {
            if (!Set(ref _dashboardExpanded, value)) return;
            if (value) LiveInspector = false;
            if (value) { LiveChartsExpanded = false; DiagnosticsExpanded = false; }
            RefreshBoard();
        }
    }
    public bool ShowDashboard => IsRunMode && DashboardExpanded;
    public IReadOnlyList<CardReading> CardValues { get; private set; } = [];
    public string BoardCaption => $"Réplica 1 · Medidos {ProjectUnit.Display(Math.Max(0, (_session?.Now ?? 0) - Project.Run.WarmUp))}";
    public string BoardButton => CanPin ? $"+ Añadir de {_selectedId}" : "Selecciona un equipo en la planta";
    public IEnumerable<DashboardMetric> AvailableMetrics()
    {
        if (!CanPin) return [];
        return DashboardSettings.Options(Project.Network.Nodes.First(n => n.Id == _selectedId))
            .Where(m => !Project.Dashboard.Cards.Any(c => !c.Missing && c.NodeId == _selectedId && c.Metric == m.Key));
    }

    public void AddCard(string key)
    {
        if (AvailableMetrics().FirstOrDefault(m => m.Key == key) is not { } metric) return;
        CommitBoard(new(Project.Dashboard.Cards.Append(new(_selectedId!, key, metric.Label)), _pins));
        DashboardExpanded = true;
    }

    public void EditCard(DashboardCard card, int offset = 0, string? title = null)
    {
        var cards = Project.Dashboard.Cards.ToList();
        int index = cards.FindIndex(c => ReferenceEquals(c, card));
        if (index < 0) return;
        if (title != null)
        {
            if (string.IsNullOrWhiteSpace(title) || title.Trim() == card.Title || title.Trim().Length > 80) return;
            cards[index] = card with { Title = title.Trim() };
        }
        else if (offset == 0) cards.RemoveAt(index);
        else if (index + offset >= 0 && index + offset < cards.Count)
        {
            cards.RemoveAt(index);
            cards.Insert(index + offset, card);
        }
        else return;
        CommitBoard(new(cards, _pins));
    }

    private void CommitBoard(DashboardSettings settings)
    {
        if (IsBusy && !IsRunning) return;
        _editor.SetDashboard(settings);
        BoardChanged();
    }

    private void BoardChanged()
    {
        RefreshTitle();
        RefreshIndicators();
    }

    private void RefreshBoard()
    {
        Raise(nameof(ShowDashboard));
        if (!ShowDashboard)
        {
            if (_displayedBoard != null)
            {
                _displayedBoard = null;
                CardValues = [];
                Raise(nameof(CardValues));
            }
            return;
        }
        var board = Project.Dashboard;
        if (_displayedBoard != board)
        {
            _displayedBoard = board;
            CardValues = board.Cards.Select(c => new CardReading(c)).ToArray();
            Raise(nameof(CardValues));
        }
        Raise(nameof(BoardCaption));
        Raise(nameof(BoardButton));
        var ids = board.Cards.Where(c => !c.Missing).Select(c => c.NodeId).Distinct().ToArray();
        var data = _session?.Indicators(ids).ToDictionary(c => c.Window.Id);
        foreach (var reading in CardValues) reading.Update(data?.GetValueOrDefault(reading.Card.NodeId), ProjectUnit);
    }
}
