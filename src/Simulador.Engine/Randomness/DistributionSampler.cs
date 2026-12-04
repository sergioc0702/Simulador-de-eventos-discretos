using Simulador.Model;

namespace Simulador.Engine.Randomness;

/// <summary>Draws durations from model distributions. Constants never consume random numbers.</summary>
internal static class DistributionSampler
{
    internal static double Sample(Distribution distribution, ref RandomStream random) => distribution switch
    {
        ConstantDistribution constant => constant.Value,
        UniformDistribution uniform => Uniform(uniform, random.NextDouble()),
        // Inverse transform; 1 − u lies in (0, 1], so the logarithm is finite.
        ExponentialDistribution exponential => -exponential.Mean * Math.Log(1 - random.NextDouble()),
        TriangularDistribution triangular => Triangular(triangular, random.NextDouble()),
        NormalDistribution normal => TruncatedNormal(normal, ref random),
        EmpiricalDistribution empirical => Empirical(empirical, random.NextDouble()),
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
