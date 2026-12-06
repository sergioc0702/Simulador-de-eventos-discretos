using Simulador.Model;

namespace Simulador.Engine.Randomness;

/// <summary>Draws durations from model distributions. Constants never consume random numbers.</summary>
internal static class DistributionSampler
{
    /// <summary>Redraws allowed for a parametric family before the parameters are blamed. A valid family
    /// unbounded below accepts at least half of its draws, so a run never gets near this.</summary>
    private const int MaxDraws = 10_000;

    internal static double Sample(Distribution distribution, ref RandomStream random) => distribution switch
    {
        ConstantDistribution constant => constant.Value,
        UniformDistribution uniform => Uniform(uniform, random.NextDouble()),
        // Inverse transform; 1 − u lies in (0, 1], so the logarithm is finite. A zero location adds exactly nothing.
        ExponentialDistribution exponential => exponential.Location - exponential.Mean * Math.Log(1 - random.NextDouble()),
        TriangularDistribution triangular => Triangular(triangular, random.NextDouble()),
        NormalDistribution normal => TruncatedNormal(normal, ref random),
        EmpiricalDistribution { Interpolation: EmpiricalInterpolation.None } empirical => Empirical(empirical, random.NextDouble()),
        EmpiricalDistribution empirical => ContinuousEmpirical(empirical, random.NextDouble()),
        ParametricDistribution parametric => Parametric(parametric, ref random),
        _ => throw new ArgumentException("Unsupported distribution.", nameof(distribution))
    };

    private static double Uniform(UniformDistribution uniform, double u) =>
        Math.Min(uniform.Maximum, uniform.Minimum + (uniform.Maximum - uniform.Minimum) * u);

    private static double Triangular(TriangularDistribution t, double u)
    {
        var range = t.Maximum - t.Minimum;
        var split = (t.Mode - t.Minimum) / range;
        var value = u < split
            ? t.Minimum + Math.Sqrt(u * range * (t.Mode - t.Minimum))
            : t.Maximum - Math.Sqrt((1 - u) * range * (t.Maximum - t.Mode));
        return Math.Clamp(value, t.Minimum, t.Maximum);
    }

    private static double TruncatedNormal(NormalDistribution normal, ref RandomStream random)
    {
        if (normal.StandardDeviation == 0) return normal.Mean;
        while (true)
        {
            // Box-Muller, cosine branch only: two uniforms per draw keeps the stream simple to reason about.
            var radius = Math.Sqrt(-2 * Math.Log(1 - random.NextDouble()));
            var angle = 2 * Math.PI * random.NextDouble();
            var value = normal.Mean + normal.StandardDeviation * radius * Math.Cos(angle);
            if (value >= 0) return value;
        }
    }

    /// <summary>
    /// Times cannot be negative: families unbounded below redraw, like the normal, and a value that is not
    /// finite (an underflow in a ratio) is drawn again too.
    /// </summary>
    private static double Parametric(ParametricDistribution distribution, ref RandomStream random)
    {
        var parameters = distribution.AsSpan();
        for (var draw = 0; draw < MaxDraws; draw++)
        {
            var value = FamilySampler.Draw(distribution.Family, parameters, ref random);
            if (value >= 0 && double.IsFinite(value)) return value;
        }
        throw new InvalidOperationException(
            $"{DistributionFamilies.Info(distribution.Family).Label}: no dio un tiempo válido en {MaxDraws} sorteos; revisa sus parámetros.");
    }

    /// <summary>
    /// One uniform inverts the piecewise-linear distribution function: it picks the stretch by cumulative
    /// weight and the position inside it by the remainder.
    /// </summary>
    private static double ContinuousEmpirical(EmpiricalDistribution empirical, double u)
    {
        var points = empirical.Points;
        var total = 0d;
        foreach (var point in points) total += point.Weight;
        var target = u * total;
        var cumulative = 0d;
        double low = 0, high = 0;
        for (var i = 0; i < points.Count; i++)
        {
            var weight = points[i].Weight;
            if (weight == 0) continue;
            (low, high) = empirical.Interpolation == EmpiricalInterpolation.ToNext
                ? (points[i].Value, i + 1 < points.Count ? points[i + 1].Value : points[i].Value)
                : (i > 0 ? points[i - 1].Value : 0, points[i].Value);
            if (target < cumulative + weight)
                return Math.Clamp(low + (high - low) * ((target - cumulative) / weight), low, high);
            cumulative += weight;
        }
        return high;
    }

    private static double Empirical(EmpiricalDistribution empirical, double u)
    {
        var total = 0d;
        foreach (var point in empirical.Points) total += point.Weight;
        var target = u * total;
        var cumulative = 0d;
        var lastPositive = empirical.Points[0].Value;
        foreach (var point in empirical.Points)
        {
            if (point.Weight == 0) continue;
            lastPositive = point.Value;
            cumulative += point.Weight;
            if (target < cumulative) return point.Value;
        }
        return lastPositive;
    }
}
