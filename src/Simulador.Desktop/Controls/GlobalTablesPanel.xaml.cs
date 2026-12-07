using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Simulador.Application.Editing;
using Simulador.Desktop.ViewModels;
using Simulador.Model;

namespace Simulador.Desktop.Controls;

public partial class GlobalTablesPanel : UserControl
{
    public GlobalTablesPanel()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => ClearDraft();
    }

    private void ClearDraft()
    {
        TableName.Clear();
        Cells.Clear();
        Message.Text = "";
    }

    private void NewTable(object sender, RoutedEventArgs e)
    {
        Catalog.SelectedItem = null;
        ClearDraft();
        TableName.Focus();
    }

    private void SelectTable(object sender, SelectionChangedEventArgs e)
    {
        if (Catalog.SelectedItem is not GlobalTable table) { ClearDraft(); return; }
        TableName.Text = table.Name;
        Cells.Text = string.Join(Environment.NewLine, table.Rows.Select(row =>
            string.Join("; ", row.Select(value => value.ToString("R", CultureInfo.CurrentCulture)))));
        Message.Text = "";
    }

    private void SaveTable(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel owner) return;
        try
        {
            var lines = Cells.Text.ReplaceLineEndings("\n").Trim().Split('\n');
            var table = new GlobalTable(TableName.Text.Trim(), lines.Select((line, i) =>
                line.Split(';').Select(cell => EditorNumber.Real(cell.Trim(), $"Fila {i + 1}")).ToArray()).ToArray());
            var previous = Catalog.SelectedItem as GlobalTable;
            var tables = owner.Project.Network.Tables;
            var next = previous is null ? [.. tables, table] : tables.Select(item => item == previous ? table : item).ToArray();
            if (owner.EditProjectFromPanel(editor => editor.SetTables(next), "Tabla guardada.", out var error))
                Catalog.SelectedItem = table;
            else Message.Text = error ?? "";
        }
        catch (ArgumentException error) { Message.Text = error.Message; }
    }

    private void RemoveTable(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel owner && Catalog.SelectedItem is GlobalTable selected &&
            !owner.EditProjectFromPanel(editor => editor.SetTables(editor.Current.Network.Tables.Where(item => item != selected).ToArray()),
                "Tabla eliminada.", out var error)) Message.Text = error ?? "";
    }
}
