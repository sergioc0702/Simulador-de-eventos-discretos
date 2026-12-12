using Simulador.Application.Analysis;
using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class ScenarioComparisonTests
{
    private static readonly ScenarioMeasure Outputs = new(ScenarioMeasureKind.OutputsPerHour);

    [Fact]
    public void BestPicksTheHighestOutputs()
    {
        var cases = new[] { Candidate(10), Candidate(14), Candidate(12), Candidate(14) };
        Assert.Same(cases[1], ScenarioComparison.Best(cases, Outputs));
    }

    [Fact]
    public void BestPicksTheLowestWaiting()
    {
        var cases = new[] { Candidate(10, 30), Candidate(14, 20), Candidate(12, 25) };
        Assert.Same(cases[1], ScenarioComparison.Best(cases, new ScenarioMeasure(ScenarioMeasureKind.WaitingTime)));
    }

    [Fact]
    public void BestIsNullWithoutDirection() =>
        Assert.Null(ScenarioComparison.Best([Candidate(10)], new ScenarioMeasure(ScenarioMeasureKind.Utilization, "m")));

    [Fact]
    public void BestSkipsScenariosWithoutTheMeasure()
    {
        var valid = Candidate(10);
        var empty = new Scenario("Sin datos", new ExperimentResult(0, 3600, 1, []));
        Assert.Same(valid, ScenarioComparison.Best([empty, valid], Outputs));
    }

    private static Scenario Candidate(long outputs, double waiting = 0) =>
        new("Caso", new ExperimentResult(0, 3600, 1,
            [new ReplicationResult(1, 1, new WindowStatistics(0, 3600, outputs, 0, waiting, 0, [], []), false)]));

    /// <summary>One machine «m» (or <paramref name="node"/>); outputs per hour equal the completed parts, utilization is completed / 100.</summary>
    internal static ExperimentResult Experiment(int[] seeds, double[] completed, string node = "m") =>
        new(0, 3600, seeds.Length, seeds.Select((seed, i) => new ReplicationResult(i + 1, seed,
            new WindowStatistics(0, 3600, (long)completed[i], 1, 2, 3,
                [new NodeWindow(node, FlowNodeKind.Processor, (long)completed[i], 0.5, completed[i] / 100, 0, 0)], []), false)).ToArray());

    [Fact]
    public void Same_seeds_and_replications_give_a_paired_difference()
    {
        var baseline = Experiment([1, 2, 3], [10, 12, 14]);
        var scenario = Experiment([1, 2, 3], [11, 13, 16]);
        Assert.True(ScenarioComparison.ArePaired(scenario, baseline));
        var difference = ScenarioComparison.Compare(scenario, baseline, Outputs)!.Value;
        var expected = Estimate.Of([1d, 1, 2]);
        Assert.True(difference.Paired);
        Assert.Equal(expected.Mean, difference.Mean, 9);
        Assert.Equal(expected.HalfWidth, difference.HalfWidth, 9);
        // 1,33 ± 1,43: the interval contains 0.
        Assert.False(difference.IsClear);
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(3, 4)]
    public void Overlap_preserves_all_means_without_claiming_independence(int first, int second)
    {
        var baseline = Experiment([1, 2, 3], [10, 12, 14]);
        var scenario = Experiment([first, second], [50, 54]);
        var delta = ScenarioComparison.Compare(scenario, baseline, Outputs)!.Value;
        Assert.Equal(40d, delta.Mean);
        Assert.True(double.IsNaN(delta.HalfWidth));
        Assert.False(delta.IsClear);
    }

    [Fact]
    public void Disjoint_seeds_use_Welch()
    {
        var baseline = Experiment([1, 2, 3], [10, 12, 14]);
        var scenario = Experiment([4, 5, 6], [11, 13, 16]);
        Assert.False(ScenarioComparison.ArePaired(scenario, baseline));
        Assert.False(ScenarioComparison.ArePaired(Experiment([1, 2], [10, 12]), baseline));
        var difference = ScenarioComparison.Compare(scenario, baseline, Outputs)!.Value;
        Assert.False(difference.Paired);
        Assert.Equal(4d / 3, difference.Mean, 9);
        // Variances 19/3 and 4 over 3 replications each; Welch–Satterthwaite gives 3,8 degrees of freedom, taken as 3.
        Assert.Equal(StudentT.Quantile975(3) * Math.Sqrt(31d / 9), difference.HalfWidth, 9);
    }

    [Fact]
    public void A_difference_is_clear_when_its_interval_leaves_out_zero()
    {
        var baseline = Experiment([1, 2, 3], [10, 11, 12]);
        var faster = Experiment([1, 2, 3], [20, 21, 23]);
        var up = ScenarioComparison.Compare(faster, baseline, Outputs)!.Value;
        Assert.True(up.IsClear);
        Assert.True(up.Mean > 0);
        var down = ScenarioComparison.Compare(baseline, faster, Outputs)!.Value;
        Assert.True(down.IsClear);
        Assert.True(down.Mean < 0);
        var same = ScenarioComparison.Compare(baseline, baseline, Outputs)!.Value;
        Assert.Equal((0d, 0d, false), (same.Mean, same.HalfWidth, same.IsClear));
    }

    [Fact]
    public void With_one_replication_there_is_no_interval_and_nothing_is_clear()
    {
        var difference = ScenarioComparison.Compare(Experiment([1], [20]), Experiment([1], [10]), Outputs)!.Value;
        Assert.Equal(10, difference.Mean, 9);
        Assert.True(double.IsNaN(difference.HalfWidth));
        Assert.False(difference.IsClear);
    }

    [Fact]
    public void A_measure_missing_in_a_scenario_has_no_difference()
    {
        var baseline = Experiment([1, 2], [10, 12]);
        var other = Experiment([1, 2], [10, 12], node: "otra");
        var machine = new ScenarioMeasure(ScenarioMeasureKind.Utilization, "m");
        Assert.Equal(0, ScenarioComparison.EstimateOf(other, machine).Samples);
        Assert.Null(ScenarioComparison.Compare(other, baseline, machine));
        Assert.Equal(0.11, ScenarioComparison.EstimateOf(baseline, machine).Mean, 9);
    }

    [Fact]
    public void Measures_cover_the_plant_and_the_elements_of_every_scenario()
    {
        var first = new ExperimentResult(0, 100, 1, [new ReplicationResult(1, 1, new WindowStatistics(0, 100, 3, 1, 2, 3,
        [
            new NodeWindow("e", FlowNodeKind.Source, 3, 0, double.NaN, double.NaN, double.NaN),
            new NodeWindow("m", FlowNodeKind.Processor, 3, 0.5, 0.5, 0, 0),
            new NodeWindow("op", FlowNodeKind.Operators, 0, 0.5, 0.5, double.NaN, double.NaN),
            new NodeWindow("p", FlowNodeKind.Waypoint, 0, 0, double.NaN, double.NaN, double.NaN),
            new NodeWindow("s", FlowNodeKind.Sink, 3, 0, double.NaN, double.NaN, double.NaN)
        ], []), false)]);
        var second = Experiment([1], [5], node: "otra");
        Assert.Equal(["Salidas por hora", "En el sistema", "Espera media", "Permanencia media",
                "Contenido medio · e", "Utilización · m", "Contenido medio · m", "Utilización · op", "Utilización · otra", "Contenido medio · otra"],
            ScenarioComparison.Measures([new Scenario("Base", first), new Scenario("Otra", second)]).Select(measure => measure.Label));
        Assert.Equal((" s", false, true), (new ScenarioMeasure(ScenarioMeasureKind.WaitingTime).Unit,
            new ScenarioMeasure(ScenarioMeasureKind.WaitingTime).IsPercent, new ScenarioMeasure(ScenarioMeasureKind.Utilization, "m").IsPercent));
    }
}
