using Simulador.Model;
using Simulador.Model.Expressions;

namespace Simulador.Infrastructure.Spreadsheets;

public static class GlobalTableSpreadsheet
{
    public static SpreadsheetTable Export(GlobalTable table)
    {
        var rows = table.Rows.Select(row => (IReadOnlyList<object?>)row.Cast<object?>().ToArray()).ToArray();
        return new(table.Name.Length <= 31 ? table.Name : "Datos", rows);
    }

    public static GlobalTable Import(SpreadsheetTable sheet, string draftName)
    {
        var firstRow = sheet.Rows.Count;
        var lastRow = -1;
        var firstColumn = int.MaxValue;
        var lastColumn = -1;
        for (var r = 0; r < sheet.Rows.Count; r++)
        {
            var row = sheet.Rows[r];
            for (var c = 0; c < row.Count; c++)
            {
                if (row[c] is null) continue;
                firstRow = Math.Min(r, firstRow);
                lastRow = r;
                firstColumn = Math.Min(c, firstColumn);
                lastColumn = Math.Max(c, lastColumn);
            }
        }
        if (lastRow < 0) throw new InvalidDataException("La hoja está vacía. Escribe una matriz de números y vuelve a importarla.");
        var rows = new List<IReadOnlyList<double>>();
        for (var r = firstRow; r <= lastRow; r++)
        {
            var row = sheet.Rows[r];
            var numbers = new double[lastColumn - firstColumn + 1];
            for (var c = firstColumn; c <= lastColumn; c++)
            {
                if (c >= row.Count || row[c] is not double number || !double.IsFinite(number))
                    throw new InvalidDataException($"Fila {r + 1}, columna {c + 1}. Escribe un número en cada celda del rectángulo de datos.");
                numbers[c - firstColumn] = number;
            }
            rows.Add(numbers);
        }
        var name = draftName.Trim();
        if (name.Length == 0) name = ExpressionParser.IsIdentifier(sheet.Name) ? sheet.Name : "Datos";
        return new GlobalTable(name, rows);
    }
}
