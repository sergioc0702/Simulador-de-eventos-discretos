using Simulador.Application;
using Simulador.Desktop.Controls;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Simulador.Desktop.ViewModels;

namespace Simulador.Desktop;

public partial class MainWindow
{
    private static ContextMenu Popup(object sender) =>
        new() { PlacementTarget = (Button)sender, Placement = PlacementMode.Bottom };

    private static string ChartLabel(DashboardChart chart) => chart switch
    {
        DashboardChart.Line => "Línea", DashboardChart.Bars => "Barras",
        DashboardChart.Histogram => "Histograma", DashboardChart.Ring => "Circular", _ => "Solo valor"
    };

    private void ScrollBoardTab(object sender, SelectionChangedEventArgs args)
    {
        if (sender is ListBox { SelectedItem: { } item } list) list.ScrollIntoView(item);
    }

    private void NewBoardMenu(object sender, RoutedEventArgs e)
    {
        var menu = Popup(sender);
        Add(menu, "Tablero en blanco…", () => new PlanInputWindow(this, "Nuevo tablero", "Nombre", 40,
            name => _viewModel.CreateBoard(name)).ShowDialog());
        menu.Items.Add(new Separator());
        foreach (var template in new[] { "Producción", "Recursos", "Cuellos de botella" })
            Add(menu, template, () =>
            {
                var name = template;
                for (var i = 2; _viewModel.BoardTabs.Contains(name, StringComparer.OrdinalIgnoreCase); i++)
                    name = $"{template} {i}";
                _viewModel.CreateBoard(name, template);
            });
        menu.IsOpen = true;
    }

    private void BoardTools(object sender, RoutedEventArgs e)
    {
        var menu = Popup(sender);
        Add(menu, "Cambiar nombre…", () => new PlanInputWindow(this, "Cambiar nombre", "Nombre del tablero", 40,
            _viewModel.RenameBoard).ShowDialog());
        Add(menu, "Exportar informe HTML…", () => ExportBoard(null), _viewModel.CardValues.Count > 0);
        Add(menu, "Eliminar pestaña…", () =>
        {
            if (MessageBox.Show(this, $"¿Eliminar {_viewModel.ActiveBoard} y sus tarjetas?", "Eliminar pestaña",
                MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes)
                _viewModel.RemoveBoard();
        }, _viewModel.BoardTabs.Count > 1);
        menu.IsOpen = true;
    }

    private void ChooseMetric(object sender, RoutedEventArgs e)
    {
        var menu = Popup(sender);
        var id = _viewModel.SelectedNodeId;
        foreach (var metric in _viewModel.AvailableMetrics())
        {
            var charts = _viewModel.ChartOptions(id!, metric.Key).ToArray();
            void Choose(DashboardChart chart)
            {
                if (id == _viewModel.SelectedNodeId) _viewModel.AddCard(metric.Key, chart);
            }
            if (charts.Length == 1) Add(menu, metric.Label, () => Choose(DashboardChart.Value));
            else
            {
                var group = new MenuItem { Header = metric.Label };
                foreach (var chart in charts) Add(group, ChartLabel(chart), () => Choose(chart));
                menu.Items.Add(group);
            }
        }
        if (menu.Items.Count == 0)
            menu.Items.Add(new MenuItem { Header = "Selecciona otro equipo para añadir métricas", IsEnabled = false });
        menu.IsOpen = true;
    }

    private void CardTools(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: CardReading row }) return;
        var menu = Popup(sender);
        var card = row.Card;
        if (!card.Missing)
        {
            foreach (var chart in _viewModel.ChartOptions(card.NodeId, card.Metric))
                Add(menu, ChartLabel(chart), () => _viewModel.StyleCard(card, chart, card.Height), chart != card.Chart);
            menu.Items.Add(new Separator());
            Add(menu, "Guardar imagen PNG…", () => ExportBoard(row));
        }
        Add(menu, "Subir", () => _viewModel.EditCard(card, -1));
        Add(menu, "Bajar", () => _viewModel.EditCard(card, 1));
        Add(menu, "Quitar tarjeta", () => _viewModel.EditCard(card));
        menu.IsOpen = true;
    }

    private void MoveTile(object sender, DragCompletedEventArgs e)
    {
        if (e.Canceled || sender is not Thumb { DataContext: CardReading row }) return;
        var y = Mouse.GetPosition(BoardItems).Y;
        var from = BoardItems.Items.IndexOf(row);
        if (from < 0) return;
        var to = 0;
        for (int i = 1; i < BoardItems.Items.Count; i++)
            if (BoardItems.ItemContainerGenerator.ContainerFromIndex(i) is FrameworkElement tile &&
                tile.TranslatePoint(new Point(), BoardItems).Y <= y) to = i;
        if (to != from) _viewModel.EditCard(row.Card, to - from);
    }

    private void SizeTile(object sender, DragDeltaEventArgs e)
    {
        if (sender is Thumb { Parent: StackPanel panel } && panel.Children[0] is DashboardPlot plot)
            plot.SetCurrentValue(HeightProperty, Math.Clamp(plot.ActualHeight + e.VerticalChange, 72, 300));
    }

    private void FinishSizing(object sender, DragCompletedEventArgs e)
    {
        if (sender is not Thumb { Parent: StackPanel panel, DataContext: CardReading row } ||
            panel.Children[0] is not DashboardPlot plot) return;
        if (!e.Canceled) _viewModel.StyleCard(row.Card, row.Card.Chart, (int)Math.Round(plot.Height));
        plot.GetBindingExpression(HeightProperty)?.UpdateTarget();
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
