using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Simulador.Application.Editing;
using Simulador.Model;

namespace Simulador.Desktop.Controls;

public partial class StorageOrdersWindow : Window
{
    private readonly ObservableCollection<OrderDraft> drafts;
    internal StoragePickPlan Plan { get; private set; }

    internal StorageOrdersWindow(StoragePickPlan plan)
    {
        InitializeComponent();
        Plan = plan;
        drafts = new(plan.Orders.Select(order => new OrderDraft
        {
            Name = order.Name,
            Time = order.Time.ToString("R", CultureInfo.CurrentCulture),
            Type = order.Type?.ToString(CultureInfo.InvariantCulture) ?? "",
            Quantity = order.Quantity.ToString(CultureInfo.InvariantCulture)
        }));
        Orders.ItemsSource = drafts;
    }

    private void Add(object sender, RoutedEventArgs e)
    {
        var order = new OrderDraft();
        drafts.Add(order);
        Orders.SelectedItem = order;
        Orders.ScrollIntoView(order);
        Orders.CurrentCell = new DataGridCellInfo(order, Orders.Columns[0]);
        Orders.Focus();
        Orders.BeginEdit();
    }

    private void Remove(object sender, RoutedEventArgs e)
    {
        if (Orders.SelectedItem is not OrderDraft order) return;
        Orders.CancelEdit(DataGridEditingUnit.Cell);
        Orders.CancelEdit(DataGridEditingUnit.Row);
        drafts.Remove(order);
    }

    private void Apply(object sender, RoutedEventArgs e)
    {
        if (!Orders.CommitEdit(DataGridEditingUnit.Cell, true) || !Orders.CommitEdit(DataGridEditingUnit.Row, true)) return;
        try
        {
            Plan = new(drafts.Select(order => new StorageOrderDefinition(order.Name.Trim(),
                EditorNumber.Duration(order.Time, "Tiempo del pedido"),
                string.IsNullOrWhiteSpace(order.Type) ? null : EditorNumber.Int(order.Type.Trim(), "Tipo de producto"),
                EditorNumber.Int(order.Quantity.Trim(), "Cantidad"))));
            DialogResult = true;
        }
        catch (ArgumentException error) { ErrorMessage.Text = error.Message; }
    }

    private sealed class OrderDraft
    {
        public string Name { get; set; } = "";
        public string Time { get; set; } = "0";
        public string Type { get; set; } = "";
        public string Quantity { get; set; } = "1";
    }
}
