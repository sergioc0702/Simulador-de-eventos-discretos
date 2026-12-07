using Xunit;
using System.IO.Compression;
using Simulador.Infrastructure.Spreadsheets;
using Simulador.Model;

namespace Simulador.Persistence.Tests;

public sealed class ExcelTests
{
    [Fact]
    public void Course_workbook_reads_shared_headers_cached_formulas_and_grouped_frequencies()
    {
        using var directory = new TestDirectory();
        var path = directory.File("probabilidades.xlsx");
        using (var zip = ZipFile.Open(path, ZipArchiveMode.Create))
        {
            void Add(string part, string xml)
            {
                using var writer = new StreamWriter(zip.CreateEntry(part).Open());
                writer.Write(xml);
            }
            const string ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            const string rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
            const string pkg = "http://schemas.openxmlformats.org/package/2006/relationships";
            Add("_rels/.rels", $"""<Relationships xmlns="{pkg}"><Relationship Id="rId1" Type="{rel}/officeDocument" Target="xl/workbook.xml"/></Relationships>""");
            Add("xl/workbook.xml", $"""<workbook xmlns="{ns}" xmlns:r="{rel}"><sheets><sheet name="Hoja1" sheetId="1" r:id="rId2"/></sheets></workbook>""");
            Add("xl/_rels/workbook.xml.rels", $"""<Relationships xmlns="{pkg}"><Relationship Id="rId2" Type="{rel}/worksheet" Target="worksheets/course.xml"/><Relationship Id="rId3" Type="{rel}/sharedStrings" Target="sharedStrings.xml"/></Relationships>""");
            Add("xl/sharedStrings.xml", $"""<sst xmlns="{ns}"><si><t>inetrvalo</t></si><si><t>frecuencia</t></si><si><t>probabilidad</t></si></sst>""");
            var data = new[] { ("[0-5)", 24), ("[5-10)", 56), ("[10-15", 66), ("[15-20", 40), (">=20", 14) };
            var rows = string.Concat(data.Select((point, i) => $"""<row r="{i + 4}"><c r="E{i + 4}" t="inlineStr"><is><t>{point.Item1}</t></is></c><c r="F{i + 4}"><v>{point.Item2}</v></c><c r="G{i + 4}"><f>F{i + 4}/G2</f><v>0.12</v></c></row>"""));
            Add("xl/worksheets/course.xml", $"""<worksheet xmlns="{ns}"><sheetData><row r="2"><c r="G2"><v>200</v></c></row><row r="3"><c r="E3" t="s"><v>0</v></c><c r="F3" t="s"><v>1</v></c><c r="G3" t="s"><v>2</v></c></row>{rows}</sheetData></worksheet>""");
        }
        var table = XlsxWorkbook.Read(path, "Hoja1");
        Assert.Equal(0.12, table.Rows[3][6]);
        var result = EmpiricalSpreadsheet.Import(table);
        Assert.Equal(EmpiricalInterpolation.ToNext, result.Distribution.Interpolation);
        Assert.Equal([0, 5, 10, 15, 20], result.Distribution.Points.Select(p => p.Value));
        Assert.Equal([24, 56, 66, 40, 14], result.Distribution.Points.Select(p => p.Weight));
        Assert.Contains("20", result.Note);
    }

    [Fact]
    public void Tabular_round_trip_preserves_values_positions_literal_text_and_blank_rows()
    {
        using var directory = new TestDirectory();
        var path = directory.File();
        var cells = new object?[29];
        cells[0] = " =A1 & <x> ";
        cells[26] = 1.235;
        cells[27] = true;
        cells[28] = "003";
        XlsxWorkbook.Write(path, new SpreadsheetTable("Línea", [[], cells]));
        var table = XlsxWorkbook.Read(path);
        Assert.Equal("Línea", table.Name);
        Assert.Empty(table.Rows[0]);
        Assert.Equal(cells, table.Rows[1]);
        Assert.Throws<InvalidDataException>(() => XlsxWorkbook.Read(path, "Otra"));
    }

    [Theory]
    [InlineData(EmpiricalInterpolation.None)]
    [InlineData(EmpiricalInterpolation.ToNext)]
    [InlineData(EmpiricalInterpolation.FromPrevious)]
    public void All_empirical_modes_and_weights_survive_excel(EmpiricalInterpolation mode)
    {
        using var directory = new TestDirectory();
        var path = directory.File();
        var original = new EmpiricalDistribution(new EmpiricalPoint(1.125, 2), new EmpiricalPoint(4, 0)) { Interpolation = mode };
        XlsxWorkbook.Write(path, EmpiricalSpreadsheet.Export(original));
        Assert.Equal(original, EmpiricalSpreadsheet.Import(XlsxWorkbook.Read(path)).Distribution);
    }

    [Fact]
    public void Closed_final_interval_adds_zero_weight_endpoint()
    {
        var table = new SpreadsheetTable("Datos", [["Intervalo", "Frecuencia"], ["[1,5-3)", 4d], ["[3-7)", 6d]]);
        var result = EmpiricalSpreadsheet.Import(table);
        Assert.Equal(new EmpiricalPoint(7, 0), result.Distribution.Points[^1]);
        Assert.Equal(1.5, result.Distribution.Points[0].Value);
    }

    [Theory]
    [InlineData("[3-4)", 7)]
    [InlineData("[2-4)", -7)]
    [InlineData("gato", 2)]
    public void Invalid_group_reports_worksheet_row(string interval, double weight)
    {
        var sheet = new SpreadsheetTable("Datos", [["Intervalo", "Peso"], ["[1-2)", 1d], [interval, weight]]);
        Assert.Contains("3", Assert.Throws<InvalidDataException>(() => EmpiricalSpreadsheet.Import(sheet)).Message);
    }

    [Fact]
    public void Failed_write_preserves_previous_file()
    {
        using var directory = new TestDirectory();
        var path = directory.File();
        XlsxWorkbook.Write(path, new SpreadsheetTable("Datos", [["anterior"]]));
        Assert.Throws<ArgumentException>(() => XlsxWorkbook.Write(path, new SpreadsheetTable("Datos", [[double.NaN]])));
        Assert.Equal("anterior", XlsxWorkbook.Read(path).Rows[0][0]);
    }
}
