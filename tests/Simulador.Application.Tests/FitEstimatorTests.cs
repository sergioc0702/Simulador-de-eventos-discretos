using Simulador.Application.Analysis;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

/// <summary>
/// Maximum-likelihood estimates of the continuous families: samples of known parameters are recovered
/// within four standard errors (from the observed information), and the likelihood is flat at the estimate.
/// </summary>
public sealed class FitEstimatorTests
{
    private const int Count = 5000;

    public static TheoryData<FitFamily, double[], int> Regular() => new()
    {
        { FitFamily.Exponential, [4], 1 },
        { FitFamily.Gamma, [2, 3], 2 },
        { FitFamily.Gamma, [5, 0.6], 3 },
        { FitFamily.Weibull, [3, 1.5], 4 },
        { FitFamily.Lognormal, [3, 0.5], 5 },
        { FitFamily.LogLogistic, [5, 4], 6 },
        { FitFamily.InverseGaussian, [5, 20], 7 },
        { FitFamily.PearsonV, [8, 5], 8 },
        { FitFamily.InvertedWeibull, [4, 4], 9 },
        { FitFamily.Normal, [20, 3], 10 },
        { FitFamily.Logistic, [30, 2], 11 },
        { FitFamily.ExtremeValueMax, [10, 2], 12 },
        { FitFamily.ExtremeValueMin, [30, 2], 13 }
    };

    [Theory]
    [MemberData(nameof(Regular))]
    public void Recovers_the_parameters_within_four_standard_errors(FitFamily family, double[] truth, int seed)
    {
        var values = FitSamples.Draw(family, truth, Count, seed);
        var estimate = FitFamilies.Estimate(family, FitData.From(values));
        Assert.NotNull(estimate);
        var errors = StandardErrors(family, estimate, values);
        for (var j = 0; j < truth.Length; j++)
            Assert.True(Math.Abs(estimate[j] - truth[j]) <= 4 * errors[j],
                $"{family}, parameter {j}: {estimate[j]:R} against {truth[j]} ± {errors[j]:R}");
    }

    [Theory]
    [MemberData(nameof(Regular))]
    public void The_likelihood_is_flat_at_the_estimate(FitFamily family, double[] truth, int seed)
    {
        var values = FitSamples.Draw(family, truth, Count, seed);
        var estimate = FitFamilies.Estimate(family, FitData.From(values))!;
        for (var j = 0; j < estimate.Length; j++) AssertFlat(family, estimate, values, j);
    }

    [Theory]
    [InlineData(FitFamily.Laplace, 30, 2, 14)]
    [InlineData(FitFamily.LogLaplace, 5, 4, 15)]
    public void Laplace_families_recover_the_median_and_the_spread(FitFamily family, double center, double spread, int seed)
    {
        var values = FitSamples.Draw(family, [center, spread], Count, seed);
        var estimate = FitFamilies.Estimate(family, FitData.From(values))!;
        // The median of a Laplace sample has standard error b/√n, and so has the mean absolute deviation.
        if (family == FitFamily.Laplace)
        {
            Assert.InRange(estimate[0], center - 4 * spread / Math.Sqrt(Count), center + 4 * spread / Math.Sqrt(Count));
            Assert.InRange(estimate[1], spread - 4 * spread / Math.Sqrt(Count), spread + 4 * spread / Math.Sqrt(Count));
        }
        else
        {
            var b = 1 / spread;
            Assert.InRange(Math.Log(estimate[0]), Math.Log(center) - 4 * b / Math.Sqrt(Count), Math.Log(center) + 4 * b / Math.Sqrt(Count));
            Assert.InRange(1 / estimate[1], b - 4 * b / Math.Sqrt(Count), b + 4 * b / Math.Sqrt(Count));
        }
        AssertFlat(family, estimate, values, 1);
    }

    [Fact]
    public void Erlang_takes_the_better_whole_neighbour_of_the_gamma_shape()
    {
        var values = FitSamples.Draw(FitFamily.Erlang, [2, 3], Count, 16);
        var data = FitData.From(values);
        var erlang = FitFamilies.Estimate(FitFamily.Erlang, data)!;
        var gammaShape = FitFamilies.Estimate(FitFamily.Gamma, data)![1];
        Assert.Equal(3, erlang[1]);
        Assert.Contains(erlang[1], new[] { Math.Floor(gammaShape), Math.Ceiling(gammaShape) });
        var other = erlang[1] == Math.Floor(gammaShape) ? Math.Ceiling(gammaShape) : Math.Floor(gammaShape);
        Assert.True(FitFamilies.LogLikelihood(FitFamily.Erlang, erlang, values) >=
            FitFamilies.LogLikelihood(FitFamily.Erlang, [data.Mean / other, other], values));
        // With the shape fixed, the scale is the mean over the shape: standard error β/√(nk).
        Assert.InRange(erlang[0], 2 - 4 * 2 / Math.Sqrt(3.0 * Count), 2 + 4 * 2 / Math.Sqrt(3.0 * Count));
        AssertFlat(FitFamily.Erlang, erlang, values, 0);
    }

    [Fact]
    public void The_uniform_reaches_half_a_gap_past_the_data_but_not_below_zero()
    {
        var values = FitSamples.Draw(FitFamily.Uniform, [2, 10], Count, 17);
        var data = FitData.From(values);
        var uniform = FitFamilies.Estimate(FitFamily.Uniform, data)!;
        var gap = (data.Maximum - data.Minimum) / (Count - 1);
        Assert.Equal(data.Minimum - gap, uniform[0], 12);
        Assert.Equal(data.Maximum + gap, uniform[1], 12);
        Assert.InRange(uniform[0], 1.98, 2.02);
        Assert.InRange(uniform[1], 9.98, 10.02);

        var fromZero = FitFamilies.Estimate(FitFamily.Uniform, FitData.From([0.001, 4, 5, 6, 10]))!;
        Assert.Equal(0, fromZero[0]);
        Assert.Equal(10 + 9.999 / 4, fromZero[1], 12);
    }

    public static TheoryData<FitFamily, double[], double, double> ClosedForms() => new()
    {
        { FitFamily.Exponential, [2], 1, 1 - Math.Exp(-0.5) },
        { FitFamily.Gamma, [2, 3], 4, 0.32332358381693654 },
        { FitFamily.Erlang, [2, 3], 4, 0.32332358381693654 },
        { FitFamily.Weibull, [3, 1.5], 3, 1 - Math.Exp(-1) },
        { FitFamily.Lognormal, [3, 0.5], 3, 0.5 },
        { FitFamily.Lognormal, [3, 0.5], 3 * Math.Exp(0.5), 0.84134474606854293 },
        { FitFamily.LogLogistic, [5, 4], 5, 0.5 },
        { FitFamily.LogLaplace, [5, 4], 5, 0.5 },
        { FitFamily.LogLaplace, [5, 4], 5 * Math.Exp(-0.25), 0.5 * Math.Exp(-1) },
        { FitFamily.InverseGaussian, [1, 1], 1, 0.6681020012231706 },
        { FitFamily.InverseGaussian, [5, 20], 4, 0.41230895600933615 },
        { FitFamily.InverseGaussian, [5, 20], 8, 0.8873363757893279 },
        { FitFamily.PearsonV, [8, 5], 4, 0.9473469826562889 },
        { FitFamily.InvertedWeibull, [4, 4], 4, Math.Exp(-1) },
        { FitFamily.Normal, [20, 3], 23, 0.84134474606854293 },
        { FitFamily.Uniform, [2, 10], 4, 0.25 },
        { FitFamily.Logistic, [30, 2], 32, 0.7310585786300049 },
        { FitFamily.Laplace, [30, 2], 28, 0.18393972058572117 },
        { FitFamily.ExtremeValueMax, [10, 2], 10, Math.Exp(-1) },
        { FitFamily.ExtremeValueMin, [30, 2], 30, 1 - Math.Exp(-1) }
    };

    [Theory]
    [MemberData(nameof(ClosedForms))]
    public void The_distribution_function_matches_its_closed_form(FitFamily family, double[] parameters, double x, double expected) =>
        Assert.Equal(expected, FitFamilies.Cdf(family, parameters, x), 13);

    // Far in the right tail, where 1 − F would lose every digit. References computed apart with 60 digits.
    public static TheoryData<FitFamily, double[], double, double> RightTails() => new()
    {
        { FitFamily.Exponential, [2], 100, 1.9287498479639178e-22 },
        { FitFamily.Gamma, [2, 3], 100, 2.5093035522010570e-19 },
        { FitFamily.Erlang, [2, 3], 100, 2.5093035522010570e-19 },
        { FitFamily.Weibull, [3, 1.5], 35.088212858554393, 4.2483542552915890e-18 },
        { FitFamily.Lognormal, [3, 0.5], 445.23947730772981, 7.6198530241605261e-24 },
        { FitFamily.LogLogistic, [5, 4], 50, 1 / 10001.0 },
        { FitFamily.LogLaplace, [5, 4], 110132.32897403358, 2.1241771276457945e-18 },
        { FitFamily.InverseGaussian, [1, 1], 30, 3.6313658725812105e-9 },
        { FitFamily.InverseGaussian, [5, 20], 30, 5.9731048047491030e-6 },
        { FitFamily.PearsonV, [8, 5], 800, 8.2641856418064978e-13 },
        { FitFamily.InvertedWeibull, [4, 4], 400, 9.9999999500000002e-9 },
        { FitFamily.Normal, [20, 3], 50, 7.6198530241605261e-24 },
        { FitFamily.Uniform, [2, 10], 9, 0.125 },
        { FitFamily.Logistic, [30, 2], 110, 4.2483542552915890e-18 },
        { FitFamily.Laplace, [30, 2], 110, 2.1241771276457945e-18 },
        { FitFamily.ExtremeValueMax, [10, 2], 90, 4.2483542552915890e-18 },
        { FitFamily.ExtremeValueMin, [30, 2], 36, 1.8921786948382926e-9 }
    };

    [Theory]
    [MemberData(nameof(RightTails))]
    public void The_survival_function_keeps_its_digits_in_the_right_tail(FitFamily family, double[] parameters, double x, double expected)
    {
        var survival = FitFamilies.Survival(family, parameters, x);
        Assert.True(Math.Abs(survival / expected - 1) < 1e-12, $"{family}: {survival:R} against {expected:R}");
    }

    [Theory]
    [MemberData(nameof(Continuous))]
    public void The_survival_function_complements_the_distribution_function(FitFamily family, double[] parameters)
    {
        var mean = MeanOf(FitFamilies.Create(family, parameters));
        foreach (var x in new[] { 0, 0.37 * mean, mean, 1.9 * mean })
            Assert.Equal(1, FitFamilies.Cdf(family, parameters, x) + FitFamilies.Survival(family, parameters, x), 14);
    }

    public static TheoryData<FitFamily, double[]> Continuous() => new()
    {
        { FitFamily.Exponential, [4] }, { FitFamily.Gamma, [2, 0.6] }, { FitFamily.Gamma, [2, 3] }, { FitFamily.Erlang, [2, 3] },
        { FitFamily.Weibull, [3, 1.5] }, { FitFamily.Lognormal, [3, 0.5] }, { FitFamily.LogLogistic, [5, 4] },
        { FitFamily.LogLaplace, [5, 4] }, { FitFamily.InverseGaussian, [5, 20] }, { FitFamily.PearsonV, [8, 5] },
        { FitFamily.InvertedWeibull, [4, 4] }, { FitFamily.Normal, [20, 3] }, { FitFamily.Uniform, [2, 10] },
        { FitFamily.Logistic, [30, 2] }, { FitFamily.Laplace, [30, 2] }, { FitFamily.ExtremeValueMax, [10, 2] },
        { FitFamily.ExtremeValueMin, [30, 2] }
    };

    [Theory]
    [MemberData(nameof(Continuous))]
    public void The_density_is_the_slope_of_the_distribution_function(FitFamily family, double[] parameters)
    {
        var mean = MeanOf(FitFamilies.Create(family, parameters));
        foreach (var x in new[] { 0.37 * mean, 0.83 * mean, 1.21 * mean, 1.9 * mean })
        {
            if (family == FitFamily.Uniform && x is <= 2 or >= 10) continue;
            const double h = 1e-5;
            var slope = (FitFamilies.Cdf(family, parameters, x + h) - FitFamilies.Cdf(family, parameters, x - h)) / (2 * h);
            Assert.Equal(slope, FitFamilies.Density(family, parameters, x), 7);
        }
    }

    [Theory]
    [MemberData(nameof(Regular))]
    public void The_created_distribution_has_the_mean_of_the_samples(FitFamily family, double[] truth, int seed)
    {
        const int Large = 40_000;
        var values = FitSamples.Draw(family, truth, Large, seed + 100);
        var data = FitData.From(values);
        Assert.InRange(MeanOf(FitFamilies.Create(family, truth)),
            data.Mean - 5 * data.StandardDeviation / Math.Sqrt(Large), data.Mean + 5 * data.StandardDeviation / Math.Sqrt(Large));
    }

    [Fact]
    public void Creates_the_editor_distributions_with_location_zero()
    {
        Assert.Equal(new ExponentialDistribution(4), FitFamilies.Create(FitFamily.Exponential, [4]));
        Assert.Equal(new NormalDistribution(20, 3), FitFamilies.Create(FitFamily.Normal, [20, 3]));
        Assert.Equal(new UniformDistribution(2, 10), FitFamilies.Create(FitFamily.Uniform, [2, 10]));
        Assert.Equal(new ParametricDistribution(DistributionFamily.Gamma, 0, 2, 3), FitFamilies.Create(FitFamily.Gamma, [2, 3]));
        Assert.Equal(new ParametricDistribution(DistributionFamily.Lognormal2, 0, 3, 0.5), FitFamilies.Create(FitFamily.Lognormal, [3, 0.5]));
        Assert.Equal(new ParametricDistribution(DistributionFamily.PearsonT5, 0, 8, 5), FitFamilies.Create(FitFamily.PearsonV, [8, 5]));
        Assert.Equal(new ParametricDistribution(DistributionFamily.Logistic, 30, 2), FitFamilies.Create(FitFamily.Logistic, [30, 2]));
        Assert.Equal(new ParametricDistribution(DistributionFamily.ExtremeValueMin, 30, 2), FitFamilies.Create(FitFamily.ExtremeValueMin, [30, 2]));
    }

    [Fact]
    public void Families_with_logarithms_or_inverses_are_not_estimated_with_zeros()
    {
        var data = FitData.From([0, 1, 2, 3, 4, 5]);
        foreach (var family in new[] { FitFamily.Gamma, FitFamily.Erlang, FitFamily.Weibull, FitFamily.Lognormal, FitFamily.LogLogistic,
                     FitFamily.LogLaplace, FitFamily.InverseGaussian, FitFamily.PearsonV, FitFamily.InvertedWeibull })
            Assert.Null(FitFamilies.Estimate(family, data));
        Assert.NotNull(FitFamilies.Estimate(FitFamily.Exponential, data));
        Assert.NotNull(FitFamilies.Estimate(FitFamily.ExtremeValueMax, data));
    }

    private static double MeanOf(Distribution distribution) => distribution switch
    {
        ExponentialDistribution exponential => exponential.Location + exponential.Mean,
        NormalDistribution normal => normal.Mean,
        UniformDistribution uniform => (uniform.Minimum + uniform.Maximum) / 2,
        ParametricDistribution parametric => DistributionFamilies.Moments(parametric.Family, parametric.AsSpan()).Mean,
        _ => throw new ArgumentException("Unexpected distribution.")
    };

    private static void AssertFlat(FitFamily family, double[] estimate, double[] values, int index)
    {
        var step = 1e-6 * Math.Abs(estimate[index]);
        var up = (double[])estimate.Clone();
        var down = (double[])estimate.Clone();
        up[index] += step;
        down[index] -= step;
        var slope = (FitFamilies.LogLikelihood(family, up, values) - FitFamilies.LogLikelihood(family, down, values)) / (2 * step);
        Assert.True(Math.Abs(slope * estimate[index]) / values.Length < 1e-6, $"{family}, parameter {index}: slope {slope:R}");
    }

    // Square roots of the diagonal of the inverse observed information (a numerical Hessian of ln L).
    private static double[] StandardErrors(FitFamily family, double[] estimate, double[] values)
    {
        double L(double[] parameters) => FitFamilies.LogLikelihood(family, parameters, values);
        double Shifted(int i, double di, int j, double dj)
        {
            var moved = (double[])estimate.Clone();
            moved[i] += di;
            moved[j] += dj;
            return L(moved);
        }

        var k = estimate.Length;
        var h = estimate.Select(value => 1e-4 * Math.Abs(value)).ToArray();
        var hessian = new double[k, k];
        for (var i = 0; i < k; i++)
            for (var j = 0; j < k; j++)
                hessian[i, j] = (Shifted(i, h[i], j, h[j]) - Shifted(i, h[i], j, -h[j]) - Shifted(i, -h[i], j, h[j]) + Shifted(i, -h[i], j, -h[j]))
                    / (4 * h[i] * h[j]);
        if (k == 1) return [Math.Sqrt(-1 / hessian[0, 0])];
        double a = -hessian[0, 0], b = -hessian[0, 1], c = -hessian[1, 1];
        var determinant = a * c - b * b;
        return [Math.Sqrt(c / determinant), Math.Sqrt(a / determinant)];
    }
}
