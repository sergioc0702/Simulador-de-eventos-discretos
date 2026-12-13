using Simulador.Model;

namespace Simulador.Application;

public static class DurationDisplay
{
    public static double Scale(this DurationUnit unit) => unit switch
    {
        DurationUnit.Seconds => 1, DurationUnit.Minutes => 60, DurationUnit.Hours => 3600,
        DurationUnit.Days => 86400, _ => throw new ArgumentOutOfRangeException(nameof(unit))
    };

    public static string Symbol(this DurationUnit unit) => unit switch
    {
        DurationUnit.Seconds => "s", DurationUnit.Minutes => "min", DurationUnit.Hours => "h",
        DurationUnit.Days => "d", _ => throw new ArgumentOutOfRangeException(nameof(unit))
    };

    public static string Display(this DurationUnit unit, double seconds, string format = "G6") =>
        $"{(seconds / unit.Scale()).ToString(unit == DurationUnit.Seconds ? format : "G6", System.Globalization.CultureInfo.CurrentCulture)} {unit.Symbol()}";

    public static string Clock(double seconds)
    {
        var value = Math.Round(seconds, 3);
        return $"{Math.Floor(value / 3600):00}:{Math.Floor(value / 60) % 60:00}:{value % 60:00.###}";
    }
}
