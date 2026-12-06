using Simulador.Application.Editing;

namespace Simulador.Application.Execution;

internal sealed record AdaptiveOptimizationAxis(double From, double To, bool Whole)
{
    internal static AdaptiveOptimizationAxis Create(ModelParameter parameter, SweepRange range)
    {
        if (!double.IsFinite(range.From) || !double.IsFinite(range.To) || range.From > range.To)
            throw new ArgumentException($"Usa límites finitos en orden para «{parameter.Name}».");
        var whole = ModelParameter.IsWhole(parameter.Field);
        var from = whole ? Math.Max(int.MinValue, Math.Ceiling(range.From)) : range.From;
        var to = whole ? Math.Min(int.MaxValue, Math.Floor(range.To)) : range.To;
        if (from > to) throw new ArgumentException($"El intervalo de «{parameter.Name}» debe contener un entero.");
        return new(from, to, whole);
    }

    internal double Clamp(double value) => Math.Clamp(Whole ? Math.Round(value) : value, From, To);

    internal double Sample(double fraction) => Clamp(From * (1 - fraction) + To * fraction);

    internal double Refine(double center, double fraction, int direction)
    {
        var bound = direction < 0 ? From : To;
        var proposed = center * (1 - fraction) + bound * fraction;
        if (Whole && Math.Abs(proposed - center) < 1) proposed = center + direction;
        return Clamp(proposed);
    }

    // The radical inverses in distinct prime bases distribute deterministic probes across the bounds.
    internal static double Fraction(int index, int axis)
    {
        var radix = axis switch { 0 => 2, 1 => 3, _ => 5 };
        var factor = 1d / radix;
        var value = 0d;
        while (index > 0)
        {
            value += (index % radix) * factor;
            index /= radix;
            factor /= radix;
        }
        return value;
    }
}
