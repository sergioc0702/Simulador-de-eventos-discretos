using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Simulador.Desktop.ViewModels;

namespace Simulador.Desktop;

public partial class MainWindow
{
    private void ChooseMetric(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = (Button)sender, Placement = PlacementMode.Bottom };
        var selected = _viewModel.SelectedNodeId;
        foreach (var metric in _viewModel.AvailableMetrics())
        {
            var item = new MenuItem { Header = metric.Label };
            item.Click += (_, _) =>
            {
                if (selected == _viewModel.SelectedNodeId) _viewModel.AddCard(metric.Key);
            };
            menu.Items.Add(item);
        }
        if (menu.Items.Count == 0)
            menu.Items.Add(new MenuItem { Header = "Selecciona otro equipo para añadir métricas", IsEnabled = false });
        menu.IsOpen = true;
    }

    private void ChangeCard(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: CardReading row, Tag: string action })
            _viewModel.EditCard(row.Card, action switch { "-1" => -1, "1" => 1, _ => 0 });
    }

    private void TitleKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter && e.Key != Key.Escape) return;
        if (e.Key == Key.Escape) ((TextBox)sender).GetBindingExpression(TextBox.TextProperty)?.UpdateTarget();
        e.Handled = true;
        AddDashboardCard.Focus();
    }

    private void RenameCard(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (sender is not TextBox { DataContext: CardReading row } box) return;
        if (box.IsVisible) _viewModel.EditCard(row.Card, title: box.Text);
        box.GetBindingExpression(TextBox.TextProperty)?.UpdateTarget();
    }
}
