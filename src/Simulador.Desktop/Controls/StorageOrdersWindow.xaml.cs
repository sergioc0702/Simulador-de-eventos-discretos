using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Model;

namespace Simulador.Desktop.Controls;

public partial class StorageOrdersWindow : Window
{
    private readonly ObservableCollection<OrderDraft> drafts;
    internal StoragePickPlan Plan { get; private set; }

    private readonly DurationUnit _unit;
    internal StorageOrdersWindow(StoragePickPlan plan, DurationUnit unit = DurationUnit.Seconds)
    {
        InitializeComponent();
        _unit = unit;
        Orders.Columns[1].Header = $"Tiempo ({unit.Symbol()})";
        Plan = plan;
        drafts = new(plan.Orders.Select(order => new OrderDraft
        {
            Name = order.Name,
            Time = (order.Time / unit.Scale()).ToString("R", CultureInfo.CurrentCulture),
            Type = order.Type?.ToString(CultureInfo.InvariantCulture) ?? "",
            Quantity = order.Quantity.ToString(CultureInfo.InvariantCulture)
        }));
        Orders.ItemsSource = drafts;
    }

    private void Add(object sender, RoutedEventArgs e)
    {
        ErrorMessage.Text = "";
        var order = new OrderDraft();
        drafts.Add(order);
        DraftTable.EditCell(Orders, order, 0);
    }

    private void Remove(object sender, RoutedEventArgs e)
    {
        if (Orders.SelectedItem is not OrderDraft order) return;
        Orders.CancelEdit(DataGridEditingUnit.Cell);
        Orders.CancelEdit(DataGridEditingUnit.Row);
        drafts.Remove(order);
        ErrorMessage.Text = "";
        if (drafts.Count == 0) AddButton.Focus();
    }

    private void Apply(object sender, RoutedEventArgs e)
    {
        if (!Orders.CommitEdit(DataGridEditingUnit.Cell, true) || !Orders.CommitEdit(DataGridEditingUnit.Row, true))
        {
            ErrorMessage.Text = "Corrige la celda en edición y vuelve a aceptar los pedidos.";
            return;
        }
        try
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Plan = new(drafts.Select(order => new StorageOrderDefinition(DraftTable.ReadName(Orders, order, order.Name, names),
                DraftTable.ReadCell(Orders, order, 1, () => EditorNumber.DurationIn(order.Time, "Tiempo del pedido", _unit)),
                string.IsNullOrWhiteSpace(order.Type) ? null :
                    DraftTable.ReadCell(Orders, order, 2, () => ReadType(order.Type)),
                DraftTable.ReadCell(Orders, order, 3, () => ReadQuantity(order.Quantity)))));
            DialogResult = true;
        }
        catch (ArgumentException error) { ErrorMessage.Text = error.Message; }
    }

    private static int ReadType(string text)
    {
        var value = EditorNumber.Int(text, "Tipo de producto");
        if (value < 1) throw new ArgumentException("Escribe un tipo de producto positivo o deja la celda vacía para aceptar cualquiera.");
        return value;
    }

    private static int ReadQuantity(string text)
    {
        var value = EditorNumber.Int(text, "Cantidad");
        if (value is < 1 or > StoragePickPlan.MaxQuantity)
            throw new ArgumentException($"Escribe una cantidad de 1 a {StoragePickPlan.MaxQuantity:N0} piezas.");
        return value;
    }

    private void ClearError(object sender, DataGridCellEditEndingEventArgs e) => ErrorMessage.Text = "";

    private sealed class OrderDraft
    {
        public string Name { get; set; } = "";
        public string Time { get; set; } = "0";
        public string Type { get; set; } = "";
        public string Quantity { get; set; } = "1";
    }
}
