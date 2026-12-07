using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;

namespace Simulador.Infrastructure.Spreadsheets;

/// <summary>Rows contain strings, finite doubles, booleans and blank cells (null).</summary>
public sealed record SpreadsheetTable(string Name, IReadOnlyList<IReadOnlyList<object?>> Rows);

public static partial class XlsxWorkbook
{
    private static readonly XNamespace Sheet = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace Relation = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace Package = "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace Types = "http://schemas.openxmlformats.org/package/2006/content-types";
    private const int MaxColumns = 16_384, MaxRows = 1_048_576, MaxCells = 2_000_000;

    public static void Write(string path, SpreadsheetTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        if (string.IsNullOrWhiteSpace(table.Name) || table.Name.Length > 31 ||
            table.Name.IndexOfAny(['[', ']', ':', '*', '?', '/', '\\']) >= 0 ||
            table.Name.StartsWith('\'') || table.Name.EndsWith('\''))
            throw new ArgumentException("Escribe un nombre de hoja válido de 1 a 31 caracteres.");
        var destination = Path.GetFullPath(path);
        var temporary = Path.Combine(Path.GetDirectoryName(destination)!, $".{Guid.NewGuid():N}.xlsx.tmp");
        using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            try
            {
                using var archive = new ZipArchive(file, ZipArchiveMode.Create, leaveOpen: true);
                WriteParts(archive, table);
            }
            catch
            {
                file.Dispose();
                File.Delete(temporary);
                throw;
            }
        }
        try { File.Move(temporary, destination, overwrite: true); }
        finally { File.Delete(temporary); }
    }

    private static void WriteParts(ZipArchive archive, SpreadsheetTable table)
    {
        void Add(string path, XElement root)
        {
            using var stream = archive.CreateEntry(path).Open();
            root.Save(stream, SaveOptions.DisableFormatting);
        }
        XElement Link(string type, string target) => new(Package + "Relationships",
            new XElement(Package + "Relationship", new XAttribute("Id", "rId1"),
                new XAttribute("Type", Relation.NamespaceName + "/" + type), new XAttribute("Target", target)));
        XElement ContentType(string tag, string key, string part, string type) =>
            new(Types + tag, new XAttribute(key, part), new XAttribute("ContentType", type));
        const string prefix = "application/vnd.openxmlformats-officedocument.spreadsheetml.";
        Add("[Content_Types].xml", new XElement(Types + "Types",
            ContentType("Default", "Extension", "rels", "application/vnd.openxmlformats-package.relationships+xml"),
            ContentType("Default", "Extension", "xml", "application/xml"),
            ContentType("Override", "PartName", "/xl/workbook.xml", prefix + "sheet.main+xml"),
            ContentType("Override", "PartName", "/xl/worksheets/sheet1.xml", prefix + "worksheet+xml")));
        Add("_rels/.rels", Link("officeDocument", "xl/workbook.xml"));
        Add("xl/workbook.xml", new XElement(Sheet + "workbook", new XAttribute(XNamespace.Xmlns + "r", Relation),
            new XElement(Sheet + "sheets", new XElement(Sheet + "sheet", new XAttribute("name", table.Name),
                new XAttribute("sheetId", 1), new XAttribute(Relation + "id", "rId1")))));
        Add("xl/_rels/workbook.xml.rels", Link("worksheet", "worksheets/sheet1.xml"));
        if (table.Rows.Count > MaxRows || table.Rows.Sum(row => (long)row.Count) > MaxCells)
            throw new ArgumentException("Reduce el número de filas o divide la tabla en hojas más pequeñas.");
        var data = new XElement(Sheet + "sheetData");
        for (var i = 0; i < table.Rows.Count; i++)
        {
            var cells = table.Rows[i];
            if (cells.Count > MaxColumns) throw new ArgumentException("Reduce la hoja a 16 384 columnas.");
            var row = new XElement(Sheet + "row", new XAttribute("r", i + 1));
            for (var j = 0; j < cells.Count; j++)
            {
                var cell = new XElement(Sheet + "c", new XAttribute("r", ColumnName(j + 1) + (i + 1).ToString(CultureInfo.InvariantCulture)));
                switch (cells[j])
                {
                    case null: break;
                    case double value when double.IsFinite(value):
                        cell.Add(new XElement(Sheet + "v", value.ToString("R", CultureInfo.InvariantCulture)));
                        break;
                    case bool flag:
                        cell.Add(new XAttribute("t", "b"), new XElement(Sheet + "v", flag ? "1" : "0"));
                        break;
                    case string text:
                        if (text.Length > 32_767) throw new ArgumentException($"Acorta el texto de la fila {i + 1} a 32 767 caracteres.");
                        cell.Add(new XAttribute("t", "inlineStr"), new XElement(Sheet + "is",
                            new XElement(Sheet + "t", new XAttribute(XNamespace.Xml + "space", "preserve"), text)));
                        break;
                    default: throw new ArgumentException($"Usa texto, números finitos o valores lógicos en la fila {i + 1}.");
                }
                row.Add(cell);
            }
            data.Add(row);
        }
        Add("xl/worksheets/sheet1.xml", new XElement(Sheet + "worksheet", data));
    }

    private static string ColumnName(int number)
    {
        var name = "";
        while (number > 0)
        {
            number--;
            name = (char)('A' + number % 26) + name;
            number /= 26;
        }
        return name;
    }
}
