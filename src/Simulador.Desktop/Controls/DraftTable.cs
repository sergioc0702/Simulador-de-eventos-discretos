using System.Windows.Controls;

namespace Simulador.Desktop.Controls;

internal static class DraftTable
{
    internal static void EditCell(DataGrid table, object row, int columnIndex)
    {
        var column = table.Columns[columnIndex];
        table.SelectedItem = row;
        table.ScrollIntoView(row, column);
        table.UpdateLayout();
        table.Focus();
        table.CurrentCell = new DataGridCellInfo(row, column);
        table.BeginEdit();
    }

    internal static T ReadCell<T>(DataGrid table, object row, int columnIndex, Func<T> parse)
    {
        try { return parse(); }
        catch (ArgumentException error)
        {
            EditCell(table, row, columnIndex);
            throw new ArgumentException($"Fila {table.Items.IndexOf(row) + 1} · {error.Message}", error);
        }
    }

    internal static string ReadName(DataGrid table, object row, string text, HashSet<string> names) =>
        ReadCell(table, row, 0, () =>
        {
            var name = text.Trim();
            if (name.Length is < 1 or > 60) throw new ArgumentException("Escribe un nombre de 1 a 60 caracteres.");
            if (!names.Add(name)) throw new ArgumentException($"«{name}» ya está en la tabla. Escribe otro nombre.");
            return name;
        });
}
