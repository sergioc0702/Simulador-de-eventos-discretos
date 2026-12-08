using Simulador.Application.Analysis;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

/// <summary>Estimates, probabilities and distribution functions of the discrete fitting families.</summary>
public sealed class FitDiscreteTests
{
    [Fact]
    public void Poisson_geometric_and_discrete_uniform_have_closed_estimates()
    {
        var poisson = FitData.From(FitSamples.Draw(FitFamily.Poisson, [4], 2000, 41));
        Assert.Equal([poisson.Mean], FitFamilies.Estimate(FitFamily.Poisson, poisson)!);
        Assert.Equal([poisson.Minimum, poisson.Maximum], FitFamilies.Estimate(FitFamily.DiscreteUniform, poisson)!);

        var geometric = FitData.From(FitSamples.Draw(FitFamily.Geometric, [25], 5000, 42));
        var estimate = FitFamilies.Estimate(FitFamily.Geometric, geometric)!;
        Assert.Equal(100 / (1 + geometric.Mean), estimate[0], 12);
        // p̂ = 1/(1 + x̄) has standard error p·√((1 − p)/n).
        var error = 25 * Math.Sqrt(0.75 / 5000);
        Assert.InRange(estimate[0], 25 - 4 * error, 25 + 4 * error);
    }

    [Fact]
    public void The_negative_binomial_takes_the_most_likely_whole_number_of_successes()
    {
        var values = FitSamples.Draw(FitFamily.NegativeBinomial, [3, 40], 5000, 43);
        var data = FitData.From(values);
        var estimate = FitFamilies.Estimate(FitFamily.NegativeBinomial, data)!;
        Assert.Equal(3, estimate[0]);
        Assert.Equal(100 * 3 / (3 + data.Mean), estimate[1], 12);
        var best = FitFamilies.LogLikelihood(FitFamily.NegativeBinomial, estimate, values);
        foreach (var successes in new[] { 1.0, 2, 4, 5, 8, 100 })
            Assert.True(FitFamilies.LogLikelihood(FitFamily.NegativeBinomial, [successes, 100 * successes / (successes + data.Mean)], values) < best);
        // With the successes fixed, the probability is the maximum of the likelihood. The step is wide enough
        // that the rounding of a sum of 5000 terms (about 1e-10) does not drown the slope.
        var step = 1e-4 * estimate[1];
        var slope = (FitFamilies.LogLikelihood(FitFamily.NegativeBinomial, [estimate[0], estimate[1] + step], values)
            - FitFamilies.LogLikelihood(FitFamily.NegativeBinomial, [estimate[0], estimate[1] - step], values)) / (2 * step);
        Assert.True(Math.Abs(slope * estimate[1]) / values.Length < 1e-6, $"slope {slope:R}");
    }

    [Fact]
    public void Without_more_variance_than_mean_the_negative_binomial_is_not_estimated() =>
        Assert.Null(FitFamilies.Estimate(FitFamily.NegativeBinomial, FitData.Parse("3 4 5 4 3 4 5 4 4 4")));

    public static TheoryData<FitFamily, double[], double, double> DistributionFunctions() => new()
    {
        { FitFamily.Poisson, [4], 3, 0.43347012036670893 },
        { FitFamily.Poisson, [4], 3.7, 0.43347012036670893 },
        { FitFamily.Poisson, [4], -0.5, 0 },
        { FitFamily.Geometric, [25], 2, 0.578125 },
        { FitFamily.Geometric, [100], 0, 1 },
        { FitFamily.NegativeBinomial, [3, 40], 2, 0.31744 },
        { FitFamily.DiscreteUniform, [1, 6], 2.5, 1.0 / 3 },
        { FitFamily.DiscreteUniform, [1, 6], 0, 0 },
        { FitFamily.DiscreteUniform, [1, 6], 6, 1 }
    };

    [Theory]
    [MemberData(nameof(DistributionFunctions))]
    public void The_distribution_function_counts_whole_values(FitFamily family, double[] parameters, double x, double expected) =>
        Assert.Equal(expected, FitFamilies.Cdf(family, parameters, x), 14);

    public static TheoryData<FitFamily, double[]> Families() => new()
    {
        { FitFamily.Poisson, [4] }, { FitFamily.Geometric, [25] }, { FitFamily.Geometric, [100] },
        { FitFamily.NegativeBinomial, [3, 40] }, { FitFamily.DiscreteUniform, [1, 6] }
    };

    [Theory]
    [MemberData(nameof(Families))]
    public void Probabilities_add_up_to_the_distribution_function(FitFamily family, double[] parameters)
    {
        var sum = 0d;
        for (var k = 0; k <= 20; k++) sum += FitFamilies.Density(family, parameters, k);
        Assert.Equal(FitFamilies.Cdf(family, parameters, 20), sum, 13);
        Assert.Equal(0, FitFamilies.Density(family, parameters, 2.5));
        Assert.Equal(0, FitFamilies.Density(family, parameters, -1));
        Assert.Equal(1 - FitFamilies.Cdf(family, parameters, 3), FitFamilies.Survival(family, parameters, 3), 14);
    }

    [Fact]
    public void The_discrete_Kolmogorov_Smirnov_compares_the_steps_at_every_whole_number() =>
        // Poisson(1) against 0, 1, 1, 3: the widest gap is at 2, F(2) = 2,5/e against 3/4.
        Assert.Equal(2 * (2.5 / Math.E - 0.75), DistributionFit.KolmogorovSmirnov(FitFamily.Poisson, [1], [0, 1, 1, 3]), 14);

    [Fact]
    public void Creates_the_editor_distributions()
    {
        Assert.Equal(new ParametricDistribution(DistributionFamily.Poisson, 4), FitFamilies.Create(FitFamily.Poisson, [4]));
        Assert.Equal(new ParametricDistribution(DistributionFamily.Geometric, 25), FitFamilies.Create(FitFamily.Geometric, [25]));
        Assert.Equal(new ParametricDistribution(DistributionFamily.NegativeBinomial, 3, 40),
            FitFamilies.Create(FitFamily.NegativeBinomial, [3, 40]));
        Assert.Equal(new ParametricDistribution(DistributionFamily.DiscreteUniform, 1, 6),
            FitFamilies.Create(FitFamily.DiscreteUniform, [1, 6]));
    }
}
