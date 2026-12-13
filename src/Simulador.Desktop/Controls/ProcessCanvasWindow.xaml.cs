using System.Windows;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Simulador.Application;

namespace Simulador.Desktop.Controls;

public partial class ProcessCanvasWindow : Window
{
    private readonly MainViewModel _owner;
    private readonly ProcessCanvasDraft _draft;
    private ProcessFlowDraft? Flow => Flows.SelectedItem as ProcessFlowDraft;

    internal ProcessCanvasWindow(MainViewModel owner)
    {
        InitializeComponent();
        _owner = owner;
        DurationBox.SetUnit(this, owner.ProjectUnit);
        StartLabel.Text = $"Inicio ({owner.ProjectUnit.Symbol()})";
        Title += $" · Tiempos en {owner.ProjectUnit.Symbol()}";
        DataContext = _draft = new ProcessCanvasDraft(owner.Project);
        Flows.SelectionChanged += (_, _) => UpdateActions();
        Cards.SelectionChanged += (_, _) => UpdateActions();
        Flows.SelectedIndex = _draft.Flows.Count > 0 ? 0 : -1;
        UpdateActions();
    }

    private void UpdateActions()
    {
        RemoveFlowButton.IsEnabled = Flow is not null;
        var index = Cards.SelectedIndex;
        MoveUpButton.IsEnabled = index > 0;
        MoveDownButton.IsEnabled = index >= 0 && index < Cards.Items.Count - 1;
        RemoveCardButton.IsEnabled = index >= 0;
    }

    private void NewFlow(object sender, RoutedEventArgs e)
    {
        Flows.SelectedItem = _draft.AddFlow();
        FlowName.Focus();
        FlowName.SelectAll();
    }

    private void RemoveFlow(object sender, RoutedEventArgs e)
    {
        if (Flow is not { } flow) return;
        var index = Flows.SelectedIndex;
        _draft.Flows.Remove(flow);
        Flows.SelectedIndex = Math.Min(index, _draft.Flows.Count - 1);
    }

    private void Add(ProcessActivity activity)
    {
        if (Flow is not { } flow) return;
        var card = flow.Add(activity);
        Cards.SelectedItem = card;
        Cards.ScrollIntoView(card);
    }

    private void AddTake(object sender, RoutedEventArgs e) => Add(new TakeResource(_draft.Resources.FirstOrDefault() ?? "", 1));
    private void AddReturn(object sender, RoutedEventArgs e) => Add(new ReturnResource(_draft.Resources.FirstOrDefault() ?? ""));
    private void AddDelay(object sender, RoutedEventArgs e) => Add(new ProcessDelay(1));
    private void AddCall(object sender, RoutedEventArgs e) => Add(new CallProcess(
        _draft.Flows.FirstOrDefault(flow => flow != Flow && string.IsNullOrWhiteSpace(flow.StartAt))?.Name ?? ""));

    private void RemoveCard(object sender, RoutedEventArgs e)
    {
        if (Flow is not { } flow || Cards.SelectedItem is not ProcessCardDraft card) return;
        var index = Cards.SelectedIndex;
        flow.Cards.Remove(card);
        Cards.SelectedIndex = Math.Min(index, flow.Cards.Count - 1);
    }

    private void MoveUp(object sender, RoutedEventArgs e) => MoveCard(-1);
    private void MoveDown(object sender, RoutedEventArgs e) => MoveCard(1);

    private void MoveCard(int offset)
    {
        var index = Cards.SelectedIndex;
        if (Flow is not { } flow || index < 0 || index + offset < 0 || index + offset >= flow.Cards.Count) return;
        flow.Cards.Move(index, index + offset);
        Cards.SelectedIndex = index + offset;
        Cards.ScrollIntoView(Cards.SelectedItem);
        UpdateActions();
    }

    private void Apply(object sender, RoutedEventArgs e)
    {
        try
        {
            _owner.ApplyProcessFlows(_draft.Build());
            DialogResult = true;
        }
        catch (ArgumentException error) { ErrorMessage.Text = error.Message; }
    }
}
