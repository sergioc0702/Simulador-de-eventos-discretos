using System.IO;
using System.Windows;
using Microsoft.Win32;
using Simulador.Infrastructure.Spreadsheets;

namespace Simulador.Desktop.Services;

internal static class ExcelDialogs
{
    private const string Filter = "Libro de Excel (*.xlsx)|*.xlsx";

    internal static void Import(Window owner, Func<SpreadsheetTable, string> apply)
    {
        var dialog = new OpenFileDialog { Title = "Importar tabla de frecuencias", Filter = Filter };
        if (dialog.ShowDialog(owner) != true) return;
        try
        {
            var note = apply(XlsxWorkbook.Read(dialog.FileName));
            if (note.Length != 0) MessageBox.Show(owner, note, "Distribución importada", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception error) when (IsFileError(error))
        {
            MessageBox.Show(owner, "No se pudo importar la tabla. Comprueba el archivo .xlsx.\n" + error.Message,
                "Importar Excel", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    internal static void Save(Window owner, string name, Func<SpreadsheetTable> create)
    {
        var dialog = new SaveFileDialog { Title = "Exportar a Excel", FileName = name, Filter = Filter, DefaultExt = ".xlsx" };
        if (dialog.ShowDialog(owner) != true) return;
        try { XlsxWorkbook.Write(dialog.FileName, create()); }
        catch (Exception error) when (IsFileError(error))
        {
            MessageBox.Show(owner, "No se pudo exportar la tabla. Revisa los datos y la ubicación del archivo.\n" + error.Message,
                "Exportar Excel", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static bool IsFileError(Exception error) => error is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException;
}
