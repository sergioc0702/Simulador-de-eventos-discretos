using Simulador.Engine.Randomness;
using Simulador.Model;
using Simulador.Model.Expressions;
using Xunit;

namespace Simulador.Engine.Tests;

/// <summary>
/// Acceptance case of increment 41: the 19 time expressions of the cheese model (minutes), written with the
/// parameters FlexSim uses, both as expressions and as element distributions. FlexSim's triangular takes
/// (minimum, maximum, mode); ours takes (minimum, mode, maximum), so triangular(5; 12; 8) becomes (5; 8; 12).
/// </summary>
public sealed class CheeseTimeTests
{
    private const int Samples = 20_000;

    private static ParametricDistribution Family(DistributionFamily family, params double[] parameters) => new(family, parameters);

    public static TheoryData<string, Distribution, double, double> Times()
    {
        var data = new TheoryData<string, Distribution, double, double>();
        void Add(string expression, Distribution distribution, double mean, double deviation) =>
            data.Add(expression, distribution, mean, deviation);
        void AddFamily(string expression, ParametricDistribution distribution)
        {
            var (mean, variance) = DistributionFamilies.Moments(distribution.Family, distribution.AsSpan());
            data.Add(expression, distribution, mean, Math.Sqrt(variance));
        }
        static double UniformDeviation(double a, double b) => (b - a) / Math.Sqrt(12);
        Add("normal(720; 15)", new NormalDistribution(720, 15), 720, 15);
        Add("exponencial(0; 2)", new ExponentialDistribution(2), 2, 2);
        Add("uniforme(4,1; 11,8)", new UniformDistribution(4.1, 11.8), 7.95, UniformDeviation(4.1, 11.8));
        AddFamily("lognormal2(0; 9,407; 0,4628)", Family(DistributionFamily.Lognormal2, 0, 9.407, 0.4628));
        Add("uniforme(5,0; 9,9)", new UniformDistribution(5, 9.9), 7.45, UniformDeviation(5, 9.9));
        Add("uniforme(28,1; 41,8)", new UniformDistribution(28.1, 41.8), 34.95, UniformDeviation(28.1, 41.8));
        Add("1440", new ConstantDistribution(1440), 1440, 0);
        AddFamily("lognormal2(0; 9,953; 0,2130)", Family(DistributionFamily.Lognormal2, 0, 9.953, 0.2130));
        AddFamily("gamma(0; 1,1563; 16,028)", Family(DistributionFamily.Gamma, 0, 1.1563, 16.028));
        Add("normal(15,32; 2,58)", new NormalDistribution(15.32, 2.58), 15.32, 2.58);
        Add("uniforme(4,6; 10,0)", new UniformDistribution(4.6, 10), 7.3, UniformDeviation(4.6, 10));
        Add("normal(45,04; 1,21)", new NormalDistribution(45.04, 1.21), 45.04, 1.21);
        Add("triangular(5; 8; 12)", new TriangularDistribution(5, 8, 12), 25.0 / 3,
            Math.Sqrt((25 + 64 + 144 - 40 - 60 - 96) / 18.0));
        AddFamily("loglogistica(0; 93,806; 10,056)", Family(DistributionFamily.LogLogistic, 0, 93.806, 10.056));
        AddFamily("loglogistica(0; 111,683; 7,574)", Family(DistributionFamily.LogLogistic, 0, 111.683, 7.574));
        AddFamily("gamma(0; 0,6273; 228,462)", Family(DistributionFamily.Gamma, 0, 0.6273, 228.462));
        AddFamily("logistica(153,517; 5,801)", Family(DistributionFamily.Logistic, 153.517, 5.801));
        AddFamily("lognormal2(0; 41,04; 0,0758)", Family(DistributionFamily.Lognormal2, 0, 41.04, 0.0758));
        AddFamily("loglogistica(0; 53,854; 10,428)", Family(DistributionFamily.LogLogistic, 0, 53.854, 10.428));
        return data;
    }

    [Fact]
    public void The_table_has_the_19_times_of_the_model() => Assert.Equal(19, Times().Count());

    [Theory]
    [MemberData(nameof(Times))]
    public void Each_time_is_valid_and_draws_its_theoretical_mean(string expression, Distribution distribution, double mean, double deviation)
    {
        _ = expression;
        new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 1, 1), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(distribution), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")).Validate();
        var stream = new RandomStream(41);
        var values = new double[Samples];
        for (var i = 0; i < Samples; i++) values[i] = DistributionSampler.Sample(distribution, ref stream);
        AssertMean(values, mean, deviation);
        Assert.All(values, value => Assert.True(value >= 0));
    }

    [Theory]
    [MemberData(nameof(Times))]
    public void Each_time_is_written_as_an_expression_with_the_same_parameters(string expression, Distribution distribution, double mean, double deviation)
    {
        _ = distribution;
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 1, 1), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")), 41);
        var runtime = run.CreateExpressionRuntime("salida");
        var compiled = runtime.Compile(new ExpressionDefinition(expression));
        var values = new double[Samples];
        for (var i = 0; i < Samples; i++) values[i] = runtime.Evaluate(compiled, default, "prueba");
        AssertMean(values, mean, deviation);
    }

    private static void AssertMean(double[] values, double mean, double deviation)
    {
        var average = values.Average();
        var error = 5 * deviation / Math.Sqrt(values.Length) + 1e-9 * Math.Abs(mean);
        Assert.True(Math.Abs(average - mean) <= error, $"se esperaba {mean} ± {error} y salió {average}.");
    }
}
