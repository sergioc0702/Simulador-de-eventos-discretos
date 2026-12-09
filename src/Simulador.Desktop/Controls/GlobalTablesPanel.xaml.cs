using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Simulador.Application.Editing;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Infrastructure.Spreadsheets;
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
        ShowMessage("");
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
        ShowDraft(table);
        ShowMessage("");
    }

    private void ShowMessage(string message, bool error = false)
    {
        Message.SetResourceReference(TextBlock.ForegroundProperty, error ? "ErrorInk" : "MutedInk");
        Message.Text = message;
    }

    private void ShowDraft(GlobalTable table)
    {
        TableName.Text = table.Name;
        Cells.Text = string.Join(Environment.NewLine, table.Rows.Select(row =>
            string.Join("; ", row.Select(value => value.ToString("R", CultureInfo.CurrentCulture)))));
    }

    private GlobalTable ReadDraft()
    {
        var lines = Cells.Text.ReplaceLineEndings("\n").Trim().Split('\n');
        return new GlobalTable(TableName.Text.Trim(), lines.Select((line, i) =>
            line.Split(';').Select(cell => EditorNumber.Real(cell.Trim(), $"Fila {i + 1}")).ToArray()).ToArray());
    }

    private void ImportExcel(object sender, RoutedEventArgs e)
    {
        ExcelDialogs.Import(Window.GetWindow(this), "Importar tabla global", sheet =>
        {
            ShowDraft(GlobalTableSpreadsheet.Import(sheet, TableName.Text));
            ShowMessage("Revisa los datos y pulsa Guardar tabla para aplicarlos.");
            return "";
        });
    }

    private void ExportExcel(object sender, RoutedEventArgs e) =>
        ExcelDialogs.Save(Window.GetWindow(this), "tabla", () => GlobalTableSpreadsheet.Export(ReadDraft()));

    private void SaveTable(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel owner) return;
        try
        {
            var table = ReadDraft();
            var previous = Catalog.SelectedItem as GlobalTable;
            var tables = owner.Project.Network.Tables;
            var next = previous is null ? [.. tables, table] : tables.Select(item => item == previous ? table : item).ToArray();
            if (owner.EditProjectFromPanel(editor => editor.SetTables(next), "Tabla guardada.", out var error))
            {
                Catalog.SelectedItem = table;
                ShowMessage("Tabla guardada.");
            }
            else ShowMessage(error ?? owner.Status, error: true);
        }
        catch (ArgumentException error) { ShowMessage(error.Message, error: true); }
    }

    private void RemoveTable(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel owner || Catalog.SelectedItem is not GlobalTable selected) return;
        if (owner.EditProjectFromPanel(editor => editor.SetTables(editor.Current.Network.Tables.Where(item => item != selected).ToArray()),
            "Tabla eliminada.", out var error))
            ShowMessage("Tabla eliminada.");
        else ShowMessage(error ?? owner.Status, error: true);
    }
}
