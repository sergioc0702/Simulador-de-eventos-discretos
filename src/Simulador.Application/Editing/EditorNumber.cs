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
