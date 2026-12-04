using Simulador.Engine.Randomness;
using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class DistributionTests
{
    private const int Samples = 200_000;

    // Mean tolerance: 5 standard errors (sigma / sqrt(n)). Variance tolerance: 4 % relative, about
    // five standard errors of the variance estimator for the heaviest-tailed case (exponential).
    // Seeds are fixed, so these are reproducible checks, not flaky statistical gambles.
    [Theory]
    [MemberData(nameof(KnownMoments))]
    public void Samples_match_theoretical_mean_and_variance(Distribution distribution, double mean, double variance)
    {
        var values = Draw(distribution, 2026);
        var sampleMean = values.Average();
        var sampleVariance = values.Sum(value => (value - sampleMean) * (value - sampleMean)) / (values.Length - 1);
        Assert.InRange(sampleMean, mean - 5 * Math.Sqrt(variance / Samples), mean + 5 * Math.Sqrt(variance / Samples));
        Assert.InRange(sampleVariance, variance * 0.96, variance * 1.04);
        Assert.All(values, value => Assert.True(value >= 0 && double.IsFinite(value)));
    }

    public static TheoryData<Distribution, double, double> KnownMoments() => new()
    {
        { new UniformDistribution(2, 5), 3.5, 0.75 },
        { new ExponentialDistribution(1.25), 1.25, 1.5625 },
        { new TriangularDistribution(1, 2, 6), 3, 21d / 18 },
        { new NormalDistribution(10, 2), 10, 4 },
        { new EmpiricalDistribution(new EmpiricalPoint(2, 1), new EmpiricalPoint(5, 3)), 4.25, 1.6875 }
    };

    [Fact]
    public void Bounded_distributions_stay_inside_their_ranges()
    {
        Assert.All(Draw(new UniformDistribution(2, 5), 1), value => Assert.InRange(value, 2, 5));
        Assert.All(Draw(new TriangularDistribution(1, 2, 6), 1), value => Assert.InRange(value, 1, 6));
        Assert.All(Draw(new TriangularDistribution(0, 0, 3), 1), value => Assert.InRange(value, 0, 3));
        Assert.All(Draw(new EmpiricalDistribution(new EmpiricalPoint(2, 1), new EmpiricalPoint(5, 0), new EmpiricalPoint(7, 1)), 1),
            value => Assert.True(value is 2 or 7));
    }

    [Fact]
    public void Normal_is_truncated_at_zero_by_resampling()
    {
        // Mean 1, deviation 2: the truncated mean is 1 + 2·φ(0.5)/Φ(0.5) ≈ 2.01832.
        var values = Draw(new NormalDistribution(1, 2), 7);
        Assert.All(values, value => Assert.True(value >= 0));
        Assert.InRange(values.Average(), 2.01832 - 0.02, 2.01832 + 0.02);
        Assert.All(Draw(new NormalDistribution(3, 0), 7, 100), value => Assert.Equal(3, value));
    }

    [Fact]
    public void Constant_returns_its_value_without_consuming_random_numbers()
    {
        var used = new RandomStream(5);
        var fresh = new RandomStream(5);
        Assert.Equal(4, DistributionSampler.Sample(new ConstantDistribution(4), ref used));
        Assert.Equal(fresh.NextUInt64(), used.NextUInt64());
    }

    [Fact]
    public void Same_seed_repeats_the_same_samples()
    {
        var distribution = new TriangularDistribution(1, 2, 6);
        Assert.Equal(Draw(distribution, 99, 1000), Draw(distribution, 99, 1000));
        Assert.NotEqual(Draw(distribution, 99, 1000), Draw(distribution, 100, 1000));
    }

    [Theory]
    [MemberData(nameof(InvalidDistributions))]
    public void Invalid_parameters_are_rejected_by_model_validation(Distribution distribution)
    {
        Assert.ThrowsAny<ArgumentException>(() => Network(new ProcessorDefinition(distribution)).Validate());
        Assert.ThrowsAny<ArgumentException>(() => Network(new ProcessorDefinition(1), distribution).Validate());
    }

    public static TheoryData<Distribution> InvalidDistributions() =>
    [
        new ConstantDistribution(-1), new ConstantDistribution(double.NaN),
        new UniformDistribution(5, 1), new UniformDistribution(-1, 2), new UniformDistribution(0, double.PositiveInfinity),
        new ExponentialDistribution(0), new ExponentialDistribution(-2),
        new TriangularDistribution(2, 1, 3), new TriangularDistribution(1, 4, 3), new TriangularDistribution(2, 2, 2),
        new NormalDistribution(0, 1), new NormalDistribution(5, -1), new NormalDistribution(double.NaN, 1),
        new EmpiricalDistribution(), new EmpiricalDistribution(new EmpiricalPoint(-1, 1)),
        new EmpiricalDistribution(new EmpiricalPoint(1, -1)), new EmpiricalDistribution(new EmpiricalPoint(1, 0)),
        new EmpiricalDistribution(new EmpiricalPoint(1, double.MaxValue), new EmpiricalPoint(2, double.MaxValue))
    ];

    [Fact]
    public void Missing_distributions_are_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => Network(new ProcessorDefinition(null!)).Validate());
        Assert.Throws<ArgumentNullException>(() => new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, null!, 1), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")).Validate());
    }

    [Fact]
    public void Numbers_convert_to_constants_and_empirical_compares_by_value()
    {
        Assert.Equal(new ConstantDistribution(4), new ProcessorDefinition(4).ProcessingTime);
        Assert.Equal(new SourceDefinition(0, 2.5, 1), new SourceDefinition(0, new ConstantDistribution(2.5), 1));
        Assert.Equal(new EmpiricalDistribution(new EmpiricalPoint(1, 2)), new EmpiricalDistribution(new EmpiricalPoint(1, 2)));
        Assert.Equal(new EmpiricalDistribution(new EmpiricalPoint(1, 2)).GetHashCode(),
            new EmpiricalDistribution(new EmpiricalPoint(1, 2)).GetHashCode());
        Assert.NotEqual(new EmpiricalDistribution(new EmpiricalPoint(1, 2)), new EmpiricalDistribution(new EmpiricalPoint(2, 1)));
    }

    private static double[] Draw(Distribution distribution, ulong seed, int count = Samples)
    {
        var stream = new RandomStream(seed);
        var values = new double[count];
        for (var i = 0; i < values.Length; i++) values[i] = DistributionSampler.Sample(distribution, ref stream);
        return values;
    }

    private static NetworkDefinition Network(ProcessorDefinition processor, Distribution? interval = null) => new(
        new SourceNodeDefinition("s", new SourceDefinition(0, interval ?? 1, 1), RoutingDefinition.To("m")),
        new ProcessorNodeDefinition("m", processor, RoutingDefinition.To("out")),
        new SinkNodeDefinition("out"));
}
