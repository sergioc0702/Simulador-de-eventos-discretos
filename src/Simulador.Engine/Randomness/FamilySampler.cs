using Simulador.Model;

namespace Simulador.Engine.Randomness;

/// <summary>
/// Raw draws of the parametric families, with no truncation: expressions use them as they are and
/// <see cref="DistributionSampler"/> redraws negative or non-finite values for times. Parameters are
/// assumed valid (see <see cref="DistributionFamilies.Problem"/>). Every method consumes a number of
/// uniforms fixed by the code and the values drawn, so a seed always repeats the same sequence.
/// </summary>
internal static class FamilySampler
{
    private const double TwoPi = 2 * Math.PI;

    internal static double Draw(DistributionFamily family, ReadOnlySpan<double> p, ref RandomStream random)
    {
        switch (family)
        {
            case DistributionFamily.Gamma or DistributionFamily.Erlang:
                return p[0] + p[1] * StandardGamma(p[2], ref random);
            case DistributionFamily.Weibull:
                return p[0] + p[1] * Math.Pow(-Math.Log(1 - random.NextDouble()), 1 / p[2]);
            case DistributionFamily.Lognormal:
                return p[0] + Math.Exp(p[1] + p[2] * StandardNormal(ref random));
            case DistributionFamily.Lognormal2:
                return p[0] + p[1] * Math.Exp(p[2] * StandardNormal(ref random));
            case DistributionFamily.LognormalMeanStdDev:
            {
                var (location, scale) = DistributionFamilies.LognormalFromMeanStdDev(p[0], p[1]);
                return location + scale * Math.Exp(DistributionFamilies.MeanStdDevShape * StandardNormal(ref random));
            }
            case DistributionFamily.LogLogistic:
            {
                var u = OpenUnit(ref random);
                return p[0] + p[1] * Math.Pow(u / (1 - u), 1 / p[2]);
            }
            case DistributionFamily.LogLaplace:
            {
                var u = OpenUnit(ref random);
                return u < 0.5
                    ? p[0] + p[1] * Math.Pow(2 * u, 1 / p[2])
                    : p[0] + p[1] * Math.Pow(2 * (1 - u), -1 / p[2]);
            }
            case DistributionFamily.InverseGaussian:
                return p[0] + InverseGaussian(p[1], p[2], ref random);
            case DistributionFamily.PearsonT5:
                return p[0] + p[1] / StandardGamma(p[2], ref random);
            case DistributionFamily.PearsonT6:
            {
                var numerator = StandardGamma(p[2], ref random);
                return p[0] + p[1] * numerator / StandardGamma(p[3], ref random);
            }
            case DistributionFamily.InvertedWeibull:
                return p[0] + p[1] * Math.Pow(-Math.Log(OpenUnit(ref random)), -1 / p[2]);
            case DistributionFamily.Pareto:
                return p[0] * Math.Pow(OpenUnit(ref random), -1 / p[1]);
            case DistributionFamily.JohnsonBounded:
                return p[0] + (p[1] - p[0]) / (1 + Math.Exp(-(StandardNormal(ref random) - p[2]) / p[3]));
            case DistributionFamily.JohnsonUnbounded:
                return p[0] + p[1] * Math.Sinh((StandardNormal(ref random) - p[2]) / p[3]);
            case DistributionFamily.Beta:
                return p[0] + (p[1] - p[0]) * Beta(p[2], p[3], ref random);
            case DistributionFamily.Logistic:
            {
                var u = OpenUnit(ref random);
                return p[0] + p[1] * Math.Log(u / (1 - u));
            }
            case DistributionFamily.Laplace:
            {
                var u = OpenUnit(ref random);
                return u < 0.5 ? p[0] + p[1] * Math.Log(2 * u) : p[0] - p[1] * Math.Log(2 * (1 - u));
            }
            case DistributionFamily.Cauchy:
                return p[0] + p[1] * Math.Tan(Math.PI * (OpenUnit(ref random) - 0.5));
            case DistributionFamily.ExtremeValueMax:
                return p[0] - p[1] * Math.Log(-Math.Log(OpenUnit(ref random)));
            case DistributionFamily.ExtremeValueMin:
                return p[0] + p[1] * Math.Log(-Math.Log(OpenUnit(ref random)));
            case DistributionFamily.Poisson:
                return Poisson(p[0], ref random);
            case DistributionFamily.Binomial:
                return Binomial(p[0], p[1] / 100, (100 - p[1]) / 100, ref random);
            case DistributionFamily.Bernoulli:
                return random.NextDouble() * 100 < p[0] ? p[1] : p[2];
            case DistributionFamily.Geometric:
                return Geometric(p[0] / 100, (100 - p[0]) / 100, ref random);
            case DistributionFamily.NegativeBinomial:
            {
                // Gamma–Poisson mixture: failures before the s-th success, with any success probability.
                var q = (100 - p[1]) / 100;
                if (q == 0) return 0;
                return Poisson(StandardGamma(p[0], ref random) * q / (p[1] / 100), ref random);
            }
            case DistributionFamily.Hypergeometric:
                return Hypergeometric(p[0], p[1], p[2], ref random);
            case DistributionFamily.Logarithmic:
                return Logarithmic(p[0], ref random);
            case DistributionFamily.DiscreteUniform:
            {
                var count = p[1] - p[0] + 1;
                return Math.Min(p[1], p[0] + Math.Floor(random.NextDouble() * count));
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(family), family, "Unknown family.");
        }
    }

    /// <summary>Uniform in (0, 1), never 0 or 1, so logarithms and ratios stay finite.</summary>
    private static double OpenUnit(ref RandomStream random) => ((random.NextUInt64() >> 11) + 0.5) * (1.0 / (1UL << 53));

    /// <summary>Box-Muller, cosine branch only, as the normal distribution: two uniforms per value.</summary>
    private static double StandardNormal(ref RandomStream random)
    {
        var radius = Math.Sqrt(-2 * Math.Log(1 - random.NextDouble()));
        return radius * Math.Cos(TwoPi * random.NextDouble());
    }

    /// <summary>Gamma of scale 1 by Marsaglia and Tsang (2000); shapes below 1 use G(α + 1)·U^(1/α).</summary>
    private static double StandardGamma(double shape, ref RandomStream random)
    {
        if (shape < 1)
        {
            var boosted = StandardGamma(shape + 1, ref random);
            return boosted * Math.Pow(OpenUnit(ref random), 1 / shape);
        }
        var d = shape - 1.0 / 3;
        var c = 1 / Math.Sqrt(9 * d);
        while (true)
        {
            double x, v;
            do
            {
                x = StandardNormal(ref random);
                v = 1 + c * x;
            } while (v <= 0);
            v = v * v * v;
            var u = OpenUnit(ref random);
            if (u < 1 - 0.0331 * x * x * x * x) return d * v;
            if (Math.Log(u) < 0.5 * x * x + d * (1 - v + Math.Log(v))) return d * v;
        }
    }

    private static double Beta(double shape1, double shape2, ref RandomStream random)
    {
        while (true)
        {
            var first = StandardGamma(shape1, ref random);
            var sum = first + StandardGamma(shape2, ref random);
            // Both can underflow to zero with tiny shapes; draw again instead of dividing zero by zero.
            if (sum > 0) return first / sum;
        }
    }

    /// <summary>Michael, Schucany and Haas (1976), with x written as μ/(1 + a + √(a² + 2a)) to avoid cancellation.</summary>
    private static double InverseGaussian(double mean, double shape, ref RandomStream random)
    {
        var z = StandardNormal(ref random);
        var a = mean * z * z / (2 * shape);
        var x = mean / (1 + a + Math.Sqrt(a * a + 2 * a));
        return random.NextDouble() * (mean + x) <= mean ? x : mean * mean / x;
    }

    /// <summary>Failures before the first success: ⌊ln U / ln q⌋, so P(X ≥ k) = qᵏ.</summary>
    private static double Geometric(double success, double failure, ref RandomStream random)
    {
        var u = OpenUnit(ref random);
        if (failure == 0) return 0;
        return Math.Floor(Math.Log(u) / SpecialFunctions.Log1P(-success));
    }

    /// <summary>
    /// Kemp (1981): X = 1 + ⌊ln V / ln q⌋ with q = 1 − (1 − θ)^U is exactly logarithmic, since integrating the
    /// geometric probabilities over U gives −θᵏ/(k·ln(1 − θ)).
    /// </summary>
    private static double Logarithmic(double theta, ref RandomStream random)
    {
        var v = OpenUnit(ref random);
        var q = -SpecialFunctions.ExpM1(SpecialFunctions.Log1P(-theta) * random.NextDouble());
        if (q <= 0) return 1;
        return 1 + Math.Floor(Math.Log(v) / Math.Log(q));
    }

    private static double Poisson(double mean, ref RandomStream random)
    {
        if (mean <= 0) return 0;
        var mode = Math.Floor(mean);
        var logMean = Math.Log(mean);
        var atMode = Math.Exp(mode * logMean - mean - SpecialFunctions.LogGamma(mode + 1));
        return ChopDown(random.NextDouble(), mode, 0, double.PositiveInfinity, atMode, Pmf.Poisson, mean, 0, 0);
    }

    private static double Binomial(double trials, double success, double failure, ref RandomStream random)
    {
        var u = random.NextDouble();
        if (success == 0) return 0;
        if (failure == 0) return trials;
        var mode = Math.Min(trials, Math.Floor((trials + 1) * success));
        var logAtMode = SpecialFunctions.LogGamma(trials + 1) - SpecialFunctions.LogGamma(mode + 1)
            - SpecialFunctions.LogGamma(trials - mode + 1) + mode * Math.Log(success) + (trials - mode) * Math.Log(failure);
        return ChopDown(u, mode, 0, trials, Math.Exp(logAtMode), Pmf.Binomial, trials, success / failure, 0);
    }

    private static double Hypergeometric(double draws, double successes, double population, ref RandomStream random)
    {
        var u = random.NextDouble();
        var lowest = Math.Max(0, draws + successes - population);
        var highest = Math.Min(draws, successes);
        if (lowest == highest) return lowest;
        var mode = Math.Clamp(Math.Floor((draws + 1) * (successes + 1) / (population + 2)), lowest, highest);
        var others = population - successes;
        var logAtMode = LogChoose(successes, mode) + LogChoose(others, draws - mode) - LogChoose(population, draws);
        return ChopDown(u, mode, lowest, highest, Math.Exp(logAtMode), Pmf.Hypergeometric, draws, successes, others);
    }

    private static double LogChoose(double n, double k) =>
        SpecialFunctions.LogGamma(n + 1) - SpecialFunctions.LogGamma(k + 1) - SpecialFunctions.LogGamma(n - k + 1);

    /// <summary>
    /// Inversion that starts at the mode and alternates one step down and one step up, using the ratio of
    /// neighbouring probabilities. It visits every value once, so it inverts a reordered distribution
    /// function exactly, with one uniform and about one standard deviation of steps. A direction stops at
    /// its bound or once its probability underflows (the families are unimodal); if rounding leaves a
    /// remainder after both stop, the mode is returned.
    /// </summary>
    private static double ChopDown(double u, double mode, double lowest, double highest, double atMode,
        Pmf pmf, double a, double b, double c)
    {
        if (u < atMode) return mode;
        u -= atMode;
        double kDown = mode, kUp = mode, pDown = atMode, pUp = atMode;
        var downOpen = mode > lowest;
        var upOpen = mode < highest;
        while (downOpen || upOpen)
        {
            if (downOpen)
            {
                pDown *= Down(pmf, kDown, a, b, c);
                kDown--;
                if (u < pDown) return kDown;
                u -= pDown;
                downOpen = kDown > lowest && pDown > 0;
            }
            if (upOpen)
            {
                pUp *= Up(pmf, kUp, a, b, c);
                kUp++;
                if (u < pUp) return kUp;
                u -= pUp;
                upOpen = kUp < highest && pUp > 0;
            }
        }
        return mode;
    }

    private enum Pmf { Poisson, Binomial, Hypergeometric }

    /// <summary>P(k + 1) / P(k). Poisson: a = mean. Binomial: a = trials, b = p/q. Hypergeometric: a = draws,
    /// b = successes in the population, c = the other members.</summary>
    private static double Up(Pmf pmf, double k, double a, double b, double c) => pmf switch
    {
        Pmf.Poisson => a / (k + 1),
        Pmf.Binomial => (a - k) / (k + 1) * b,
        _ => (b - k) * (a - k) / ((k + 1) * (c - a + k + 1))
    };

    /// <summary>P(k − 1) / P(k), with the same parameters as <see cref="Up"/>.</summary>
    private static double Down(Pmf pmf, double k, double a, double b, double c) => pmf switch
    {
        Pmf.Poisson => k / a,
        Pmf.Binomial => k / (a - k + 1) / b,
        _ => k * (c - a + k) / ((b - k + 1) * (a - k + 1))
    };
}
