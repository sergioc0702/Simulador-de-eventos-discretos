using Simulador.Infrastructure.Spreadsheets;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class GlobalTableExcelTests
{
    [Fact]
    public void Arrival_matrix_round_trips_through_a_real_workbook()
    {
        using var directory = new TestDirectory();
        var path = directory.File("llegadas.xlsx");
        var matrix = new GlobalTable("turno", [[0d, 2d, 1d], [2.75d, 3d, 4d]]);
        XlsxWorkbook.Write(path, GlobalTableSpreadsheet.Export(matrix));
        var reloaded = GlobalTableSpreadsheet.Import(XlsxWorkbook.Read(path), "");
        Assert.Equal(matrix.Name, reloaded.Name);
        Assert.Equal(matrix.AsArrivals().Rows.ToArray(), reloaded.AsArrivals().Rows.ToArray());
    }

    [Fact]
    public void List_ignores_outer_blank_margins_and_keeps_an_existing_table_name()
    {
        var input = new SpreadsheetTable("Hoja 1", [[], [null, -6d, null], [null, 0d, null], [null]]);
        var result = GlobalTableSpreadsheet.Import(input, "Lista");
        Assert.Equal("Lista", result.Name);
        Assert.All(result.Rows, row => Assert.Single(row));
        Assert.Equal([-6d, 0d], result.Rows.Select(row => row[0]));
        Assert.Equal("Datos", GlobalTableSpreadsheet.Import(input, "").Name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("abc")]
    [InlineData(true)]
    public void Interior_blank_or_nonnumeric_cell_identifies_original_position(object? cell)
    {
        var input = new SpreadsheetTable("Datos", [[], [null, 1d, 2d], [null, cell, 4d]]);
        var problem = Assert.Throws<InvalidDataException>(() => GlobalTableSpreadsheet.Import(input, "turno")).Message;
        Assert.Contains("3", problem);
        Assert.Contains("2", problem);
    }
}
