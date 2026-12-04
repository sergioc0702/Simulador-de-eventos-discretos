using System.Globalization;
using Simulador.Model;

namespace Simulador.Application.Editing;

/// <summary>
/// An arrival table written one arrival per line (or separated by semicolons): «hora cantidad», with
/// «tipo N» or just N after it for a type of its own, such as «10:00 15 tipo 2». Rows are put in order of
/// time; those at the same time keep their order. Messages are for the editor.
/// </summary>
public static class ArrivalTableText
{
    public const string Label = "Tabla de llegadas";
    private const string Example = "escribe cada llegada como hora cantidad, y el tipo si quieres otro: 10:00 15 tipo 2.";

    /// <param name="cycle">Seconds after which the table repeats, or null when it runs once.</param>
    public static ArrivalRow[] Parse(string text, double? cycle)
    {
        var entries = (text ?? "").Split([';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (entries.Length == 0) throw new ArgumentException($"{Label}: escribe al menos una llegada, por ejemplo 6:00 20.");
        if (entries.Length > ArrivalTable.MaxRows)
            throw new ArgumentException($"{Label}: como máximo {ArrivalTable.MaxRows:N0} llegadas.");
        var rows = new ArrivalRow[entries.Length];
        for (var i = 0; i < entries.Length; i++)
        {
            var words = entries[i].Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
            var typed = words.Length == 4 && string.Equals(words[2], "tipo", StringComparison.OrdinalIgnoreCase);
            if (words.Length is < 2 or > 4 || (words.Length == 4 && !typed))
                throw new ArgumentException($"{Label}: {Example}");
            var time = ShiftText.Seconds(words[0], Label);
            if (cycle is { } length && time >= length)
                throw new ArgumentException($"{Label}: {words[0]} no está dentro del ciclo; las horas van de 0:00 hasta antes de {ShiftText.Clock(length)}.");
            if (!int.TryParse(words[1], NumberStyles.None, CultureInfo.InvariantCulture, out var quantity) || quantity is < 1 or > ArrivalTable.MaxQuantity)
                throw new ArgumentException($"{Label}: en «{entries[i]}» la cantidad es un entero entre 1 y {ArrivalTable.MaxQuantity:N0}.");
            int? type = null;
            if (words.Length > 2)
            {
                if (!int.TryParse(words[^1], NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number < 1)
                    throw new ArgumentException($"{Label}: en «{entries[i]}» el tipo es un entero mayor o igual a 1.");
                type = number;
            }
            rows[i] = new ArrivalRow(time, quantity, type);
        }
        return [.. rows.OrderBy(row => row.Time)];
    }

    public static string Format(IEnumerable<ArrivalRow> rows) => string.Join(Environment.NewLine, rows.Select(row =>
        row.Type is { } type
            ? string.Create(CultureInfo.InvariantCulture, $"{ShiftText.Clock(row.Time)} {row.Quantity} tipo {type}")
            : string.Create(CultureInfo.InvariantCulture, $"{ShiftText.Clock(row.Time)} {row.Quantity}")));
}
