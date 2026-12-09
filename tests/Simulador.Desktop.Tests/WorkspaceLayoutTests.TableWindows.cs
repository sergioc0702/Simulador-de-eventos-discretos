using System.Windows;
using System.Windows.Controls;
using Simulador.Desktop.Controls;
using Simulador.Engine;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed partial class WorkspaceLayoutTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task TableEditorMakesTheFirstRowImmediatelyEditable(bool isBelt) => OnDesktop(() =>
    {
        Window window = isBelt ? new ConveyorPointsWindow(10, []) : new StorageOrdersWindow(new([]));
        ShowTableWindow(window);
        try
        {
            var grid = Control<DataGrid>(window, isBelt ? "Points" : "Orders");
            var remove = Descendants<Button>(window).Single(button => button.Content is string label && label.StartsWith("Quitar"));
            Assert.False(remove.IsEnabled);
            var empty = Control<FrameworkElement>(window, "EmptyState");
            Assert.True(empty.IsVisible);

            var add = Descendants<Button>(window).Single(button => button.IsVisible && button.Content is string label && label.StartsWith("Agregar"));
            add.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Flush();
            var first = Assert.Single(grid.Items.Cast<object>());
            Assert.Same(first, grid.SelectedItem);
            var editor = Assert.IsType<TextBox>(grid.Columns[0].GetCellContent(first));
            Assert.True(editor.IsKeyboardFocusWithin);
            Assert.True(remove.IsEnabled);
            Assert.False(empty.IsVisible);
            editor.Text = "Control A";

            grid.UnselectAll();
            Flush();
            Assert.False(remove.IsEnabled);
            grid.SelectedItem = first;
            Flush();
            remove.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Flush();
            Assert.Empty(grid.Items);
            Assert.True(empty.IsVisible);
            Assert.False(remove.IsEnabled);
        }
        finally { window.Close(); }
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task TableEditorReturnsToTheInvalidNumericCell(bool isBelt) => OnDesktop(() =>
    {
        var plan = new StoragePickPlan([new("Turno A", 2, null, 3)]);
        Window window = isBelt
            ? new ConveyorPointsWindow(10, [new("Sensor A", 2, 0)])
            : new StorageOrdersWindow(plan);
        ShowTableWindow(window);
        try
        {
            var grid = Control<DataGrid>(window, isBelt ? "Points" : "Orders");
            var apply = Descendants<Button>(window).Single(button => button.Style == window.FindResource("PrimaryButton"));
            grid.SelectedIndex = 0;
            grid.CurrentCell = new DataGridCellInfo(grid.SelectedItem, grid.Columns[1]);
            grid.Focus();
            Assert.True(grid.BeginEdit());
            Assert.IsType<TextBox>(grid.Columns[1].GetCellContent(grid.SelectedItem)).Text = "x";
            grid.CommitEdit(DataGridEditingUnit.Cell, true);
            apply.Focus();
            apply.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Flush();
            var error = Control<TextBlock>(window, "ErrorMessage");
            Assert.True(error.IsVisible);
            Assert.Contains("1", error.Text);
            Assert.True(Assert.IsType<TextBox>(grid.Columns[1].GetCellContent(grid.SelectedItem)).IsKeyboardFocusWithin);
            if (window is StorageOrdersWindow orders) Assert.Same(plan, orders.Plan);
        }
        finally { window.Close(); }
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task TableEditorSelectsTheInvalidRowWhenANumberIsOutOfRange(bool isBelt) => OnDesktop(() =>
    {
        Window window = isBelt
            ? new ConveyorPointsWindow(10, [new("A", 2, 0), new("B", 3, 0)])
            : new StorageOrdersWindow(new([new("A", 2, null, 3), new("B", 3, null, 1)]));
        ShowTableWindow(window);
        try
        {
            var grid = Control<DataGrid>(window, isBelt ? "Points" : "Orders");
            var column = grid.Columns[isBelt ? 1 : 3];
            grid.SelectedIndex = 0;
            grid.CurrentCell = new DataGridCellInfo(grid.SelectedItem, column);
            grid.Focus();
            Assert.True(grid.BeginEdit());
            Assert.IsType<TextBox>(column.GetCellContent(grid.SelectedItem)).Text = isBelt ? "10" : "0";
            grid.CommitEdit(DataGridEditingUnit.Cell, true);
            grid.SelectedIndex = 1;
            grid.CurrentCell = new DataGridCellInfo(grid.SelectedItem, grid.Columns[0]);
            var apply = Descendants<Button>(window).Single(button => button.Style == window.FindResource("PrimaryButton"));
            apply.Focus();
            apply.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Flush();
            Assert.True(Control<TextBlock>(window, "ErrorMessage").IsVisible);
            Assert.Equal(0, grid.SelectedIndex);
            Assert.True(Assert.IsType<TextBox>(column.GetCellContent(grid.SelectedItem)).IsKeyboardFocusWithin);
        }
        finally { window.Close(); }
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task InventoryShowsTheEmptyStateOnlyForTheTabWithoutRows(bool emptySlots) => OnDesktop(() =>
    {
        var inventory = new StorageInventory("almacen", 4, 8, 1,
            emptySlots ? [] : [new(1, 2, 19, 3, true, null)],
            emptySlots ? [new("Turno A", 6, null, 2, false, 2, 0, 0)] : []);
        var window = new StorageInventoryWindow(inventory);
        ShowTableWindow(window);
        try
        {
            var slots = Control<DataGrid>(window, "Slots");
            Assert.Equal(!emptySlots, slots.IsVisible);
            Assert.Equal(emptySlots, Control<FrameworkElement>(window, "EmptySlots").IsVisible);
            if (!emptySlots)
            {
                var part = Assert.Single(slots.Items.Cast<object>());
                Assert.Equal("Sin pedido", Assert.IsType<TextBlock>(slots.Columns[5].GetCellContent(part)).Text);
            }
            var tabs = Assert.Single(Descendants<TabControl>(window));
            tabs.SelectedIndex = 1;
            Flush();
            var orders = Control<DataGrid>(window, "Orders");
            Assert.Equal(emptySlots, orders.IsVisible);
            Assert.Equal(!emptySlots, Control<FrameworkElement>(window, "EmptyOrders").IsVisible);
            if (emptySlots) Assert.Single(orders.Items.Cast<object>());
        }
        finally { window.Close(); }
    });

    private static void ShowTableWindow(Window window)
    {
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.ShowInTaskbar = false;
        window.Left = window.Top = -10000;
        window.Show();
        Flush();
    }
}
