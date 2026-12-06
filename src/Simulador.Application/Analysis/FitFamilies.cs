using Simulador.Model;

namespace Simulador.Application.Analysis;

/// <summary>The families the fitting window tries, all with location zero, in the order ties are broken.</summary>
public enum FitFamily
{
    Exponential, Gamma, Erlang, Weibull, Lognormal, LogLogistic, LogLaplace, InverseGaussian, PearsonV, InvertedWeibull,
    Normal, Uniform, Logistic, Laplace, ExtremeValueMax, ExtremeValueMin,
    Poisson, Geometric, NegativeBinomial, DiscreteUniform
}

/// <summary>
/// Maximum-likelihood estimates, log-densities and distribution functions of the fitting families. The
/// parameters are the free ones, in this order: exponential [mean]; gamma, Erlang, Weibull, log-logistic,
/// log-Laplace, Pearson V and inverted Weibull [scale, shape]; lognormal [scale = e^μ, shape = σ]; inverse
/// Gaussian [mean, shape λ]; normal [mean, standard deviation]; uniform [minimum, maximum]; logistic,
/// Laplace and both extreme values [location, scale]; Poisson [mean]; geometric [success %]; negative
/// binomial [successes, success %]; discrete uniform [minimum, maximum]. <see cref="Create"/> turns them
/// into the editor's distributions, with location zero where the family has one.
/// </summary>
public static class FitFamilies
{
    private const double LogSqrtTwoPi = 0.91893853320467274;
    private static readonly double InverseSqrtTwoPi = 1 / Math.Sqrt(2 * Math.PI);

    public static IReadOnlyList<FitFamily> All { get; } = Array.AsReadOnly(Enum.GetValues<FitFamily>());

    public static int ParameterCount(FitFamily family) =>
        family is FitFamily.Exponential or FitFamily.Poisson or FitFamily.Geometric ? 1 : 2;

    public static bool IsDiscrete(FitFamily family) => family >= FitFamily.Poisson;

    /// <summary>Takes logarithms or inverses of the values, so a zero in the data rules the family out.</summary>
    public static bool NeedsPositive(FitFamily family) => family is >= FitFamily.Gamma and <= FitFamily.InvertedWeibull;

    public static string Label(FitFamily family) => family switch
    {
        FitFamily.Exponential => "Exponencial",
        FitFamily.Gamma => "Gamma",
        FitFamily.Erlang => "Erlang",
        FitFamily.Weibull => "Weibull",
        FitFamily.Lognormal => "Lognormal",
        FitFamily.LogLogistic => "Log-logística",
        FitFamily.LogLaplace => "Log-Laplace",
        FitFamily.InverseGaussian => "Gaussiana inversa",
        FitFamily.PearsonV => "Pearson tipo V",
        FitFamily.InvertedWeibull => "Weibull invertida",
        FitFamily.Normal => "Normal",
        FitFamily.Uniform => "Uniforme",
        FitFamily.Logistic => "Logística",
        FitFamily.Laplace => "Laplace",
        FitFamily.ExtremeValueMax => "Valor extremo de máximos (Gumbel)",
        FitFamily.ExtremeValueMin => "Valor extremo de mínimos",
        FitFamily.Poisson => "Poisson",
        FitFamily.Geometric => "Geométrica",
        FitFamily.NegativeBinomial => "Binomial negativa",
        FitFamily.DiscreteUniform => "Uniforme discreta",
        _ => throw Unknown(family)
    };

    /// <summary>
    /// The maximum-likelihood parameters, or null when the likelihood equation has no root in the range
    /// searched, when every value is the same, or when a zero rules the family out.
    /// </summary>
    public static double[]? Estimate(FitFamily family, FitData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.AllEqual || NeedsPositive(family) && data.HasZeros || IsDiscrete(family) && !data.AllIntegers) return null;
        var x = data.Values;
        double[]? estimate = family switch
        {
            FitFamily.Exponential => [data.Mean],
            FitFamily.Gamma => Gamma(x),
            FitFamily.Erlang => Erlang(x),
            FitFamily.Weibull => Weibull(x),
            FitFamily.Lognormal => Lognormal(x),
            FitFamily.LogLogistic => Logistic(Logs(x)) is { } logistic ? [Math.Exp(logistic[0]), 1 / logistic[1]] : null,
            FitFamily.LogLaplace => LogLaplace(x),
            FitFamily.InverseGaussian => InverseGaussian(x),
            FitFamily.PearsonV => Gamma(Inverses(x)) is { } gamma ? [1 / gamma[0], gamma[1]] : null,
            FitFamily.InvertedWeibull => Weibull(Inverses(x)) is { } weibull ? [1 / weibull[0], weibull[1]] : null,
            FitFamily.Normal => Normal(x),
            FitFamily.Uniform => Uniform(x),
            FitFamily.Logistic => Logistic(x),
            FitFamily.Laplace => Laplace(x),
            FitFamily.ExtremeValueMax => ExtremeValue(x, maxima: true),
            FitFamily.ExtremeValueMin => ExtremeValue(x, maxima: false),
            FitFamily.Poisson => [data.Mean],
            FitFamily.Geometric => [100 / (1 + data.Mean)],
            FitFamily.NegativeBinomial => NegativeBinomial(x),
            FitFamily.DiscreteUniform => [data.Minimum, data.Maximum],
            _ => throw Unknown(family)
        };
        return estimate is not null && Valid(family, estimate) ? estimate : null;
    }

    /// <summary>The editor's distribution with these parameters, with location zero where the family has one.</summary>
    public static Distribution Create(FitFamily family, ReadOnlySpan<double> p)
    {
        Check(family, p);
        return family switch
        {
            FitFamily.Exponential => new ExponentialDistribution(p[0]),
            FitFamily.Gamma => new ParametricDistribution(DistributionFamily.Gamma, 0, p[0], p[1]),
            FitFamily.Erlang => new ParametricDistribution(DistributionFamily.Erlang, 0, p[0], p[1]),
            FitFamily.Weibull => new ParametricDistribution(DistributionFamily.Weibull, 0, p[0], p[1]),
            FitFamily.Lognormal => new ParametricDistribution(DistributionFamily.Lognormal2, 0, p[0], p[1]),
            FitFamily.LogLogistic => new ParametricDistribution(DistributionFamily.LogLogistic, 0, p[0], p[1]),
            FitFamily.LogLaplace => new ParametricDistribution(DistributionFamily.LogLaplace, 0, p[0], p[1]),
            FitFamily.InverseGaussian => new ParametricDistribution(DistributionFamily.InverseGaussian, 0, p[0], p[1]),
            FitFamily.PearsonV => new ParametricDistribution(DistributionFamily.PearsonT5, 0, p[0], p[1]),
            FitFamily.InvertedWeibull => new ParametricDistribution(DistributionFamily.InvertedWeibull, 0, p[0], p[1]),
            FitFamily.Normal => new NormalDistribution(p[0], p[1]),
            FitFamily.Uniform => new UniformDistribution(p[0], p[1]),
            FitFamily.Logistic => new ParametricDistribution(DistributionFamily.Logistic, p[0], p[1]),
            FitFamily.Laplace => new ParametricDistribution(DistributionFamily.Laplace, p[0], p[1]),
            FitFamily.ExtremeValueMax => new ParametricDistribution(DistributionFamily.ExtremeValueMax, p[0], p[1]),
            FitFamily.ExtremeValueMin => new ParametricDistribution(DistributionFamily.ExtremeValueMin, p[0], p[1]),
            FitFamily.Poisson => new ParametricDistribution(DistributionFamily.Poisson, p[0]),
            FitFamily.Geometric => new ParametricDistribution(DistributionFamily.Geometric, p[0]),
            FitFamily.NegativeBinomial => new ParametricDistribution(DistributionFamily.NegativeBinomial, p[0], p[1]),
            FitFamily.DiscreteUniform => new ParametricDistribution(DistributionFamily.DiscreteUniform, p[0], p[1]),
            _ => throw Unknown(family)
        };
    }

    public static double LogLikelihood(FitFamily family, ReadOnlySpan<double> p, IReadOnlyList<double> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var sum = 0d;
        for (var i = 0; i < values.Count; i++) sum += LogDensity(family, p, values[i]);
        return sum;
    }

    /// <summary>The density, or for a discrete family the probability of exactly <paramref name="x"/>.</summary>
    public static double Density(FitFamily family, ReadOnlySpan<double> p, double x) => Math.Exp(LogDensity(family, p, x));

    /// <summary>
    /// The logarithm of the density (of the probability, for a discrete family), exact at zero for the
    /// families that start there.
    /// </summary>
    public static double LogDensity(FitFamily family, ReadOnlySpan<double> p, double x)
    {
        Check(family, p);
        const double None = double.NegativeInfinity;
        if (IsDiscrete(family) && !(x >= 0 && Math.Floor(x) == x)) return None;
        switch (family)
        {
            case FitFamily.Exponential:
                return x < 0 ? None : -Math.Log(p[0]) - x / p[0];
            case FitFamily.Gamma or FitFamily.Erlang:
                return x < 0 ? None : XLogY(p[1] - 1, x) - x / p[0] - p[1] * Math.Log(p[0]) - SpecialFunctions.LogGamma(p[1]);
            case FitFamily.Weibull:
                return x < 0 ? None : Math.Log(p[1] / p[0]) + XLogY(p[1] - 1, x / p[0]) - Math.Pow(x / p[0], p[1]);
            case FitFamily.Lognormal:
            {
                if (x <= 0) return None;
                var z = Math.Log(x / p[0]) / p[1];
                return -Math.Log(x) - Math.Log(p[1]) - LogSqrtTwoPi - z * z / 2;
            }
            case FitFamily.LogLogistic:
                return x < 0 ? None : Math.Log(p[1] / p[0]) + XLogY(p[1] - 1, x / p[0]) - 2 * Softplus(p[1] * Math.Log(x / p[0]));
            case FitFamily.LogLaplace:
                return x < 0 ? None : Math.Log(p[1] / (2 * p[0])) + XLogY(x < p[0] ? p[1] - 1 : -p[1] - 1, x / p[0]);
            case FitFamily.InverseGaussian:
                return x <= 0 ? None
                    : 0.5 * Math.Log(p[1]) - LogSqrtTwoPi - 1.5 * Math.Log(x) - p[1] * (x - p[0]) * (x - p[0]) / (2 * p[0] * p[0] * x);
            case FitFamily.PearsonV:
                return x <= 0 ? None : p[1] * Math.Log(p[0]) - SpecialFunctions.LogGamma(p[1]) - (p[1] + 1) * Math.Log(x) - p[0] / x;
            case FitFamily.InvertedWeibull:
                return x <= 0 ? None : Math.Log(p[1] / p[0]) + (p[1] + 1) * Math.Log(p[0] / x) - Math.Pow(p[0] / x, p[1]);
            case FitFamily.Normal:
            {
                var z = (x - p[0]) / p[1];
                return -Math.Log(p[1]) - LogSqrtTwoPi - z * z / 2;
            }
            case FitFamily.Uniform:
                return x >= p[0] && x <= p[1] ? -Math.Log(p[1] - p[0]) : None;
            case FitFamily.Logistic:
            {
                var z = Math.Abs(x - p[0]) / p[1];
                return -Math.Log(p[1]) - z - 2 * SpecialFunctions.Log1P(Math.Exp(-z));
            }
            case FitFamily.Laplace:
                return -Math.Log(2 * p[1]) - Math.Abs(x - p[0]) / p[1];
            case FitFamily.ExtremeValueMax:
            {
                var z = (x - p[0]) / p[1];
                return -Math.Log(p[1]) - z - Math.Exp(-z);
            }
            case FitFamily.ExtremeValueMin:
            {
                var z = (x - p[0]) / p[1];
                return -Math.Log(p[1]) + z - Math.Exp(z);
            }
            case FitFamily.Poisson:
                return x * Math.Log(p[0]) - p[0] - SpecialFunctions.LogGamma(x + 1);
            case FitFamily.Geometric:
            {
                var q = p[0] / 100;
                return Math.Log(q) + Failures(x, q);
            }
            case FitFamily.NegativeBinomial:
            {
                var q = p[1] / 100;
                return LogRising(p[0], x) - SpecialFunctions.LogGamma(x + 1) + p[0] * Math.Log(q) + Failures(x, q);
            }
            case FitFamily.DiscreteUniform:
                return x >= p[0] && x <= p[1] ? -Math.Log(p[1] - p[0] + 1) : None;
            default:
                throw Unknown(family);
        }
    }

    /// <summary>
    /// The probability of a value at most <paramref name="x"/>. The negative binomial adds its probabilities
    /// from zero, so it is meant for counts up to a few million.
    /// </summary>
    public static double Cdf(FitFamily family, ReadOnlySpan<double> p, double x)
    {
        Check(family, p);
        if (x <= 0 && (NeedsPositive(family) || family == FitFamily.Exponential)) return 0;
        if (IsDiscrete(family)) return DiscreteCdf(family, p, Math.Floor(x));
        switch (family)
        {
            case FitFamily.Exponential:
                return -SpecialFunctions.ExpM1(-x / p[0]);
            case FitFamily.Gamma or FitFamily.Erlang:
                return SpecialFunctions.RegularizedGammaP(p[1], x / p[0]);
            case FitFamily.Weibull:
                return -SpecialFunctions.ExpM1(-Math.Pow(x / p[0], p[1]));
            case FitFamily.Lognormal:
                return SpecialFunctions.NormalCdf(Math.Log(x / p[0]) / p[1]);
            case FitFamily.LogLogistic:
                return 1 / (1 + Math.Pow(x / p[0], -p[1]));
            case FitFamily.LogLaplace:
                return x < p[0] ? 0.5 * Math.Pow(x / p[0], p[1]) : 1 - 0.5 * Math.Pow(p[0] / x, p[1]);
            case FitFamily.InverseGaussian:
            {
                // Φ(z₁) + e^(2λ/μ)·Φ(−z₂), with e^(2λ/μ)·φ(z₂) = φ(z₁), so nothing overflows.
                var root = Math.Sqrt(p[1] / x);
                var z1 = root * (x / p[0] - 1);
                var z2 = root * (x / p[0] + 1);
                return SpecialFunctions.NormalCdf(z1) + InverseSqrtTwoPi * Math.Exp(-z1 * z1 / 2) * SpecialFunctions.NormalTailRatio(z2);
            }
            case FitFamily.PearsonV:
                return SpecialFunctions.RegularizedGammaQ(p[1], p[0] / x);
            case FitFamily.InvertedWeibull:
                return Math.Exp(-Math.Pow(p[0] / x, p[1]));
            case FitFamily.Normal:
                return SpecialFunctions.NormalCdf((x - p[0]) / p[1]);
            case FitFamily.Uniform:
                return x <= p[0] ? 0 : x >= p[1] ? 1 : (x - p[0]) / (p[1] - p[0]);
            case FitFamily.Logistic:
                return 1 / (1 + Math.Exp(-(x - p[0]) / p[1]));
            case FitFamily.Laplace:
            {
                var z = (x - p[0]) / p[1];
                return z < 0 ? 0.5 * Math.Exp(z) : 1 - 0.5 * Math.Exp(-z);
            }
            case FitFamily.ExtremeValueMax:
                return Math.Exp(-Math.Exp(-(x - p[0]) / p[1]));
            case FitFamily.ExtremeValueMin:
                return -SpecialFunctions.ExpM1(-Math.Exp((x - p[0]) / p[1]));
            default:
                throw Unknown(family);
        }
    }

    /// <summary>
    /// The probability of a value above <paramref name="x"/>, computed directly for the continuous families so
    /// that it keeps its digits far in the right tail, where 1 − F would round to zero. For a discrete
    /// family it is 1 − F.
    /// </summary>
    public static double Survival(FitFamily family, ReadOnlySpan<double> p, double x)
    {
        Check(family, p);
        if (x <= 0 && (NeedsPositive(family) || family == FitFamily.Exponential)) return 1;
        if (IsDiscrete(family)) return 1 - DiscreteCdf(family, p, Math.Floor(x));
        switch (family)
        {
            case FitFamily.Exponential:
                return Math.Exp(-x / p[0]);
            case FitFamily.Gamma or FitFamily.Erlang:
                return SpecialFunctions.RegularizedGammaQ(p[1], x / p[0]);
            case FitFamily.Weibull:
                return Math.Exp(-Math.Pow(x / p[0], p[1]));
            case FitFamily.Lognormal:
                return SpecialFunctions.NormalCdf(-Math.Log(x / p[0]) / p[1]);
            case FitFamily.LogLogistic:
                return 1 / (1 + Math.Pow(x / p[0], p[1]));
            case FitFamily.LogLaplace:
                return x < p[0] ? 1 - 0.5 * Math.Pow(x / p[0], p[1]) : 0.5 * Math.Pow(p[0] / x, p[1]);
            case FitFamily.InverseGaussian:
            {
                // Φ(−z₁) − e^(2λ/μ)·Φ(−z₂) = φ(z₁)·(R(z₁) − R(z₂)) when z₁ ≥ 0, with R(z) = Φ(−z)/φ(z).
                var root = Math.Sqrt(p[1] / x);
                var z1 = root * (x / p[0] - 1);
                var z2 = root * (x / p[0] + 1);
                var density = InverseSqrtTwoPi * Math.Exp(-z1 * z1 / 2);
                return z1 >= 0
                    ? density * (SpecialFunctions.NormalTailRatio(z1) - SpecialFunctions.NormalTailRatio(z2))
                    : SpecialFunctions.NormalCdf(-z1) - density * SpecialFunctions.NormalTailRatio(z2);
            }
            case FitFamily.PearsonV:
                return SpecialFunctions.RegularizedGammaP(p[1], p[0] / x);
            case FitFamily.InvertedWeibull:
                return -SpecialFunctions.ExpM1(-Math.Pow(p[0] / x, p[1]));
            case FitFamily.Normal:
                return SpecialFunctions.NormalCdf(-(x - p[0]) / p[1]);
            case FitFamily.Uniform:
                return x <= p[0] ? 1 : x >= p[1] ? 0 : (p[1] - x) / (p[1] - p[0]);
            case FitFamily.Logistic:
                return 1 / (1 + Math.Exp((x - p[0]) / p[1]));
            case FitFamily.Laplace:
            {
                var z = (x - p[0]) / p[1];
                return z < 0 ? 1 - 0.5 * Math.Exp(z) : 0.5 * Math.Exp(-z);
            }
            case FitFamily.ExtremeValueMax:
                return -SpecialFunctions.ExpM1(-Math.Exp(-(x - p[0]) / p[1]));
            case FitFamily.ExtremeValueMin:
                return Math.Exp(-Math.Exp((x - p[0]) / p[1]));
            default:
                throw Unknown(family);
        }
    }

    // P(X ≤ m) for a whole m.
    private static double DiscreteCdf(FitFamily family, ReadOnlySpan<double> p, double m)
    {
        if (m < 0) return 0;
        switch (family)
        {
            case FitFamily.Poisson:
                return SpecialFunctions.RegularizedGammaQ(m + 1, p[0]);
            case FitFamily.Geometric:
                return -SpecialFunctions.ExpM1((m + 1) * SpecialFunctions.Log1P(-p[0] / 100));
            case FitFamily.DiscreteUniform:
                return m < p[0] ? 0 : m >= p[1] ? 1 : (m - p[0] + 1) / (p[1] - p[0] + 1);
            default:
            {
                // Negative binomial: the probabilities from zero, stopping once past the mode they vanish.
                var mode = p[0] > 1 ? (p[0] - 1) * (1 - p[1] / 100) / (p[1] / 100) : 0;
                var sum = 0d;
                for (var k = 0d; k <= m; k++)
                {
                    var probability = Math.Exp(LogDensity(family, p, k));
                    sum += probability;
                    if (probability == 0 && k > mode) break;
                }
                return Math.Min(sum, 1);
            }
        }
    }

    private static void Check(FitFamily family, ReadOnlySpan<double> p)
    {
        if (p.Length != ParameterCount(family))
            throw new ArgumentException($"{family} takes {ParameterCount(family)} parameters.", nameof(p));
    }

    private static bool Valid(FitFamily family, double[] p)
    {
        if (!Array.TrueForAll(p, double.IsFinite)) return false;
        return family switch
        {
            FitFamily.Exponential => p[0] > 0,
            FitFamily.Uniform => p[1] > p[0],
            FitFamily.Normal or FitFamily.Logistic or FitFamily.Laplace or FitFamily.ExtremeValueMax or FitFamily.ExtremeValueMin => p[1] > 0,
            FitFamily.Poisson => p[0] > 0,
            FitFamily.Geometric => p[0] is > 0 and <= 100,
            FitFamily.NegativeBinomial => p[0] >= 1 && p[1] is > 0 and <= 100,
            FitFamily.DiscreteUniform => p[1] > p[0],
            _ => p[0] > 0 && p[1] > 0
        };
    }

    // Shape k solves ln k − ψ(k) = ln x̄ − mean(ln x), the right side written without cancellation; scale x̄/k.
    private static double[]? Gamma(double[] x)
    {
        var mean = Average(x);
        var gap = 0d;
        foreach (var value in x) gap -= SpecialFunctions.Log1P((value - mean) / mean);
        gap /= x.Length;
        return LogBisect(shape => LogMinusDigamma(shape) - gap, 1e-8, 1e15) is { } k ? [mean / k, k] : null;
    }

    // The whole neighbours of the gamma shape (at least 1) with the scale x̄/m that each makes best; ties keep the smaller.
    private static double[]? Erlang(double[] x)
    {
        if (Gamma(x) is not { } gamma) return null;
        var mean = Average(x);
        double[]? best = null;
        var bestLikelihood = double.NegativeInfinity;
        foreach (var shape in new[] { Math.Max(1, Math.Floor(gamma[1])), Math.Max(1, Math.Ceiling(gamma[1])) }.Distinct())
        {
            if (shape > DistributionFamilies.LargestCount) continue;
            double[] candidate = [mean / shape, shape];
            var likelihood = LogLikelihood(FitFamily.Erlang, candidate, x);
            if (likelihood > bestLikelihood)
            {
                best = candidate;
                bestLikelihood = likelihood;
            }
        }
        return best;
    }

    // With y = x / max in (0, 1], the shape α solves Σyᵅ ln y / Σyᵅ − 1/α = mean(ln y), whose left side grows
    // with α; the scale is max·(mean yᵅ)^(1/α).
    private static double[]? Weibull(double[] x)
    {
        var max = x.Max();
        var logs = new double[x.Length];
        var meanLog = 0d;
        for (var i = 0; i < x.Length; i++)
        {
            logs[i] = Math.Log(x[i] / max);
            meanLog += logs[i];
        }
        meanLog /= x.Length;
        double Equation(double shape)
        {
            double weights = 0, weighted = 0;
            foreach (var log in logs)
            {
                var weight = Math.Exp(shape * log);
                weights += weight;
                weighted += weight * log;
            }
            return weighted / weights - 1 / shape - meanLog;
        }
        if (LogBisect(Equation, 1e-6, 1e6) is not { } alpha) return null;
        var sum = 0d;
        foreach (var log in logs) sum += Math.Exp(alpha * log);
        return [max * Math.Exp(Math.Log(sum / x.Length) / alpha), alpha];
    }

    private static double[] Lognormal(double[] x)
    {
        var (mean, deviation) = MeanAndDeviation(Logs(x));
        return [Math.Exp(mean), deviation];
    }

    private static double[]? InverseGaussian(double[] x)
    {
        var mean = Average(x);
        var sum = 0d;
        foreach (var value in x) sum += (mean - value) / (value * mean);
        return sum > 0 ? [mean, x.Length / sum] : null;
    }

    private static double[] Normal(double[] x)
    {
        var (mean, deviation) = MeanAndDeviation(x);
        return [mean, deviation];
    }

    // Half a gap between values past each end, so the largest and smallest stay inside; never below zero.
    private static double[] Uniform(double[] x)
    {
        double min = x.Min(), max = x.Max();
        var gap = (max - min) / (x.Length - 1);
        return [Math.Max(0, min - gap), max + gap];
    }

    // Newton's method on the score of (μ, s), with the analytic Hessian and step halving on ln L, from the
    // median and the scale of the moments. With t = tanh(z/2): ∂/∂μ = Σt/s and ∂/∂s = (Σzt − n)/s. Near the
    // top (a Newton step below a millionth of s) the gain of a step is smaller than the rounding of ln L, so
    // comparing ln L would decide at random: there the step is taken as is and the score decides when to stop.
    private static double[]? Logistic(double[] x)
    {
        var n = x.Length;
        var mu = Median(x);
        var s = MeanAndDeviation(x).Deviation * Math.Sqrt(3) / Math.PI;
        if (!(s > 0)) return null;
        var current = LogisticLikelihood(x, mu, s);
        for (var iteration = 0; iteration < 500; iteration++)
        {
            double sumT = 0, sumZT = 0, sumD = 0, sumZD = 0, sumZZD = 0;
            foreach (var value in x)
            {
                var z = (value - mu) / s;
                var t = Math.Tanh(z / 2);
                var d = (1 - t * t) / 2;
                sumT += t;
                sumZT += z * t;
                sumD += d;
                sumZD += z * d;
                sumZZD += z * z * d;
            }
            if (Math.Abs(sumT) < 1e-12 * n && Math.Abs(sumZT - n) < 1e-12 * n) break;
            double gMu = sumT / s, gS = (sumZT - n) / s;
            double a = -sumD / (s * s), b = (-sumZD - sumT) / (s * s), c = (n - 2 * sumZT - sumZZD) / (s * s);
            var determinant = a * c - b * b;
            var newton = a < 0 && determinant > 0;
            double stepMu, stepS;
            if (newton)
            {
                stepMu = (b * gS - c * gMu) / determinant;
                stepS = (b * gMu - a * gS) / determinant;
            }
            else
            {
                stepMu = gMu * s * s / n;
                stepS = gS * s * s / n;
            }
            if (newton && Math.Abs(stepMu) <= 1e-6 * s && Math.Abs(stepS) <= 1e-6 * s)
            {
                mu += stepMu;
                s += stepS;
                if (Math.Abs(stepMu) <= 1e-15 * (Math.Abs(mu) + s) && Math.Abs(stepS) <= 1e-15 * s) break;
                current = LogisticLikelihood(x, mu, s);
                continue;
            }
            var improved = false;
            for (var halving = 0; halving < 60 && !improved; halving++)
            {
                var next = s + stepS > 0 ? LogisticLikelihood(x, mu + stepMu, s + stepS) : double.NaN;
                if (!(next >= current))
                {
                    stepMu /= 2;
                    stepS /= 2;
                    continue;
                }
                mu += stepMu;
                s += stepS;
                current = next;
                improved = true;
            }
            if (!improved || Math.Abs(stepMu) <= 1e-15 * (Math.Abs(mu) + s) && Math.Abs(stepS) <= 1e-15 * s) break;
        }
        return [mu, s];
    }

    private static double LogisticLikelihood(double[] x, double mu, double s)
    {
        var sum = 0d;
        foreach (var value in x)
        {
            var z = Math.Abs(value - mu) / s;
            sum -= z + 2 * SpecialFunctions.Log1P(Math.Exp(-z));
        }
        return sum - x.Length * Math.Log(s);
    }

    // Laplace on the logarithms: [e^median, 1 / deviation].
    private static double[] LogLaplace(double[] x)
    {
        var laplace = Laplace(Logs(x));
        return [Math.Exp(laplace[0]), 1 / laplace[1]];
    }

    // The median and the mean absolute deviation from it (with an even count, any point between the two
    // middle values gives the same deviation).
    private static double[] Laplace(double[] sorted)
    {
        var median = Median(sorted);
        var deviation = 0d;
        foreach (var value in sorted) deviation += Math.Abs(value - median);
        return [median, deviation / sorted.Length];
    }

    // On the gaps y ≥ 0 from the smallest value (maxima) or to the largest (minima), the scale β solves
    // ȳ − Σy·e^(−y/β) / Σe^(−y/β) = β and the location comes from ln(mean e^(−y/β)).
    private static double[]? ExtremeValue(double[] x, bool maxima)
    {
        double min = x.Min(), max = x.Max();
        var gaps = Array.ConvertAll(x, value => maxima ? value - min : max - value);
        var mean = Average(gaps);
        double Equation(double beta)
        {
            double weights = 0, weighted = 0;
            foreach (var gap in gaps)
            {
                var weight = Math.Exp(-gap / beta);
                weights += weight;
                weighted += weight * gap;
            }
            return mean - weighted / weights - beta;
        }
        if (!(mean > 0) || LogBisect(Equation, mean * 1e-12, mean) is not { } scale) return null;
        var sum = 0d;
        foreach (var gap in gaps) sum += Math.Exp(-gap / scale);
        var shift = scale * Math.Log(sum / gaps.Length);
        return maxima ? [min - shift, scale] : [max + shift, scale];
    }

    // For r successes the most likely probability is r/(r + x̄), in percent. The whole r is the one with the
    // largest profile likelihood (which rises and then falls): doubling from 1 until it falls, then narrowing
    // that stretch by thirds, up to a million. It needs more variance than mean (dividing by n); otherwise
    // the likelihood keeps growing towards the Poisson and there is no estimate.
    private static double[]? NegativeBinomial(double[] sorted)
    {
        var (mean, deviation) = MeanAndDeviation(sorted);
        if (!(deviation * deviation > mean)) return null;
        var counts = new List<(double Value, int Count)>();
        foreach (var value in sorted)
            if (counts.Count > 0 && counts[^1].Value == value) counts[^1] = (value, counts[^1].Count + 1);
            else counts.Add((value, 1));
        var n = sorted.Length;
        double Profile(long successes)
        {
            var sum = 0d;
            foreach (var (value, count) in counts) sum += count * LogRising(successes, value);
            return sum - n * successes * SpecialFunctions.Log1P(mean / successes) - n * mean * SpecialFunctions.Log1P(successes / mean);
        }

        const long Largest = 1_000_000;
        long low = 1, high = 1;
        var highValue = Profile(1);
        while (high < Largest)
        {
            var next = Math.Min(2 * high, Largest);
            var nextValue = Profile(next);
            if (nextValue <= highValue)
            {
                high = next;
                break;
            }
            (low, high, highValue) = (high, next, nextValue);
        }
        while (high - low > 2)
        {
            var third = (high - low) / 3;
            if (Profile(low + third) < Profile(high - third)) low += third + 1;
            else high -= third + 1;
        }
        var best = low;
        var bestValue = Profile(low);
        for (var successes = low + 1; successes <= high; successes++)
            if (Profile(successes) is var value && value > bestValue) (best, bestValue) = (successes, value);
        return [best, 100 * best / (best + mean)];
    }

    // Bisection on the logarithm of a positive root bracketed by a change of sign; null without one.
    private static double? LogBisect(Func<double, double> f, double low, double high)
    {
        var fLow = f(low);
        var fHigh = f(high);
        if (double.IsNaN(fLow) || double.IsNaN(fHigh)) return null;
        if (fLow == 0) return low;
        if (fHigh == 0) return high;
        if (fLow > 0 == fHigh > 0) return null;
        for (var i = 0; i < 200 && high > low * (1 + 4e-16); i++)
        {
            var middle = Math.Sqrt(low) * Math.Sqrt(high);
            if (middle <= low || middle >= high) break;
            var value = f(middle);
            if (value == 0) return middle;
            if (value > 0 == fLow > 0) low = middle;
            else high = middle;
        }
        return Math.Sqrt(low) * Math.Sqrt(high);
    }

    // ln k − ψ(k); from k = 10 on, the asymptotic series, so large shapes keep their precision.
    private static double LogMinusDigamma(double k)
    {
        if (k < 10) return Math.Log(k) - SpecialFunctions.Digamma(k);
        var f = 1 / (k * k);
        return 0.5 / k + f * (1.0 / 12 - f * (1.0 / 120 - f * (1.0 / 252 - f * (1.0 / 240 - f * (1.0 / 132 - f * (691.0 / 32760 - f / 12))))));
    }

    // ln Γ(r + k) − ln Γ(r) for a whole k ≥ 0. From r = 10 on it is Stirling's series written as a difference,
    // so a large r keeps its digits instead of subtracting two huge logarithms.
    private static double LogRising(double r, double k)
    {
        if (k == 0) return 0;
        if (r < 10) return SpecialFunctions.LogGamma(r + k) - SpecialFunctions.LogGamma(r);
        var z = r + k;
        return (r - 0.5) * SpecialFunctions.Log1P(k / r) + k * Math.Log(z) - k + StirlingTail(z) - StirlingTail(r);
    }

    // ln Γ(z) − [(z − ½) ln z − z + ½ ln 2π] for z ≥ 10, to below 1e-16.
    private static double StirlingTail(double z)
    {
        var f = 1 / (z * z);
        return (1.0 / 12 - f * (1.0 / 360 - f * (1.0 / 1260 - f * (1.0 / 1680 - f * (1.0 / 1188 - f * (691.0 / 360360 - f / 156)))))) / z;
    }

    // k·ln(1 − q) failures, with no failures worth nothing even when q = 1.
    private static double Failures(double k, double q) => k == 0 ? 0 : k * SpecialFunctions.Log1P(-q);

    // a·ln y with 0·ln 0 = 0, so densities that start at zero are exact there.
    private static double XLogY(double a, double y) => a == 0 ? 0 : a * Math.Log(y);

    // ln(1 + e^t) without overflow.
    private static double Softplus(double t) => t > 0 ? t + SpecialFunctions.Log1P(Math.Exp(-t)) : SpecialFunctions.Log1P(Math.Exp(t));

    private static double[] Logs(double[] x) => Array.ConvertAll(x, Math.Log);

    private static double[] Inverses(double[] x) => Array.ConvertAll(x, value => 1 / value);

    private static double Average(double[] x)
    {
        var sum = 0d;
        foreach (var value in x) sum += value;
        return sum / x.Length;
    }

    // Mean and the maximum-likelihood standard deviation (dividing by n).
    private static (double Mean, double Deviation) MeanAndDeviation(double[] x)
    {
        var mean = Average(x);
        var squares = 0d;
        foreach (var value in x) squares += (value - mean) * (value - mean);
        return (mean, Math.Sqrt(squares / x.Length));
    }

    private static double Median(double[] sorted)
    {
        var half = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[half] : (sorted[half - 1] + sorted[half]) / 2;
    }

    private static ArgumentOutOfRangeException Unknown(FitFamily family) => new(nameof(family), family, "Unknown fitting family.");
}
