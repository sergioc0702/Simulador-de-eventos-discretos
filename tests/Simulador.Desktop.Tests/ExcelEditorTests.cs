using System.IO;
using Xunit;
using Simulador.Desktop.ViewModels;
using Simulador.Infrastructure.Spreadsheets;
using Simulador.Model;

namespace Simulador.Desktop.Tests;

public sealed class ExcelEditorTests
{
    [Fact]
    public void Import_replaces_editor_only_after_all_rows_validate()
    {
        var editor = new DistributionEditorViewModel();
        var valid = new SpreadsheetTable("Datos", [["Valor", "Frecuencia"], [2d, 3d], [8d, 1d]]);
        editor.ImportSpreadsheet(valid);
        Assert.Throws<InvalidDataException>(() => editor.ImportSpreadsheet(new SpreadsheetTable("Datos", [["Valor", "Peso"], [7d, -1d]])));
        var result = EmpiricalSpreadsheet.Import(editor.ExportSpreadsheet()).Distribution;
        Assert.Equal(result, editor.Build("Tiempo"));
        Assert.Equal([new EmpiricalPoint(2, 3), new EmpiricalPoint(8, 1)], result.Points);
    }

    [Fact]
    public void Journal_export_keeps_chronological_order_and_seconds()
    {
        var table = RunDiagnosticsViewModel.JournalSpreadsheet([new(4.25, "máquina", "Salida"), new(2, "entrada", "Llegada")]);
        Assert.Equal(new object?[] { 2d, "entrada", "Llegada" }, table.Rows[1]);
        Assert.Equal(new object?[] { 4.25, "máquina", "Salida" }, table.Rows[2]);
    }
}
