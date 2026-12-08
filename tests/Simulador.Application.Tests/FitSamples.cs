using Simulador.Application.Analysis;

namespace Simulador.Application.Tests;

/// <summary>
/// Synthetic samples for the fitting tests, drawn with <see cref="Random"/> and textbook methods so they do
/// not depend on the engine's samplers. Parameters are the free parameters of <see cref="FitFamilies"/>.
/// Negative draws (possible only for the families unbounded below, with negligible probability for the
/// parameters the tests use) are drawn again, as the simulator does for times.
/// </summary>
internal static class FitSamples
{
    public static double[] Draw(FitFamily family, double[] p, int count, int seed)
    {
        var random = new Random(seed);
        var values = new double[count];
        for (var i = 0; i < count; i++)
        {
            double value;
            do value = One(family, p, random); while (value < 0);
            values[i] = value;
        }
        return values;
    }

    private static double One(FitFamily family, double[] p, Random random) => family switch
    {
        FitFamily.Exponential => -p[0] * Math.Log(Open(random)),
        FitFamily.Gamma => p[0] * Gamma(p[1], random),
        FitFamily.Erlang => Enumerable.Range(0, (int)p[1]).Sum(_ => -p[0] * Math.Log(Open(random))),
        FitFamily.Weibull => p[0] * Math.Pow(-Math.Log(Open(random)), 1 / p[1]),
        FitFamily.Lognormal => p[0] * Math.Exp(p[1] * Normal(random)),
        FitFamily.LogLogistic => p[0] * Math.Pow(Odds(random), 1 / p[1]),
        FitFamily.LogLaplace => p[0] * Math.Exp(Laplace(1 / p[1], random)),
        FitFamily.InverseGaussian => InverseGaussian(p[0], p[1], random),
        FitFamily.PearsonV => p[0] / Gamma(p[1], random),
        FitFamily.InvertedWeibull => p[0] * Math.Pow(-Math.Log(Open(random)), -1 / p[1]),
        FitFamily.Normal => p[0] + p[1] * Normal(random),
        FitFamily.Uniform => p[0] + (p[1] - p[0]) * random.NextDouble(),
        FitFamily.Logistic => p[0] + p[1] * Math.Log(Odds(random)),
        FitFamily.Laplace => p[0] + Laplace(p[1], random),
        FitFamily.ExtremeValueMax => p[0] - p[1] * Math.Log(-Math.Log(Open(random))),
        FitFamily.ExtremeValueMin => p[0] + p[1] * Math.Log(-Math.Log(Open(random))),
        FitFamily.Poisson => Poisson(p[0], random),
        FitFamily.Geometric => Geometric(p[0] / 100, random),
        FitFamily.NegativeBinomial => Enumerable.Range(0, (int)p[0]).Sum(_ => Geometric(p[1] / 100, random)),
        FitFamily.DiscreteUniform => random.Next((int)p[0], (int)p[1] + 1),
        _ => throw new ArgumentOutOfRangeException(nameof(family))
    };

    // A uniform in (0, 1], so logarithms stay finite.
    private static double Open(Random random) => 1 - random.NextDouble();

    // U/(1 − U) with U strictly between 0 and 1.
    private static double Odds(Random random)
    {
        double u;
        do u = random.NextDouble(); while (u == 0);
        return u / (1 - u);
    }

    private static double Normal(Random random) =>
        Math.Sqrt(-2 * Math.Log(Open(random))) * Math.Cos(2 * Math.PI * random.NextDouble());

    private static double Laplace(double scale, Random random)
    {
        var u = random.NextDouble() - 0.5;
        return -scale * Math.Sign(u) * Math.Log(1 - 2 * Math.Abs(u));
    }

    // Marsaglia and Tsang (2000); shapes below 1 through G(α + 1)·U^(1/α).
    private static double Gamma(double shape, Random random)
    {
        if (shape < 1) return Gamma(shape + 1, random) * Math.Pow(Open(random), 1 / shape);
        var d = shape - 1.0 / 3;
        var c = 1 / Math.Sqrt(9 * d);
        while (true)
        {
            double z, v;
            do
            {
                z = Normal(random);
                v = 1 + c * z;
            } while (v <= 0);
            v = v * v * v;
            var u = Open(random);
            if (Math.Log(u) < 0.5 * z * z + d - d * v + d * Math.Log(v)) return d * v;
        }
    }

    // Michael, Schucany and Haas (1976).
    private static double InverseGaussian(double mean, double shape, Random random)
    {
        var z = Normal(random);
        var y = z * z;
        var x = mean + mean * mean * y / (2 * shape) - mean / (2 * shape) * Math.Sqrt(4 * mean * shape * y + mean * mean * y * y);
        return random.NextDouble() <= mean / (mean + x) ? x : mean * mean / x;
    }

    private static double Poisson(double mean, Random random)
    {
        // Inversion, summing probabilities from zero; the tests use small means.
        var u = random.NextDouble();
        var k = 0;
        var probability = Math.Exp(-mean);
        var cumulative = probability;
        while (u > cumulative)
        {
            k++;
            probability *= mean / k;
            cumulative += probability;
        }
        return k;
    }

    // Failures before the first success.
    private static double Geometric(double success, Random random) =>
        Math.Floor(Math.Log(Open(random)) / Math.Log(1 - success));
}
