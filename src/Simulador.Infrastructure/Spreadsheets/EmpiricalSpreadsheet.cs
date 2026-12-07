using System.Globalization;
using Simulador.Model;

namespace Simulador.Infrastructure.Spreadsheets;

public sealed record EmpiricalImport(EmpiricalDistribution Distribution, string Note);

public static class EmpiricalSpreadsheet
{
    private const string ToNext = "Valor (hasta el siguiente)";
    private const string FromPrevious = "Valor (desde el anterior)";

    public static SpreadsheetTable Export(EmpiricalDistribution distribution)
    {
        var header = distribution.Interpolation switch
        {
            EmpiricalInterpolation.ToNext => ToNext,
            EmpiricalInterpolation.FromPrevious => FromPrevious,
            _ => "Valor"
        };
        var rows = new List<IReadOnlyList<object?>> { new object?[] { header, "Frecuencia" } };
        foreach (var point in distribution.Points) rows.Add([point.Value, point.Weight]);
        return new SpreadsheetTable("Distribución", rows);
    }

    public static EmpiricalImport Import(SpreadsheetTable table)
    {
        var (start, valueColumn, weightColumn, header) = FindHeader(table.Rows);
        var grouped = header is "intervalo" or "inetrvalo";
        var mode = grouped || header == ToNext.ToLowerInvariant() ? EmpiricalInterpolation.ToNext :
            header == FromPrevious.ToLowerInvariant() ? EmpiricalInterpolation.FromPrevious : EmpiricalInterpolation.None;
        var points = new List<EmpiricalPoint>();
        double? end = null;
        double total = 0;
        for (var i = start + 1; i < table.Rows.Count; i++)
        {
            var row = table.Rows[i];
            var raw = row.ElementAtOrDefault(valueColumn);
            var frequency = row.ElementAtOrDefault(weightColumn);
            if (raw is null && frequency is null) continue;
            var weight = Number(frequency, i + 1, "el peso");
            double value;
            if (grouped)
            {
                var interval = Interval(raw, i + 1);
                if (points.Count > 0 && end != interval.Low)
                    throw new InvalidDataException($"Fila {i + 1}. Usa intervalos contiguos, de menor a mayor, con la clase abierta al final.");
                value = interval.Low;
                end = interval.High;
            }
            else value = Number(raw, i + 1, "el valor");
            if (mode != EmpiricalInterpolation.None && points.Count > 0 && value < points[^1].Value)
                throw new InvalidDataException($"Fila {i + 1}. Ordena los valores de menor a mayor.");
            points.Add(new(value, weight));
            total += weight;
        }
        if (points.Count == 0 || total <= 0 || !double.IsFinite(total))
            throw new InvalidDataException("Incluye al menos una frecuencia positiva y comprueba que la suma de pesos sea finita.");
        var note = "";
        if (grouped && end is double high) points.Add(new(high, 0));
        else if (grouped)
            note = $"La última clase es abierta. Su peso se asigna a {points[^1].Value:G} s. Si conoces un límite superior, añádelo al final con peso cero.";
        return new(new EmpiricalDistribution([.. points]) { Interpolation = mode }, note);
    }

    private static (int Row, int ValueColumn, int WeightColumn, string Header) FindHeader(IReadOnlyList<IReadOnlyList<object?>> rows)
    {
        for (var i = 0; i < rows.Count; i++)
        {
            var names = rows[i].Select(c => (c as string)?.Trim().ToLowerInvariant()).ToArray();
            var value = Array.FindIndex(names, name => name is "valor" or "intervalo" or "inetrvalo" ||
                name == ToNext.ToLowerInvariant() || name == FromPrevious.ToLowerInvariant());
            var weight = Array.FindIndex(names, name => name is "frecuencia" or "peso");
            if (weight < 0) weight = Array.IndexOf(names, "probabilidad");
            if (value >= 0 && weight >= 0) return (i, value, weight, names[value]!);
        }
        throw new InvalidDataException("Añade encabezados Valor o Intervalo y Frecuencia, Peso o Probabilidad en la misma fila.");
    }

    private static (double Low, double? High) Interval(object? cell, int row)
    {
        var text = (cell as string)?.Trim() ?? "";
        if (text.StartsWith(">=", StringComparison.Ordinal) || text.StartsWith('≥'))
            return (Number(text.TrimStart('>', '=', '≥'), row, "el límite inferior"), null);
        var ends = text.TrimStart('[').TrimEnd(')', ']').Split('-', StringSplitOptions.TrimEntries);
        if (ends.Length != 2)
            throw new InvalidDataException($"Fila {row}. Escribe un intervalo como [0-5) o una clase final como >=20.");
        var low = Number(ends[0], row, "el límite inferior");
        var high = Number(ends[1], row, "el límite superior");
        if (high <= low) throw new InvalidDataException($"Fila {row}. El límite superior debe superar al inferior.");
        return (low, high);
    }

    private static double Number(object? raw, int row, string label)
    {
        double value;
        if (raw is double numeric) value = numeric;
        else if (raw is not string text || !double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float,
                     CultureInfo.InvariantCulture, out value)) value = double.NaN;
        if (!double.IsFinite(value) || value < 0)
            throw new InvalidDataException($"Fila {row}. Escribe un número finito mayor o igual a cero para {label}.");
        return value;
    }
}
