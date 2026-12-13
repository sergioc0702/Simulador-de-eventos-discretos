using System.Globalization;

namespace Simulador.Application.Editing;

public static class EditorNumber
{
    public static double Time(string text, string label)
    {
        if (!TryParse(text, out var value) || value < 0)
            throw new ArgumentException($"{label}: escriba un número finito mayor o igual a cero; use coma o punto decimal, sin separadores de miles.");
        return value;
    }

    public static double DurationIn(string text, string label, Simulador.Model.DurationUnit unit)
    {
        var input = text.Trim();
        if (input.Length > 0 && !input.Contains(':') && !char.IsLetter(input[^1])) input += unit.Symbol();
        return Duration(input, label);
    }

    public static double Duration(string text, string label)
    {
        var input = text?.Trim() ?? "";
        if (input.Contains(':'))
        {
            var parts = input.Split(':');
            if (parts.Length == 3 && uint.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var hours)
                && parts[1].Length == 2 && uint.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var minutes)
                && minutes < 60 && parts[2].Length >= 2 && char.IsAsciiDigit(parts[2][0]) && char.IsAsciiDigit(parts[2][1])
                && (parts[2].Length == 2 || (parts[2].Length > 3 && parts[2][2] is '.' or ','))
                && double.TryParse(parts[2].Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var seconds)
                && seconds < 60)
                return hours * 3600d + minutes * 60 + seconds;
            throw new ArgumentException($"{label}: usa HH:MM:SS, por ejemplo 01:30:00.");
        }
        var suffix = input.EndsWith("min", StringComparison.OrdinalIgnoreCase) ? "min"
            : input.Length > 0 && char.IsLetter(input[^1]) ? input[^1..].ToLowerInvariant() : "";
        var multiplier = suffix switch { "min" => 60, "h" => 3600, "d" => 86400, "" or "s" => 1, _ => 0 };
        if (multiplier != 0 && TryParse(input[..(input.Length - suffix.Length)], out var value) &&
            value >= 0 && double.IsFinite(value * multiplier)) return value * multiplier;
        throw new ArgumentException($"{label}: escribe una duración mayor o igual a cero, con s, min, h o d.");
    }

    /// <summary>Any finite number, negative included: a location or a shape that is not a time.</summary>
    public static double Real(string text, string label)
    {
        if (!TryParse(text, out var value))
            throw new ArgumentException($"{label}: escriba un número finito; use coma o punto decimal, sin separadores de miles.");
        return value;
    }

    private static bool TryParse(string text, out double value)
    {
        value = 0;
        return text is not null && !(text.Contains(',') && text.Contains('.')) &&
            double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
            double.IsFinite(value);
    }

    public static long Count(string text, string label)
    {
        if (!long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) || value < 0)
            throw new ArgumentException($"{label}: escriba un entero entre 0 y {long.MaxValue}, sin separadores de miles.");
        return value;
    }

    public static int Int(string text, string label)
    {
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            throw new ArgumentException($"{label}: escriba un entero entre {int.MinValue} y {int.MaxValue}, sin separadores de miles.");
        return value;
    }
}
