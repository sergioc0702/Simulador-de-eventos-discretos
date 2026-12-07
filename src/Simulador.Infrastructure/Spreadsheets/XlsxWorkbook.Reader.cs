using System.Globalization;
using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace Simulador.Infrastructure.Spreadsheets;

public static partial class XlsxWorkbook
{
    public static SpreadsheetTable Read(string path, string? sheetName = null)
    {
        try
        {
            using var archive = ZipFile.OpenRead(path);
            var rootLinks = Xml(archive, "_rels/.rels");
            var book = Target("", rootLinks, "officeDocument");
            var workbook = Xml(archive, book);
            var sheets = workbook.Element(Sheet + "sheets")?.Elements(Sheet + "sheet") ?? [];
            var separator = book.LastIndexOf('/') + 1;
            var links = Xml(archive, book[..separator] + "_rels/" + book[separator..] + ".rels");
            var sheet = sheets.FirstOrDefault(s =>
                (sheetName is null || string.Equals((string?)s.Attribute("name"), sheetName, StringComparison.OrdinalIgnoreCase)) &&
                Link(links, "worksheet", (string?)s.Attribute(Relation + "id")) is not null)
                ?? throw new InvalidDataException("No se encontró la hoja de datos. Comprueba el nombre de la hoja.");
            var worksheet = Target(book, links, "worksheet", (string?)sheet.Attribute(Relation + "id"));
            var strings = Link(links, "sharedStrings") is null ? [] :
                Xml(archive, Target(book, links, "sharedStrings")).Elements(Sheet + "si").Select(ReadText).ToArray();
            var data = Xml(archive, worksheet).Element(Sheet + "sheetData")
                ?? throw new InvalidDataException("Falta la tabla de celdas. Guarda otra copia del libro en formato .xlsx.");
            return new((string?)sheet.Attribute("name") ?? "Datos", ReadRows(data, strings));
        }
        catch (XmlException error) { throw new InvalidDataException("El XML del libro no es válido. Vuelve a guardarlo como .xlsx.", error); }
    }

    private static XElement Xml(ZipArchive archive, string path)
    {
        var part = archive.GetEntry(path) ?? throw new InvalidDataException("Falta una parte del libro. Vuelve a guardarlo como .xlsx.");
        const long limit = 64 * 1024 * 1024;
        if (part.Length > limit) throw new InvalidDataException("La hoja es demasiado grande. Divide los datos en libros más pequeños.");
        using var stream = part.Open();
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { MaxCharactersInDocument = limit, DtdProcessing = DtdProcessing.Prohibit });
        return XElement.Load(reader, LoadOptions.PreserveWhitespace);
    }

    private static XElement? Link(XElement links, string type, string? id = null) =>
        links.Elements(Package + "Relationship").FirstOrDefault(link =>
            (string?)link.Attribute("Type") == Relation.NamespaceName + "/" + type &&
            (id is null || (string?)link.Attribute("Id") == id) && (string?)link.Attribute("TargetMode") != "External");

    private static string Target(string source, XElement links, string type, string? id = null)
    {
        var target = (string?)Link(links, type, id)?.Attribute("Target");
        if (string.IsNullOrWhiteSpace(target) || !Uri.TryCreate(new Uri("https://workbook.invalid/" + source), target, out var resolved) ||
            resolved.Host != "workbook.invalid" || resolved.Scheme != "https")
            throw new InvalidDataException("La referencia interna del libro no es válida. Guarda una copia nueva como .xlsx.");
        return Uri.UnescapeDataString(resolved.AbsolutePath[1..]);
    }

    private static List<IReadOnlyList<object?>> ReadRows(XElement data, string[] strings)
    {
        var rows = new List<IReadOnlyList<object?>>();
        var count = 0;
        foreach (var xmlRow in data.Elements(Sheet + "row"))
        {
            var index = rows.Count + 1;
            if (xmlRow.Attribute("r") is { } address && !int.TryParse(address.Value, out index) ||
                index <= rows.Count || index > MaxRows)
                throw new InvalidDataException("Revisa los números y el orden de las filas del libro.");
            while (rows.Count < index - 1) rows.Add(Array.Empty<object?>());
            var row = new List<object?>();
            foreach (var cell in xmlRow.Elements(Sheet + "c"))
            {
                var column = cell.Attribute("r") is { } reference ? Column(reference.Value, index) : row.Count + 1;
                if (column <= row.Count || column > MaxColumns || count + column > MaxCells)
                    throw new InvalidDataException($"Revisa el orden y el tamaño de las columnas en la fila {index}.");
                while (row.Count < column - 1) row.Add(null);
                row.Add(Value(cell, strings, index));
            }
            count += row.Count;
            rows.Add(row);
        }
        return rows;
    }

    private static int Column(string reference, int row)
    {
        var i = 0;
        var column = 0;
        while (i < reference.Length && reference[i] is >= 'A' and <= 'Z' && i < 3)
            column = column * 26 + reference[i++] - 'A' + 1;
        if (!int.TryParse(reference.AsSpan(i), NumberStyles.None, CultureInfo.InvariantCulture, out var index) || index != row)
            throw new InvalidDataException($"Corrige la dirección de la celda en la fila {row}.");
        return column;
    }

    private static string ReadText(XElement element) => string.Concat(element.Elements().SelectMany(child =>
        child.Name == Sheet + "t" ? [child.Value] : child.Name == Sheet + "r" ? child.Elements(Sheet + "t").Select(t => t.Value) : []));

    private static object? Value(XElement cell, string[] strings, int row)
    {
        var value = (string?)cell.Element(Sheet + "v");
        var type = (string?)cell.Attribute("t");
        if (cell.Element(Sheet + "f") is not null && value is null or "")
            throw new InvalidDataException($"Falta el resultado de una fórmula en la fila {row}. Recalcula y guarda el libro en Excel.");
        return type switch
        {
            "inlineStr" => cell.Element(Sheet + "is") is { } inline ? ReadText(inline) : "",
            "s" when int.TryParse(value, out var index) && index >= 0 && index < strings.Length => strings[index],
            "b" when value is "0" or "1" => value == "1",
            "str" or "d" => value,
            null or "n" when string.IsNullOrEmpty(value) => null,
            null or "n" when double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && double.IsFinite(number) => number,
            _ => throw new InvalidDataException($"La fila {row} contiene una celda incompatible o con error. Corrige el valor y guarda el libro.")
        };
    }
}
