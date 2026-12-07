using Simulador.Application.Analysis;
using Simulador.Application.Editing;
using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class OptimizerTests
{
    private static readonly ScenarioMeasure Residence = new(ScenarioMeasureKind.TimeInSystem);

    [Fact]
    public async Task AGridThatFitsTheBudgetIsTriedWhole()
    {
        var result = await Optimizer.RunAsync(Line(), new OptimizationRequest(Residence, [new SweepRange("ciclo", 1, 3, 0.5)]));
        Assert.Equal(OptimizationStatus.Completed, result.Status);
        Assert.True(result.Exhaustive);
        Assert.Equal(5, result.GridSize);
        Assert.Equal(["ciclo = 1", "ciclo = 1.5", "ciclo = 2", "ciclo = 2.5", "ciclo = 3"], result.Trials.Select(trial => trial.Name));
        Assert.Equal("ciclo = 1", result.Best!.Name);
        Assert.Equal(1, result.Best.Objective.Mean, 9);
        // Deterministic replications: every other combination is clearly worse.
        Assert.All(result.Trials.Skip(1), trial => Assert.Equal(TrialVerdict.Worse, trial.Verdict));
        Assert.Equal([result.Best], result.Selected);
        Assert.True(result.HasIntervals);
    }

    [Fact]
    public async Task ALargerGridIsSearchedByPatternsFromTheCurrentValues()
    {
        var request = new OptimizationRequest(Residence, [new SweepRange("ciclo", 0.5, 5, 0.5), new SweepRange("dummy", 0, 9, 1)], Budget: 12);
        var first = await Optimizer.RunAsync(Line(), request);
        Assert.False(first.Exhaustive);
        Assert.Equal(100, first.GridSize);
        Assert.Equal(12, first.Trials.Count);
        Assert.Equal(first.Trials.Count, first.Trials.Select(trial => trial.Name).Distinct().Count());
        Assert.Equal("ciclo = 3; dummy = 5", first.Trials[0].Name);
        Assert.Equal(["ciclo = 2.5; dummy = 5", "ciclo = 3.5; dummy = 5", "ciclo = 3; dummy = 4", "ciclo = 3; dummy = 6"],
            first.Trials.Skip(1).Take(4).Select(trial => trial.Name));
        Assert.Equal("ciclo = 1; dummy = 5", first.Best!.Name);

        var second = await Optimizer.RunAsync(Line(), request);
        Assert.Equal(first.Trials.Select(trial => (trial.Name, trial.Objective)), second.Trials.Select(trial => (trial.Name, trial.Objective)));
    }

    [Fact]
    public async Task CombinationsThatGiveTheSameResultCannotBeTold()
    {
        var result = await Optimizer.RunAsync(Line(), new OptimizationRequest(Residence,
            [new SweepRange("ciclo", 1, 2, 1), new SweepRange("dummy", 0, 1, 1)]));
        Assert.Equal("ciclo = 1; dummy = 0", result.Best!.Name);
        var twin = result.Trials.Single(trial => trial.Name == "ciclo = 1; dummy = 1");
        Assert.Equal(TrialVerdict.NotDistinguishable, twin.Verdict);
        Assert.Equal(0, twin.FromBest!.Value.Mean, 12);
        Assert.Equal(["ciclo = 1; dummy = 0", "ciclo = 1; dummy = 1"], result.Selected.Select(trial => trial.Name));
    }

    [Fact]
    public async Task ComparisonsWithTheBestUseBonferroniIntervals()
    {
        var project = Line(new ExponentialDistribution(1.5)) with { Run = new RunSettings(3000) { Replications = 6 } };
        var result = await Optimizer.RunAsync(project, new OptimizationRequest(Residence, [new SweepRange("puestos", 1, 3, 1)]));
        var best = result.Best!;
        var others = result.Trials.Where(trial => !ReferenceEquals(trial, best)).ToArray();
        Assert.Equal(2, others.Length);
        var quantile = StudentT.Quantile(1 - 0.05 / (2 * 2), 5);
        foreach (var trial in others)
        {
            var differences = trial.Experiment.Replications.Zip(best.Experiment.Replications,
                (x, y) => x.Window.MeanTimeInSystem - y.Window.MeanTimeInSystem).ToArray();
            var mean = differences.Average();
            var deviation = Math.Sqrt(differences.Sum(value => (value - mean) * (value - mean)) / 5);
            Assert.Equal(mean, trial.FromBest!.Value.Mean, 9);
            Assert.Equal(quantile * deviation / Math.Sqrt(6), trial.FromBest.Value.HalfWidth, 9);
            Assert.Equal(mean - trial.FromBest.Value.HalfWidth > 0 ? TrialVerdict.Worse : TrialVerdict.NotDistinguishable, trial.Verdict);
        }
        Assert.Equal(TrialVerdict.Worse, result.Trials.Single(trial => trial.Name == "puestos = 1").Verdict);
    }

    [Fact]
    public async Task WithOneReplicationOnlyTheBestIsSelected()
    {
        var project = Line() with { Run = new RunSettings(200) };
        var result = await Optimizer.RunAsync(project, new OptimizationRequest(Residence, [new SweepRange("ciclo", 1, 2, 0.5)]));
        Assert.False(result.HasIntervals);
        Assert.All(result.Trials.Where(trial => trial != result.Best), trial => Assert.Equal(TrialVerdict.Undetermined, trial.Verdict));
        Assert.Single(result.Selected);
    }

    [Fact]
    public async Task CombinationsTheModelDoesNotAdmitAreSkipped()
    {
        var result = await Optimizer.RunAsync(Line(), new OptimizationRequest(Residence, [new SweepRange("puestos", 0, 2, 1)]));
        Assert.Equal(1, result.Skipped);
        Assert.Equal(["puestos = 1", "puestos = 2"], result.Trials.Select(trial => trial.Name));
    }

    [Fact]
    public async Task AProjectMeasureWithAGoalCanBeTheObjective()
    {
        var project = Line() with { Measures = [new ProjectMeasure("costo", "permanencia_media * 10 + parametro.ciclo_precio * 0", MeasureGoal.Minimize)] };
        project = project with
        {
            Network = project.Network.WithGlobals([.. project.Network.Globals, new GlobalValue("ciclo_precio", 3)]),
            Parameters = [.. project.Parameters, ModelParameter.Free("ciclo_precio")]
        };
        var result = await Optimizer.RunAsync(project, new OptimizationRequest(new ScenarioMeasure(ScenarioMeasureKind.Measure, "COSTO"),
            [new SweepRange("ciclo", 1, 2, 0.5)]));
        Assert.Equal(MeasureGoal.Minimize, result.Objective.Goal);
        Assert.Equal("costo", result.Objective.NodeId);
        Assert.Equal(10, result.Best!.Objective.Mean, 9);
    }

    [Fact]
    public async Task CancellingKeepsTheCombinationsAlreadyTried()
    {
        using var stop = new CancellationTokenSource();
        var progress = new Immediate(report => { if (report.Tried == 2) stop.Cancel(); });
        var result = await Optimizer.RunAsync(Line(), new OptimizationRequest(Residence, [new SweepRange("ciclo", 1, 3, 0.5)]), progress, stop.Token);
        Assert.Equal(OptimizationStatus.Cancelled, result.Status);
        Assert.Equal("ciclo = 1", Assert.Single(result.Trials).Name);
        Assert.False(result.Exhaustive);
    }

    [Theory]
    [InlineData("utilizacion", "dirección")]
    [InlineData("sin_objetivo", "no tiene objetivo")]
    [InlineData("presupuesto", "presupuesto")]
    [InlineData("cuatro", "entre 1 y 3")]
    [InlineData("repetido", "dos veces")]
    [InlineData("eje", "más de 1000")]
    public void BadRequestsAreReportedBeforeRunning(string problem, string reason)
    {
        var project = Line() with { Measures = [new ProjectMeasure("sin_objetivo", "terminadas")] };
        var ok = new SweepRange("ciclo", 1, 2, 1);
        var request = problem switch
        {
            "utilizacion" => new OptimizationRequest(new ScenarioMeasure(ScenarioMeasureKind.Utilization, "maquina"), [ok]),
            "sin_objetivo" => new OptimizationRequest(new ScenarioMeasure(ScenarioMeasureKind.Measure, "sin_objetivo"), [ok]),
            "presupuesto" => new OptimizationRequest(Residence, [ok], Budget: 0),
            "cuatro" => new OptimizationRequest(Residence, [ok, ok, ok, ok]),
            "repetido" => new OptimizationRequest(Residence, [ok, new SweepRange("CICLO", 1, 3, 1)]),
            _ => new OptimizationRequest(Residence, [new SweepRange("ciclo", 1, 2, 0.0001)])
        };
        var error = Assert.Throws<ArgumentException>(() => Optimizer.Validate(project, request));
        Assert.Contains(reason, error.Message);
    }

    [Theory]
    [InlineData(0.975, 1, 12.7062)]
    [InlineData(0.975, 10, 2.2281)]
    [InlineData(0.975, 30, 2.0423)]
    [InlineData(0.995, 10, 3.169273)]
    [InlineData(0.99, 5, 3.364930)]
    [InlineData(0.999, 20, 3.551808)]
    [InlineData(0.95, 1, 6.313752)]
    [InlineData(0.025, 5, -2.570582)]
    [InlineData(0.5, 7, 0)]
    public void TheStudentQuantileCoversAnyLevel(double probability, int freedom, double expected) =>
        Assert.Equal(expected, StudentT.Quantile(probability, freedom), 4);

    [Fact]
    public void TheGeneralQuantileAgreesWithTheTable()
    {
        foreach (var freedom in Enumerable.Range(1, 60))
            Assert.Equal(StudentT.Quantile975(freedom), StudentT.Quantile(0.975, freedom), 3);
    }

    [Fact]
    public async Task Adaptive_search_tests_values_off_grid_and_repeats_the_same_sequence()
    {
        var project = Line();
        var request = new OptimizationRequest(Residence, [new SweepRange("ciclo", 1, 2, 1), new SweepRange("puestos", 1, 3, 2)], 18)
        { Mode = OptimizationMode.Adaptive };
        var first = await Optimizer.RunAsync(project, request);
        var second = await Optimizer.RunAsync(project, request);
        Assert.False(first.Exhaustive);
        Assert.Equal(18, first.Trials.Count);
        Assert.Contains(first.Trials, trial => trial.Values["ciclo"] is > 1 and < 2);
        Assert.All(first.Trials, trial =>
        {
            var places = trial.Values["puestos"];
            Assert.InRange(places, 1, 3);
            Assert.Equal(Math.Round(places), places);
        });
        Assert.Equal(first.Trials.Select(trial => (trial.Name, trial.Objective, trial.Verdict)),
            second.Trials.Select(trial => (trial.Name, trial.Objective, trial.Verdict)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Constraints_exclude_a_better_objective_and_report_undefined_means(bool adaptive)
    {
        var request = new OptimizationRequest(Residence, [new SweepRange("ciclo", 1, 2, 0.5)], 10)
        {
            Mode = adaptive ? OptimizationMode.Adaptive : OptimizationMode.Grid,
            Constraints = [new(Residence, ConstraintRelation.AtLeast, 1.4), new(Residence, ConstraintRelation.AtMost, 1.6)]
        };
        var result = await Optimizer.RunAsync(Line(), request);
        Assert.NotNull(result.Best);
        Assert.InRange(result.Best.Objective.Mean, 1.4, 1.6);
        var fastest = result.Trials.Single(trial => trial.Values["ciclo"] == 1);
        Assert.Equal(TrialVerdict.Infeasible, fastest.Verdict);
        Assert.Single(fastest.Violations);
        Assert.Null(fastest.FromBest);

        var emptyRun = Line() with { Run = new RunSettings(0) };
        var empty = await Optimizer.RunAsync(emptyRun, request);
        Assert.Null(empty.Best);
        Assert.All(empty.Trials, trial =>
        {
            Assert.Equal(TrialVerdict.Infeasible, trial.Verdict);
            Assert.All(trial.Violations, violation => Assert.True(double.IsNaN(violation.Mean)));
        });
    }

    [Fact]
    public async Task Grid_search_can_approach_a_feasible_point_when_the_objective_deliberately_gets_worse()
    {
        var project = Line() with { Measures = [new ProjectMeasure("variacion", "parametro.dummy", MeasureGoal.Minimize)] };
        var measure = new ScenarioMeasure(ScenarioMeasureKind.Measure, "variacion");
        var request = new OptimizationRequest(measure, [new SweepRange("dummy", 5, 100, 1)], 20)
        {
            Constraints = [new(measure, ConstraintRelation.AtLeast, 8)]
        };

        var result = await Optimizer.RunAsync(project, request);

        Assert.Equal(8, result.Best?.Values["dummy"]);
        Assert.Contains(result.Trials, trial => trial.Objective.Mean < 8 && trial.Verdict == TrialVerdict.Infeasible);
    }

    private sealed class Immediate(Action<OptimizationProgress> report) : IProgress<OptimizationProgress>
    {
        public void Report(OptimizationProgress value) => report(value);
    }

    // Arrivals every 2 s; a machine with a constant cycle (parameter «ciclo», 3 s now) and «puestos» places.
    private static SimulationProject Line(Distribution? arrivals = null) => new("Línea", new NetworkDefinition(
        new SourceNodeDefinition("entrada", new SourceDefinition(0, arrivals ?? new ConstantDistribution(2), 100_000), RoutingDefinition.To("cola")),
        new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
        new ProcessorNodeDefinition("maquina", new ProcessorDefinition(arrivals is null ? new ConstantDistribution(3) : new ExponentialDistribution(2.4)),
            RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida"))
    {
        Globals = [new GlobalValue("dummy", 5)]
    }, new RunSettings(400) { Replications = 3 })
    {
        Parameters = arrivals is null
            ? [new ModelParameter("ciclo", "maquina", ModelParameterField.ProcessingTime), new ModelParameter("puestos", "maquina", ModelParameterField.MachineCapacity), ModelParameter.Free("dummy")]
            : [new ModelParameter("puestos", "maquina", ModelParameterField.MachineCapacity), ModelParameter.Free("dummy")]
    };
}
