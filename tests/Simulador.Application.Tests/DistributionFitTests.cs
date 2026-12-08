using System.Globalization;
using Simulador.Application.Analysis;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

/// <summary>Goodness of fit, the order by AIC, the verdicts and what each family offers to use.</summary>
public sealed class DistributionFitTests
{
    [Fact]
    public void Kolmogorov_Smirnov_and_Anderson_Darling_match_the_hand_computation()
    {
        // Exponential of mean 1 against 0,5, 1 and 2: D = F(0,5) = 1 − e^(−1/2); A² by its sum, with 50 digits.
        double[] sorted = [0.5, 1, 2];
        Assert.Equal(0.68150888859832666, DistributionFit.KolmogorovSmirnov(FitFamily.Exponential, [1], sorted), 14);
        Assert.Equal(0.51194828502424318, DistributionFit.AndersonDarling(FitFamily.Exponential, [1], sorted), 14);
    }

    // The last value is the family that comes first in that fixed sample. With σ = 0,5 the lognormal and the
    // inverse Gaussian have almost the same skewness, and in this sample the inverse Gaussian wins by less
    // than 2 points: a tie, as the design allows.
    public static TheoryData<FitFamily, double[], int, FitFamily> Generators() => new()
    {
        { FitFamily.Exponential, [4], 21, FitFamily.Exponential },
        { FitFamily.Gamma, [2, 3], 22, FitFamily.Gamma },
        { FitFamily.Weibull, [3, 2], 23, FitFamily.Weibull },
        { FitFamily.Lognormal, [3, 0.5], 24, FitFamily.InverseGaussian },
        { FitFamily.Normal, [20, 3], 25, FitFamily.Normal },
        { FitFamily.Uniform, [2, 10], 26, FitFamily.Uniform }
    };

    [Theory]
    [MemberData(nameof(Generators))]
    public void The_generating_family_is_first_or_within_two_points_of_AIC(FitFamily family, double[] truth, int seed, FitFamily first)
    {
        var report = DistributionFit.Fit(FitData.From(FitSamples.Draw(family, truth, 2000, seed)));
        AssertRanked(report.Continuous, discrete: false);
        var generating = Find(report.Continuous, family);
        Assert.True(generating.Aic - report.Continuous[0].Aic < 2,
            $"{family}: {generating.Aic:R} against {report.Continuous[0].Family} {report.Continuous[0].Aic:R}");
        Assert.Equal(FitVerdict.NoEvidenceAgainst, generating.Verdict);
        Assert.Equal("", generating.Note);
        Assert.Equal(first, report.Continuous[0].Family);
    }

    [Fact]
    public void Exponential_data_reject_the_normal_but_not_the_exponential()
    {
        var report = DistributionFit.Fit(FitData.From(FitSamples.Draw(FitFamily.Exponential, [4], 2000, 27)));
        var normal = Find(report.Continuous, FitFamily.Normal);
        Assert.Equal(FitVerdict.Rejected, normal.Verdict);
        Assert.True(normal.KolmogorovSmirnov > DistributionFit.KolmogorovSmirnovLimit);
        Assert.True(normal.AndersonDarling > DistributionFit.AndersonDarlingLimit);
        Assert.Equal("Kolmogórov–Smirnov y Anderson–Darling superan sus umbrales de referencia.", normal.Note);
        Assert.NotNull(normal.ForUse);

        var exponential = Find(report.Continuous, FitFamily.Exponential);
        Assert.Equal(FitVerdict.NoEvidenceAgainst, exponential.Verdict);
        Assert.Equal(2 - 2 * exponential.LogLikelihood, exponential.Aic, 9);
        Assert.Equal(FitFamilies.Label(FitFamily.Exponential), exponential.Label);
        Assert.Empty(report.Discrete);
        Assert.Null(report.Constant);
    }

    [Fact]
    public void Poisson_counts_put_the_Poisson_first_among_the_discrete_families()
    {
        var data = FitData.From(FitSamples.Draw(FitFamily.Poisson, [4], 2000, 28));
        var report = DistributionFit.Fit(data);
        AssertRanked(report.Discrete, discrete: true);
        var poisson = report.Discrete[0];
        Assert.Equal(FitFamily.Poisson, poisson.Family);
        Assert.Equal(FitVerdict.NoEvidenceAgainst, poisson.Verdict);
        Assert.True(double.IsNaN(poisson.AndersonDarling));
        Assert.Equal(new ParametricDistribution(DistributionFamily.Poisson, data.Mean), poisson.Exact);
        Assert.Equal(16, report.Continuous.Count);
    }

    [Fact]
    public void Without_more_variance_than_mean_the_negative_binomial_says_to_use_the_Poisson()
    {
        var report = DistributionFit.Fit(FitData.Parse("3 4 5 4 3 4 5 4 4 4"));
        var negative = Find(report.Discrete, FitFamily.NegativeBinomial);
        Assert.Equal(FitVerdict.NotEstimated, negative.Verdict);
        Assert.Equal("La varianza no supera la media: usa Poisson.", negative.Note);
        Assert.Null(negative.Exact);
        Assert.Same(negative, report.Discrete[^1]);
    }

    [Theory]
    [InlineData("1 2 3 4 5,5")]
    [InlineData("1000001 1000002 1000003 1000004 1000005")]
    public void Discrete_families_need_whole_values_up_to_a_million(string text) =>
        Assert.Empty(DistributionFit.Fit(FitData.Parse(text)).Discrete);

    [Fact]
    public void A_million_is_still_a_count() =>
        Assert.Equal(4, DistributionFit.Fit(FitData.Parse("999996 999997 999998 999999 1000000")).Discrete.Count);

    [Fact]
    public void Zeros_leave_out_the_families_with_logarithms_and_say_why()
    {
        var values = FitSamples.Draw(FitFamily.Exponential, [4], 500, 31).Select(Math.Floor).ToArray();
        var report = DistributionFit.Fit(FitData.From(values));
        AssertRanked(report.Continuous, discrete: false);
        foreach (var candidate in report.Continuous)
        {
            if (FitFamilies.NeedsPositive(candidate.Family))
            {
                Assert.Equal(FitVerdict.Excluded, candidate.Verdict);
                Assert.Null(candidate.Exact);
                Assert.Null(candidate.ForUse);
                Assert.Empty(candidate.Parameters);
                Assert.Equal("Hay ceros en los datos y esta familia toma el logaritmo o el inverso de cada valor.", candidate.Note);
            }
            else Assert.True(double.IsFinite(candidate.Aic) && double.IsFinite(candidate.KolmogorovSmirnov), $"{candidate.Family}");
        }
        // A share of the data sits where the exponential starts, so Anderson–Darling is infinite there.
        var exponential = Find(report.Continuous, FitFamily.Exponential);
        Assert.True(double.IsPositiveInfinity(exponential.AndersonDarling));
        Assert.Equal(FitVerdict.Rejected, exponential.Verdict);
        Assert.EndsWith("Anderson–Darling da infinito: para algún dato la familia da probabilidad acumulada 0 o 1, como pasa con los ceros.",
            exponential.Note);
        Assert.Equal(FitFamily.Geometric, report.Discrete[0].Family);
    }

    [Fact]
    public void Nearly_constant_data_rank_what_can_be_estimated()
    {
        var report = DistributionFit.Fit(FitData.From(Enumerable.Repeat(10.0, 99).Append(10.000001)));
        Assert.Null(report.Constant);
        AssertRanked(report.Continuous, discrete: false);
        var missing = report.Continuous.Where(candidate => candidate.Verdict == FitVerdict.NotEstimated).ToArray();
        Assert.Contains(missing, candidate => candidate.Family == FitFamily.Gamma);
        Assert.All(missing, candidate =>
        {
            Assert.Equal("No se pudo estimar: la ecuación de máxima verosimilitud no tiene solución con estos datos.", candidate.Note);
            Assert.Null(candidate.Exact);
            Assert.True(double.IsNaN(candidate.Aic));
        });
        Assert.Contains(report.Continuous, candidate => candidate.Family == FitFamily.Normal && candidate.Verdict != FitVerdict.NotEstimated);
    }

    [Fact]
    public void Every_value_the_same_suggests_a_constant()
    {
        var report = DistributionFit.Fit(FitData.Parse("4,5 4,5 4,5 4,5 4,5"));
        Assert.Equal(4.5, report.Constant);
        Assert.Empty(report.Continuous);
        Assert.Empty(report.Discrete);
    }

    [Fact]
    public void Milliseconds_give_the_same_order_and_scales_a_thousand_times_larger()
    {
        var seconds = FitSamples.Draw(FitFamily.Gamma, [2, 3], 1000, 32);
        var a = DistributionFit.Fit(FitData.From(seconds));
        var b = DistributionFit.Fit(FitData.From(seconds.Select(value => value * 1000)));
        Assert.Equal(a.Continuous.Select(candidate => candidate.Family), b.Continuous.Select(candidate => candidate.Family));
        foreach (var (first, second) in a.Continuous.Zip(b.Continuous))
        {
            Assert.Equal(first.Verdict, second.Verdict);
            if (first.Parameters.Count == 0) continue;
            Assert.True(Math.Abs(first.Aic + 2 * 1000 * Math.Log(1000) - second.Aic) < 1e-6, $"{first.Family}: AIC {first.Aic:R} and {second.Aic:R}");
            Assert.True(Math.Abs(first.KolmogorovSmirnov - second.KolmogorovSmirnov) < 1e-9,
                $"{first.Family}: √n·D {first.KolmogorovSmirnov:R} and {second.KolmogorovSmirnov:R}");
            Assert.True(Math.Abs(first.AndersonDarling - second.AndersonDarling) < 1e-7,
                $"{first.Family}: A² {first.AndersonDarling:R} and {second.AndersonDarling:R}");
            for (var i = 0; i < first.Parameters.Count; i++)
            {
                var factor = ScalesWithData(first.Family, i) ? 1000 : 1;
                Assert.True(Math.Abs(second.Parameters[i] / (factor * first.Parameters[i]) - 1) < 1e-8,
                    $"{first.Family}, parameter {i}: {first.Parameters[i]:R} and {second.Parameters[i]:R}");
            }
        }
    }

    [Fact]
    public void A_family_that_cannot_be_a_time_stays_in_the_list_without_use()
    {
        // More than half of the values are zero, so the Laplace has its median at zero.
        var laplace = Find(DistributionFit.Fit(FitData.Parse("0 0 0 0 0 0 1 2 3 7")).Continuous, FitFamily.Laplace);
        Assert.Equal(new ParametricDistribution(DistributionFamily.Laplace, 0, 1.3), laplace.Exact);
        Assert.Null(laplace.ForUse);
        Assert.Contains("En un tiempo, la mediana (0 s) debe ser mayor que cero", laplace.Note);
    }

    [Fact]
    public void Use_takes_six_significant_digits_and_is_a_valid_time()
    {
        var report = DistributionFit.Fit(FitData.From(FitSamples.Draw(FitFamily.Gamma, [2, 3], 1000, 33)));
        var usable = report.Continuous.Where(candidate => candidate.ForUse is not null).ToArray();
        Assert.True(usable.Length >= 12);
        foreach (var candidate in usable)
        {
            var (used, exact) = (Values(candidate.ForUse!), Values(candidate.Exact!));
            for (var i = 0; i < used.Length; i++)
            {
                Assert.Equal(used[i], double.Parse(used[i].ToString("G6", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture));
                Assert.True(Math.Abs(used[i] - exact[i]) <= 5e-6 * Math.Abs(exact[i]), $"{candidate.Family}: {used[i]:R} from {exact[i]:R}");
            }
            if (candidate.ForUse is ParametricDistribution parametric)
                Assert.Null(DistributionFamilies.Problem(parametric.Family, parametric.AsSpan(), forTimes: true));
        }
    }

    private static FitCandidate Find(IReadOnlyList<FitCandidate> candidates, FitFamily family) =>
        candidates.Single(candidate => candidate.Family == family);

    // Every family once; the estimated ones by AIC (ties in catalog order), then the others in catalog order.
    private static void AssertRanked(IReadOnlyList<FitCandidate> candidates, bool discrete)
    {
        Assert.Equal(FitFamilies.All.Where(family => FitFamilies.IsDiscrete(family) == discrete).Order(),
            candidates.Select(candidate => candidate.Family).Order());
        var estimated = candidates.TakeWhile(candidate => candidate.Verdict is FitVerdict.NoEvidenceAgainst or FitVerdict.Rejected).ToArray();
        for (var i = 1; i < estimated.Length; i++)
            Assert.True(estimated[i - 1].Aic < estimated[i].Aic
                || estimated[i - 1].Aic == estimated[i].Aic && estimated[i - 1].Family < estimated[i].Family);
        var rest = candidates.Skip(estimated.Length).ToArray();
        Assert.All(rest, candidate => Assert.True(candidate.Verdict is FitVerdict.NotEstimated or FitVerdict.Excluded));
        Assert.Equal(rest.Select(candidate => candidate.Family).Order(), rest.Select(candidate => candidate.Family));
    }

    private static bool ScalesWithData(FitFamily family, int index) => index == 0 || family is FitFamily.InverseGaussian
        or FitFamily.Normal or FitFamily.Uniform or FitFamily.Logistic or FitFamily.Laplace or FitFamily.ExtremeValueMax
        or FitFamily.ExtremeValueMin;

    private static double[] Values(Distribution distribution) => distribution switch
    {
        ExponentialDistribution exponential => [exponential.Mean, exponential.Location],
        NormalDistribution normal => [normal.Mean, normal.StandardDeviation],
        UniformDistribution uniform => [uniform.Minimum, uniform.Maximum],
        ParametricDistribution parametric => [.. parametric.Parameters],
        _ => throw new ArgumentException("Unexpected distribution.")
    };
}
