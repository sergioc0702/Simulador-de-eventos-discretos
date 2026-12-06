using System.Globalization;
using Simulador.Model;

namespace Simulador.Application.Analysis;

/// <summary>What the goodness-of-fit tests say about a family, or why it has no estimate.</summary>
public enum FitVerdict
{
    /// <summary>Neither test rejects it at 5 %: «sin evidencia en contra», not «aceptada».</summary>
    NoEvidenceAgainst,
    Rejected,
    NotEstimated,
    /// <summary>Ruled out by the data, such as a zero for a family that takes logarithms.</summary>
    Excluded
}

/// <param name="Parameters">The exact free parameters (see <see cref="FitFamilies"/>); empty without an estimate.</param>
/// <param name="Exact">The fitted distribution with the exact estimates; null without an estimate.</param>
/// <param name="ForUse">The same with six significant digits (the exact one if rounding spoils it), or null
/// when it is not valid as a time.</param>
/// <param name="KolmogorovSmirnov">√n·D.</param>
/// <param name="AndersonDarling">A², NaN for a discrete family.</param>
/// <param name="Note">Why it was rejected, left out or cannot be used, in Spanish; empty otherwise.</param>
public sealed record FitCandidate(FitFamily Family, string Label, IReadOnlyList<double> Parameters, Distribution? Exact,
    Distribution? ForUse, double LogLikelihood, double Aic, double KolmogorovSmirnov, double AndersonDarling, FitVerdict Verdict,
    string Note);

/// <param name="Constant">The value when every value is the same: then nothing is fitted.</param>
/// <param name="Discrete">Empty unless every value is whole and at most <see cref="DistributionFit.LargestDiscreteValue"/>.</param>
public sealed record FitReport(FitData Data, double? Constant, IReadOnlyList<FitCandidate> Continuous, IReadOnlyList<FitCandidate> Discrete);

/// <summary>
/// Fits every family by maximum likelihood and ranks them by AIC = 2k − 2 ln L, continuous and discrete
/// apart (one uses densities, the other probabilities); ties keep the catalog order and families without an
/// estimate go last. Kolmogorov–Smirnov and Anderson–Darling are shown as absolute tests with the 5 %
/// critical values for known parameters: with estimated parameters the true ones are smaller, so passing
/// them means «rejected» for sure and staying below means only «no evidence against».
/// </summary>
public static class DistributionFit
{
    public const double KolmogorovSmirnovLimit = 1.358;
    public const double AndersonDarlingLimit = 2.492;

    /// <summary>Largest value for the discrete families, so their probabilities add up exactly and quickly.</summary>
    public const double LargestDiscreteValue = 1_000_000;

    private const string ZerosNote = "Hay ceros en los datos y esta familia toma el logaritmo o el inverso de cada valor.";
    private const string NoRootNote = "No se pudo estimar: la ecuación de máxima verosimilitud no tiene solución con estos datos.";
    private const string PoissonNote = "La varianza no supera la media: usa Poisson.";
    private const string EdgeNote = "Anderson–Darling da infinito: para algún dato la familia da probabilidad acumulada 0 o 1, como pasa con los ceros.";

    public static FitReport Fit(FitData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.AllEqual) return new FitReport(data, data.Minimum, [], []);
        var continuous = Rank(FitFamilies.All.Where(family => !FitFamilies.IsDiscrete(family)), data);
        var discrete = data.AllIntegers && data.Maximum <= LargestDiscreteValue
            ? Rank(FitFamilies.All.Where(FitFamilies.IsDiscrete), data)
            : [];
        return new FitReport(data, null, continuous, discrete);
    }

    /// <summary>
    /// √n·D, with D the largest gap between the step of the data and the family's distribution function.
    /// For a discrete family both are steps that only change at whole numbers, so it compares them at each
    /// whole number from 0 to the largest value.
    /// </summary>
    public static double KolmogorovSmirnov(FitFamily family, ReadOnlySpan<double> p, IReadOnlyList<double> sorted)
    {
        ArgumentNullException.ThrowIfNull(sorted);
        var n = sorted.Count;
        if (n == 0) throw new ArgumentException("No values to compare.", nameof(sorted));
        var largest = 0d;
        if (!FitFamilies.IsDiscrete(family))
        {
            for (var i = 0; i < n; i++)
            {
                var f = FitFamilies.Cdf(family, p, sorted[i]);
                largest = Math.Max(largest, Math.Max((i + 1d) / n - f, f - (double)i / n));
            }
            return Math.Sqrt(n) * largest;
        }
        var cumulative = 0d;
        var below = 0;
        for (var k = 0d; k <= sorted[n - 1]; k++)
        {
            cumulative += FitFamilies.Density(family, p, k);
            while (below < n && sorted[below] <= k) below++;
            largest = Math.Max(largest, Math.Abs((double)below / n - cumulative));
        }
        return Math.Sqrt(n) * largest;
    }

    /// <summary>
    /// A² = −n − (1/n)·Σ (2i − 1)·[ln F(x₍ᵢ₎) + ln(1 − F(x₍ₙ₊₁₋ᵢ₎))], with the upper tail from
    /// <see cref="FitFamilies.Survival"/> so that it keeps its digits. Infinite when a value sits where the
    /// distribution function is exactly 0 or 1; NaN for a discrete family.
    /// </summary>
    public static double AndersonDarling(FitFamily family, ReadOnlySpan<double> p, IReadOnlyList<double> sorted)
    {
        ArgumentNullException.ThrowIfNull(sorted);
        if (FitFamilies.IsDiscrete(family)) return double.NaN;
        var n = sorted.Count;
        var sum = 0d;
        for (var i = 0; i < n; i++)
            sum += (2 * i + 1) * (Math.Log(FitFamilies.Cdf(family, p, sorted[i])) + Math.Log(FitFamilies.Survival(family, p, sorted[n - 1 - i])));
        return -n - sum / n;
    }

    private static IReadOnlyList<FitCandidate> Rank(IEnumerable<FitFamily> families, FitData data) =>
        Array.AsReadOnly(families.Select(family => Candidate(family, data))
            .OrderBy(candidate => candidate.Parameters.Count == 0)
            .ThenBy(candidate => candidate.Parameters.Count == 0 || double.IsNaN(candidate.Aic) ? double.PositiveInfinity : candidate.Aic)
            .ToArray());

    private static FitCandidate Candidate(FitFamily family, FitData data)
    {
        var label = FitFamilies.Label(family);
        if (FitFamilies.NeedsPositive(family) && data.HasZeros) return Missing(family, label, FitVerdict.Excluded, ZerosNote);
        // Without more variance than mean is the only way the negative binomial has no estimate.
        if (FitFamilies.Estimate(family, data) is not { } p)
            return Missing(family, label, FitVerdict.NotEstimated, family == FitFamily.NegativeBinomial ? PoissonNote : NoRootNote);
        var values = data.Values;
        var logLikelihood = FitFamilies.LogLikelihood(family, p, values);
        var kolmogorovSmirnov = KolmogorovSmirnov(family, p, values);
        var andersonDarling = AndersonDarling(family, p, values);
        var rejection = Rejection(kolmogorovSmirnov, andersonDarling);
        var forUse = ForUse(family, p, out var problem);
        return new FitCandidate(family, label, Array.AsReadOnly(p), FitFamilies.Create(family, p), forUse, logLikelihood,
            2 * p.Length - 2 * logLikelihood, kolmogorovSmirnov, andersonDarling,
            rejection is null ? FitVerdict.NoEvidenceAgainst : FitVerdict.Rejected,
            string.Join(" ", new[] { rejection, problem }.Where(note => note is not null)));
    }

    private static FitCandidate Missing(FitFamily family, string label, FitVerdict verdict, string note) =>
        new(family, label, [], null, null, double.NaN, double.NaN, double.NaN, double.NaN, verdict, note);

    private static string? Rejection(double kolmogorovSmirnov, double andersonDarling)
    {
        var tests = new List<string>(2);
        if (kolmogorovSmirnov > KolmogorovSmirnovLimit) tests.Add("Kolmogórov–Smirnov");
        if (andersonDarling > AndersonDarlingLimit) tests.Add("Anderson–Darling");
        if (tests.Count == 0) return null;
        var text = tests.Count == 1 ? $"{tests[0]} la rechaza al 5 %." : $"{tests[0]} y {tests[1]} la rechazan al 5 %.";
        return double.IsPositiveInfinity(andersonDarling) ? $"{text} {EdgeNote}" : text;
    }

    // Six significant digits keep the editor readable; if rounding makes it invalid as a time, the exact one.
    private static Distribution? ForUse(FitFamily family, double[] exact, out string? problem)
    {
        var rounded = Array.ConvertAll(exact, value => double.Parse(value.ToString("G6", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture));
        foreach (var parameters in new[] { rounded, exact })
        {
            var distribution = FitFamilies.Create(family, parameters);
            if (TimeProblem(distribution) is null)
            {
                problem = null;
                return distribution;
            }
        }
        problem = TimeProblem(FitFamilies.Create(family, exact));
        return null;
    }

    private static string? TimeProblem(Distribution distribution) => distribution switch
    {
        ExponentialDistribution exponential => exponential.Mean > 0 ? null : "En un tiempo, la media de la exponencial debe ser mayor que cero.",
        NormalDistribution normal => normal.Mean > 0 ? null : "En un tiempo, la media de la normal debe ser mayor que cero.",
        UniformDistribution uniform => uniform.Minimum >= 0 ? null : "En un tiempo, el mínimo no puede ser menor que cero.",
        ParametricDistribution parametric => DistributionFamilies.Problem(parametric.Family, parametric.AsSpan(), forTimes: true) is { } text
            ? char.ToUpperInvariant(text[0]) + text[1..]
            : null,
        _ => null
    };
}
