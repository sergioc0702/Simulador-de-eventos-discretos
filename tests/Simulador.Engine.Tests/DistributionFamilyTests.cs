using Simulador.Engine.Randomness;
using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

/// <summary>
/// The families added for FlexSim parity. Expected values are closed forms evaluated with Python's math
/// module and checked against Python's own generators: see Reference/distribution_reference.py. Seeds are
/// fixed, so every check is reproducible; tolerances are five standard errors of each estimate.
/// </summary>
public sealed class DistributionFamilyTests
{
    private const int Samples = 400_000;

    public static TheoryData<DistributionFamily, double[], double, double, double[], double> Continuous() => new()
    {
        { DistributionFamily.Gamma, [2.0, 3.0, 4.0], 14, 36, [8, 0.1428765395014529, 13, 0.4988677193588429, 20, 0.8487961172233522], 0.03 },
        { DistributionFamily.Gamma, [0.0, 2.0, 0.5], 1.0, 2.0, [0.1, 0.24817036595415065, 0.5, 0.5204998778130464, 2, 0.8427007929497147], 0.04 },
        { DistributionFamily.Erlang, [1.0, 2.0, 3.0], 7, 12, [4, 0.1911531694619418, 6.5, 0.5185432952869837, 10, 0.8264219290899639], 0.03 },
        { DistributionFamily.Weibull, [1.0, 3.0, 1.5], 3.708235878852801, 3.3812125633253856, [2, 0.17506451007071333, 3.5, 0.5326728701282739, 5.5, 0.8407240915099786], 0.03 },
        { DistributionFamily.Lognormal, [1.0, 0.5, 0.4], 2.7860384307500734, 0.5534881011446781, [2.2, 0.21354063696329761, 2.65, 0.500773237335304, 3.3, 0.7973725120684163], 0.03 },
        { DistributionFamily.Lognormal2, [0.0, 9.407, 0.4628], 10.470334920840866, 26.184669214417667, [6, 0.1656042827454796, 9.4, 0.4993583103131163, 14, 0.804864333278728], 0.03 },
        { DistributionFamily.LognormalMeanStdDev, [10.0, 4.0], 10.0, 16.000000000000007, [7, 0.151206987358209, 9.5, 0.5877229197086458, 13, 0.85177505456256], 0.05 },
        { DistributionFamily.LogLogistic, [0.0, 53.854, 10.428], 54.67734684820854, 93.85522942438612, [50, 0.31554592159361317, 54, 0.5070576325897318, 58, 0.6842573230755262], 0.03 },
        { DistributionFamily.LogLaplace, [0.0, 2.0, 6.0], 2.057142857142857, 0.26816326530612244, [1.6, 0.13107200000000005, 2, 0.5, 2.6, 0.8964118944834983], 0.05 },
        { DistributionFamily.InverseGaussian, [1.0, 2.0, 8.0], 3, 1.0, [2.2, 0.20464152445419612, 2.9, 0.5530282627269245, 3.8, 0.8246885655039301], 0.03 },
        { DistributionFamily.PearsonT5, [0.0, 7.0, 8.0], 1.0, 0.16666666666666666, [0.7, 0.22022064660169927, 0.95, 0.543990472313107, 1.3, 0.8235004281630702], 0.04 },
        { DistributionFamily.PearsonT6, [0.0, 2.0, 3.0, 8.0], 0.8571428571428571, 0.40816326530612246, [0.4, 0.22477320212873997, 0.75, 0.5413944781726162, 1.2, 0.7889972291886811], 0.05 },
        { DistributionFamily.InvertedWeibull, [0.0, 2.0, 6.0], 2.2575740598162515, 0.3198311221503696, [1.8, 0.1523345144692071, 2.1, 0.4741576599626021, 2.6, 0.8128763995767169], 0.05 },
        { DistributionFamily.Pareto, [2.0, 6.0], 2.4, 0.24, [2.08, 0.2096854742698545, 2.25, 0.506729815727428, 2.6, 0.7928237889669967], 0.06 },
        { DistributionFamily.JohnsonBounded, [1.0, 5.0, 0.5, 1.2], 2.6418825736333518, 0.5008613651376299, [2, 0.20658303540989675, 2.8, 0.6022576694524926, 3.8, 0.9353360310101889], 0.03 },
        { DistributionFamily.JohnsonUnbounded, [10.0, 2.0, -0.5, 2.0], 10.572494512033606, 1.390531862150448, [9.5, 0.1598844445198069, 10.6, 0.5363912037772374, 11.8, 0.8681596640030684], 0.03 },
        { DistributionFamily.Beta, [1.0, 4.0, 2.0, 3.0], 2.2, 0.36, [1.7, 0.2339296296296295, 2.1, 0.4665222222222221, 2.7, 0.7803000000000002], 0.03 },
        { DistributionFamily.Logistic, [153.5, 10.0], 153.5, 328.9868133696453, [140, 0.20587037180094733, 153.5, 0.5, 168, 0.8099984339846871], 0.03 },
        { DistributionFamily.Laplace, [10.0, 1.0], 10, 2, [9, 0.18393972058572117, 10, 0.5, 11.2, 0.8494028940438989], 0.03 },
        { DistributionFamily.ExtremeValueMax, [10.0, 2.0], 11.154431329803066, 6.579736267392906, [9, 0.1922956455479649, 11, 0.545239211892605, 13.5, 0.8404868737475784], 0.03 },
        { DistributionFamily.ExtremeValueMin, [20.0, 2.0], 18.845568670196933, 6.579736267392906, [16.5, 0.15951312625242164, 19, 0.45476078810739495, 21, 0.807704354452035], 0.03 }
    };

    public static TheoryData<DistributionFamily, double[], double, double, double[], double> Discrete() => new()
    {
        { DistributionFamily.Poisson, [3.5], 3.5, 3.5, [2, 0.1849589734617009, 3, 0.2157854690386509, 5, 0.13216859978617365], 0.03 },
        { DistributionFamily.Poisson, [1500.0], 1500, 1500, [1480, 0.009069633430052643, 1500, 0.01030007314512645, 1550, 0.0044439005886857934], 0.03 },
        { DistributionFamily.Binomial, [20.0, 30.0], 6.0, 4.199999999999999, [4, 0.13042097437387049, 6, 0.19163898275344238, 9, 0.06536956554563488], 0.03 },
        { DistributionFamily.Binomial, [100000.0, 40.0], 40000.0, 24000.0, [39900, 0.0020916162703737574, 40000, 0.0025751545514851155, 40150, 0.0016108050544288246], 0.03 },
        { DistributionFamily.Bernoulli, [30.0, 5.0, 2.0], 2.9, 1.89, [5, 0.3, 2, 0.7, 3, 0], 0.03 },
        { DistributionFamily.Geometric, [25.0], 3.0, 12.0, [0, 0.25, 1, 0.1875, 4, 0.0791015625], 0.04 },
        { DistributionFamily.NegativeBinomial, [3.0, 40.0], 4.499999999999999, 11.249999999999996, [2, 0.13824000000000003, 4, 0.12441600000000001, 8, 0.04837294079999999], 0.03 },
        { DistributionFamily.Hypergeometric, [10.0, 30.0, 100.0], 3.0, 1.9090909090909087, [2, 0.23723161394276682, 3, 0.28116339430253845, 5, 0.09963727785596206], 0.03 },
        { DistributionFamily.Logarithmic, [0.7], 1.9380282718592534, 2.7041406570050794, [1, 0.5814084815577761, 2, 0.20349296854522164, 5, 0.027919235284404403], 0.05 },
        { DistributionFamily.DiscreteUniform, [2.0, 7.0], 4.5, 2.9166666666666665, [2, 0.16666666666666666, 4, 0.16666666666666666, 7, 0.16666666666666666], 0.03 }
    };

    [Theory]
    [MemberData(nameof(Continuous))]
    public void Continuous_families_match_their_moments_and_distribution_function(
        DistributionFamily family, double[] parameters, double mean, double variance, double[] points, double varianceTolerance)
    {
        var values = Draw(new ParametricDistribution(family, parameters), 2026);
        AssertMoments(values, mean, variance, varianceTolerance);
        for (var i = 0; i < points.Length; i += 2)
            AssertShare(values.Count(value => value <= points[i]), points[i + 1], $"F({points[i]})");
    }

    [Theory]
    [MemberData(nameof(Discrete))]
    public void Discrete_families_match_their_moments_and_probabilities(
        DistributionFamily family, double[] parameters, double mean, double variance, double[] points, double varianceTolerance)
    {
        var values = Draw(new ParametricDistribution(family, parameters), 2026);
        Assert.All(values, value => Assert.Equal(Math.Floor(value), value));
        AssertMoments(values, mean, variance, varianceTolerance);
        for (var i = 0; i < points.Length; i += 2)
            AssertShare(values.Count(value => value == points[i]), points[i + 1], $"P({points[i]})");
    }

    [Theory]
    [MemberData(nameof(Continuous))]
    [MemberData(nameof(Discrete))]
    public void Catalog_reports_the_same_moments_as_the_reference(
        DistributionFamily family, double[] parameters, double mean, double variance, double[] points, double varianceTolerance)
    {
        _ = points;
        _ = varianceTolerance;
        var (catalogMean, catalogVariance) = DistributionFamilies.Moments(family, parameters);
        // Johnson SB has no closed form: the catalog integrates numerically.
        var tolerance = family == DistributionFamily.JohnsonBounded ? 1e-8 : 1e-11;
        Assert.InRange(catalogMean, mean - tolerance * Math.Abs(mean), mean + tolerance * Math.Abs(mean));
        Assert.InRange(catalogVariance, variance * (1 - tolerance), variance * (1 + tolerance));
    }

    [Fact]
    public void Cauchy_in_a_time_redraws_negative_values()
    {
        // Cauchy(5, 1) truncated at zero: F_T(x) = (F(x) − F(0)) / (1 − F(0)), F(0) = 0.0628.
        var values = Draw(new ParametricDistribution(DistributionFamily.Cauchy, 5, 1), 11);
        Assert.All(values, value => Assert.True(value >= 0 && double.IsFinite(value)));
        AssertShare(values.Count(value => value <= 3), 0.0904328211304341, "F(3)");
        AssertShare(values.Count(value => value <= 5), 0.46647718315638714, "F(5)");
        AssertShare(values.Count(value => value <= 8), 0.8907170463958534, "F(8)");
        Assert.True(double.IsNaN(DistributionFamilies.Moments(DistributionFamily.Cauchy, [5, 1]).Mean));
    }

    [Fact]
    public void Logistic_in_a_time_is_truncated_at_zero_by_resampling()
    {
        // Logistic(1, 2): 37.75 % of the draws are negative and drawn again; the truncated mean is 3.12977.
        var values = Draw(new ParametricDistribution(DistributionFamily.Logistic, 1, 2), 12);
        Assert.All(values, value => Assert.True(value >= 0));
        AssertShare(values.Count(value => value <= 0.5), 0.09684621515699902, "F(0.5)");
        AssertShare(values.Count(value => value <= 2), 0.39346934028736663, "F(2)");
        AssertShare(values.Count(value => value <= 5), 0.8084968510441337, "F(5)");
        var average = values.Average();
        var deviation = Math.Sqrt(values.Sum(value => (value - average) * (value - average)) / (values.Length - 1));
        Assert.InRange(average, 3.1297690800104196 - 5 * deviation / Math.Sqrt(Samples), 3.1297690800104196 + 5 * deviation / Math.Sqrt(Samples));
        Assert.Equal(0.3775406687981454, DistributionFamilies.NegativeShare(DistributionFamily.Logistic, [1, 2]), 12);
    }

    [Fact]
    public void Exponential_location_shifts_the_same_draws()
    {
        var plain = Draw(new ExponentialDistribution(2), 3, 1000);
        var shifted = Draw(new ExponentialDistribution(2) { Location = 1.5 }, 3, 1000);
        Assert.Equal(plain.Select(value => value + 1.5), shifted);
        Assert.NotEqual(new ExponentialDistribution(2), new ExponentialDistribution(2) { Location = 1.5 });
    }

    [Fact]
    public void Exponential_keeps_drawing_the_same_numbers_as_before()
    {
        var stream = new RandomStream(8);
        var expected = Enumerable.Range(0, 100).Select(_ => -1.25 * Math.Log(1 - stream.NextDouble())).ToArray();
        Assert.Equal(expected, Draw(new ExponentialDistribution(1.25), 8, 100));
    }

    [Fact]
    public void Continuous_empirical_tables_follow_the_FlexSim_rules()
    {
        // 10 %, 20 %, 30 % and 40 % on the values 1, 2, 3 and 4.
        EmpiricalPoint[] table = [new(1, 10), new(2, 20), new(3, 30), new(4, 40)];

        // To the next value: [1, 2), [2, 3), [3, 4) and exactly 4 for the last row.
        var toNext = Draw(new EmpiricalDistribution(table) { Interpolation = EmpiricalInterpolation.ToNext }, 4);
        Assert.All(toNext, value => Assert.InRange(value, 1, 4));
        AssertShare(toNext.Count(value => value == 4), 0.4, "P(4)");
        AssertShare(toNext.Count(value => value <= 1.5), 0.05, "F(1.5)");
        AssertShare(toNext.Count(value => value <= 3.5), 0.45, "F(3.5)");
        Assert.InRange(toNext.Average(), 3.3 - 0.005, 3.3 + 0.005);

        // From the previous value (0 before the first row): [0, 1), [1, 2), [2, 3) and [3, 4).
        var fromPrevious = Draw(new EmpiricalDistribution(table) { Interpolation = EmpiricalInterpolation.FromPrevious }, 5);
        Assert.All(fromPrevious, value => Assert.InRange(value, 0, 4));
        AssertShare(fromPrevious.Count(value => value <= 0.5), 0.05, "F(0.5)");
        AssertShare(fromPrevious.Count(value => value <= 3.5), 0.8, "F(3.5)");
        Assert.InRange(fromPrevious.Average(), 2.5 - 0.005, 2.5 + 0.005);

        Assert.NotEqual(new EmpiricalDistribution(table), new EmpiricalDistribution(table) { Interpolation = EmpiricalInterpolation.ToNext });
        Assert.NotEqual(new EmpiricalDistribution(table).GetHashCode(),
            new EmpiricalDistribution(table) { Interpolation = EmpiricalInterpolation.FromPrevious }.GetHashCode());
    }

    [Fact]
    public void Same_seed_repeats_every_family()
    {
        foreach (var info in DistributionFamilies.All)
        {
            var distribution = new ParametricDistribution(info.Family, DistributionFamilies.Example(info.Family));
            Assert.Null(DistributionFamilies.Problem(info.Family, DistributionFamilies.Example(info.Family), forTimes: true));
            Assert.Equal(Draw(distribution, 99, 500), Draw(distribution, 99, 500));
            Assert.All(Draw(distribution, 99, 500), value => Assert.True(value >= 0 && double.IsFinite(value)));
        }
    }

    public static TheoryData<DistributionFamily, double[], string> Invalid() => new()
    {
        { DistributionFamily.Gamma, [0, 0, 2], "escala" },
        { DistributionFamily.Gamma, [-1, 1, 2], "ubicación" },
        { DistributionFamily.Gamma, [0, 1, double.NaN], "forma" },
        { DistributionFamily.Erlang, [0, 1, 2.5], "entero" },
        { DistributionFamily.Weibull, [0, 1, 0], "forma" },
        { DistributionFamily.Lognormal, [0, 1, 0], "desviación" },
        { DistributionFamily.LognormalMeanStdDev, [10, 9], "desviación" },
        { DistributionFamily.Beta, [3, 3, 1, 1], "máximo" },
        { DistributionFamily.Beta, [-1, 3, 1, 1], "mínimo" },
        { DistributionFamily.JohnsonBounded, [5, 1, 0, 1], "máximo" },
        { DistributionFamily.Pareto, [0, 2], "mínimo" },
        { DistributionFamily.Logistic, [-1, 2], "mediana" },
        { DistributionFamily.Laplace, [0, 2], "mediana" },
        { DistributionFamily.Cauchy, [-3, 1], "mediana" },
        { DistributionFamily.ExtremeValueMin, [1, 10], "mediana" },
        { DistributionFamily.JohnsonUnbounded, [0, 1, 1, 1], "mediana" },
        { DistributionFamily.Poisson, [0], "media" },
        { DistributionFamily.Poisson, [3e9], "2147483647" },
        { DistributionFamily.Binomial, [0, 50], "ensayos" },
        { DistributionFamily.Binomial, [10, 101], "probabilidad" },
        { DistributionFamily.Bernoulli, [50, -1, 2], "éxito" },
        { DistributionFamily.Geometric, [0], "probabilidad" },
        { DistributionFamily.NegativeBinomial, [1.5, 50], "éxitos" },
        { DistributionFamily.Hypergeometric, [5, 20, 10], "población" },
        { DistributionFamily.Logarithmic, [1], "θ" },
        { DistributionFamily.DiscreteUniform, [3, 2], "máximo" },
        { DistributionFamily.DiscreteUniform, [1.5, 4], "entero" }
    };

    [Theory]
    [MemberData(nameof(Invalid))]
    public void Invalid_parameters_explain_what_to_fix(DistributionFamily family, double[] parameters, string expected)
    {
        var distribution = new ParametricDistribution(family, parameters);
        var error = Assert.ThrowsAny<ArgumentException>(() => Network(distribution).Validate());
        Assert.Contains(expected, error.Message);
        Assert.Contains(DistributionFamilies.Info(family).Label, error.Message);
    }

    [Fact]
    public void Expressions_allow_negative_locations_that_times_reject()
    {
        Assert.NotNull(DistributionFamilies.Problem(DistributionFamily.Logistic, [-5, 1], forTimes: true));
        Assert.Null(DistributionFamilies.Problem(DistributionFamily.Logistic, [-5, 1], forTimes: false));
        Assert.Null(DistributionFamilies.Problem(DistributionFamily.Gamma, [-2, 1, 3], forTimes: false));
        Assert.NotNull(DistributionFamilies.Problem(DistributionFamily.Gamma, [0, -1, 3], forTimes: false));
    }

    [Fact]
    public void Wrong_parameter_counts_and_other_kinds_are_rejected()
    {
        Assert.Throws<ArgumentException>(() => new ParametricDistribution(DistributionFamily.Gamma, 1, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ParametricDistribution((DistributionFamily)999, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => Network(new ExponentialDistribution(2) { Location = -1 }).Validate());
        Assert.ThrowsAny<ArgumentException>(() => Network(new EmpiricalDistribution(new EmpiricalPoint(3, 1), new EmpiricalPoint(2, 1))
            { Interpolation = EmpiricalInterpolation.ToNext }).Validate());
        Assert.ThrowsAny<ArgumentException>(() => Network(new EmpiricalDistribution(new EmpiricalPoint(1, 1))
            { Interpolation = (EmpiricalInterpolation)7 }).Validate());
        // Descending values are fine for the discrete table.
        Network(new EmpiricalDistribution(new EmpiricalPoint(3, 1), new EmpiricalPoint(2, 1))).Validate();
    }

    [Fact]
    public void Parametric_distributions_compare_by_value()
    {
        Assert.Equal(new ParametricDistribution(DistributionFamily.Gamma, 0, 2, 3), new ParametricDistribution(DistributionFamily.Gamma, 0, 2, 3));
        Assert.Equal(new ParametricDistribution(DistributionFamily.Gamma, 0, 2, 3).GetHashCode(),
            new ParametricDistribution(DistributionFamily.Gamma, 0, 2, 3).GetHashCode());
        Assert.NotEqual(new ParametricDistribution(DistributionFamily.Gamma, 0, 2, 3), new ParametricDistribution(DistributionFamily.Erlang, 0, 2, 3));
        var values = new double[] { 0, 2, 3 };
        var distribution = new ParametricDistribution(DistributionFamily.Gamma, values);
        values[1] = 9;
        Assert.Equal(2, distribution.Parameters[1]);
    }

    [Fact]
    public void Catalog_names_are_unique_and_usable()
    {
        Assert.Equal(Enum.GetValues<DistributionFamily>().Length, DistributionFamilies.All.Count);
        Assert.Equal(DistributionFamilies.All.Count, DistributionFamilies.All.Select(info => info.Literal).Distinct().Count());
        Assert.Equal(DistributionFamilies.All.Count, DistributionFamilies.All.Select(info => info.Function).Distinct().Count());
        foreach (var info in DistributionFamilies.All)
        {
            Assert.InRange(info.Parameters.Length, 1, 4);
            Assert.True(Simulador.Model.Expressions.ExpressionParser.IsIdentifier(info.Function));
            Assert.True(DistributionFamilies.TryFromLiteral(info.Literal, out var byLiteral) && byLiteral == info.Family);
            Assert.True(DistributionFamilies.TryFromFunction(info.Function.ToUpperInvariant(), out var byFunction) && byFunction == info.Family);
            Assert.False(info.Function is "uniforme" or "exponencial" or "normal" or "triangular" or "min" or "max");
        }
    }

    [Fact]
    public void Special_functions_match_reference_values()
    {
        // Python math.lgamma and math.erfc.
        Assert.Equal(4.599479878042022, SpecialFunctions.LogGamma(0.01), 12);
        Assert.Equal(0.5723649429247004, SpecialFunctions.LogGamma(0.5), 12);
        Assert.Equal(12.801827480081467, SpecialFunctions.LogGamma(10), 12);
        Assert.Equal(12815504.569147611, SpecialFunctions.LogGamma(1e6), 5);
        Assert.Equal(1.8427007929497148, SpecialFunctions.Erfc(-1), 14);
        Assert.Equal(1.0, SpecialFunctions.Erfc(0), 15);
        Assert.Equal(0.004677734981047265, SpecialFunctions.Erfc(2), 15);
        AssertRelative(1.5374597944280351e-12, SpecialFunctions.Erfc(5));
        Assert.Equal(0.8413447460685429, SpecialFunctions.NormalCdf(1), 13);
        AssertRelative(-9.9999999995e-11, SpecialFunctions.ExpM1(-1e-10));
        AssertRelative(1.1224297172982929e-29, SpecialFunctions.Erfc(8));
        Assert.Equal(-0.35667494393873245, SpecialFunctions.Log1P(-0.3), 15);
    }

    private static void AssertRelative(double expected, double actual) =>
        Assert.True(Math.Abs(actual - expected) <= 1e-13 * Math.Abs(expected), $"se esperaba {expected:R} y salió {actual:R}.");

    private static void AssertMoments(double[] values, double mean, double variance, double varianceTolerance)
    {
        var average = values.Average();
        var sampleVariance = values.Sum(value => (value - average) * (value - average)) / (values.Length - 1);
        var meanError = 5 * Math.Sqrt(variance / values.Length);
        Assert.InRange(average, mean - meanError, mean + meanError);
        Assert.InRange(sampleVariance, variance * (1 - varianceTolerance), variance * (1 + varianceTolerance));
    }

    private static void AssertShare(int count, double probability, string what)
    {
        var share = (double)count / Samples;
        var error = 5 * Math.Sqrt(probability * (1 - probability) / Samples);
        Assert.True(Math.Abs(share - probability) <= error,
            $"{what}: se esperaba {probability} ± {error} y salió {share}.");
    }

    private static double[] Draw(Distribution distribution, ulong seed, int count = Samples)
    {
        var stream = new RandomStream(seed);
        var values = new double[count];
        for (var i = 0; i < values.Length; i++) values[i] = DistributionSampler.Sample(distribution, ref stream);
        return values;
    }

    private static NetworkDefinition Network(Distribution time) => new(
        new SourceNodeDefinition("s", new SourceDefinition(0, 1, 1), RoutingDefinition.To("m")),
        new ProcessorNodeDefinition("m", new ProcessorDefinition(time), RoutingDefinition.To("out")),
        new SinkNodeDefinition("out"));
}
