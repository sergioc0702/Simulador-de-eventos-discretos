using Simulador.Application;
using Simulador.Application.Analysis;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

/// <summary>The reference line: arrivals at 0, 10, 20 and 30 s, a 4 s machine, horizon 40 s.</summary>
public sealed class MeasuresAndOptimizerTests
{
    private static MainViewModel Create() => new(new Dialogs(), TestServices.Projects());

    [Fact]
    public async Task Milestones_and_measures_are_saved_as_one_step_each_and_reach_the_results()
    {
        var vm = Create();
        var panel = vm.Observations;
        Assert.Contains("cola", panel.NodeIds);
        Assert.Contains("salida", panel.NodeIds);

        panel.AddMilestoneCommand.Execute(null);
        var milestone = Assert.Single(panel.Milestones);
        (milestone.Name, milestone.From, milestone.To) = ("proceso", "cola", "salida");
        Assert.True(panel.HasMilestoneDraft);
        panel.SaveMilestonesCommand.Execute(null);
        Assert.Equal("", panel.MilestonesError);
        Assert.False(panel.HasMilestoneDraft);
        Assert.Equal(new MilestoneDefinition("proceso", "cola", "salida"), Assert.Single(vm.Project.Network.Milestones));

        panel.AddMeasureCommand.Execute(null);
        var measure = Assert.Single(panel.Measures);
        (measure.Name, measure.Expression, measure.Goal) = ("ciclo", "hito(proceso) * 2", "Minimizar");
        panel.SaveMeasuresCommand.Execute(null);
        Assert.Equal("", panel.MeasuresError);
        Assert.Equal(new ProjectMeasure("ciclo", "hito(proceso) * 2", MeasureGoal.Minimize), Assert.Single(vm.Project.Measures));

        await vm.RunForCaptureAsync();
        Assert.True(vm.Results.HasMeasures);
        Assert.Equal(["ciclo", "proceso"], vm.Results.MeasureRows.Select(row => row.Name));
        var (ownMeasure, reached) = (vm.Results.MeasureRows[0], vm.Results.MeasureRows[1]);
        Assert.Equal(("Medida", "Menos es mejor"), (ownMeasure.Kind, ownMeasure.Goal));
        Assert.StartsWith("8", ownMeasure.Value);
        Assert.Equal("Hito", reached.Kind);
        Assert.StartsWith("4", reached.Value);
        Assert.StartsWith("4", reached.Reached);

        vm.SaveScenarioCommand.Execute(null);
        Assert.Equal(new ScenarioMeasure(ScenarioMeasureKind.Measure, "ciclo") { Goal = MeasureGoal.Minimize }, vm.Scenarios.ElementOptions[0]);
        Assert.Contains(vm.Scenarios.ChartOptions, option => option.Label == "Hito · proceso");
        Assert.Equal("Utilización · maquina", vm.Scenarios.ElementHeader);

        vm.UndoCommand.Execute(null);
        Assert.Empty(vm.Project.Measures);
        Assert.Empty(panel.Measures);
        Assert.Single(panel.Milestones);
    }

    [Fact]
    public void A_wrong_measure_keeps_the_draft_and_a_used_milestone_stays()
    {
        var vm = Create();
        var panel = vm.Observations;
        panel.AddMilestoneCommand.Execute(null);
        panel.Milestones[0].Name = "proceso";
        panel.SaveMilestonesCommand.Execute(null);

        panel.AddMeasureCommand.Execute(null);
        panel.Measures[0].Expression = "pieza.tipo";
        panel.SaveMeasuresCommand.Execute(null);
        Assert.NotEqual("", panel.MeasuresError);
        Assert.Empty(vm.Project.Measures);
        Assert.True(panel.HasMeasureDraft);

        panel.Measures[0].Expression = "hito(proceso)";
        panel.SaveMeasuresCommand.Execute(null);
        Assert.Single(vm.Project.Measures);

        panel.Milestones[0].RemoveCommand.Execute(null);
        panel.SaveMilestonesCommand.Execute(null);
        Assert.Contains("se usa en la medida", panel.MilestonesError);
        Assert.Single(vm.Project.Network.Milestones);
        panel.DiscardMilestonesCommand.Execute(null);
        Assert.Single(panel.Milestones);
        Assert.False(panel.HasMilestoneDraft);
    }

    [Fact]
    public void The_sweep_combines_up_to_three_parameters()
    {
        var vm = WithCycle();
        vm.ModelParameters.FreeName = "factor";
        vm.ModelParameters.FreeValue = "1";
        vm.ModelParameters.AddFreeCommand.Execute(null);
        var table = vm.ModelVariants;
        (table.SweepParameter, table.SweepFrom, table.SweepTo, table.SweepStep) = ("Ciclo", "2", "3", "1");
        table.AddAxisCommand.Execute(null);
        var axis = Assert.Single(table.ExtraAxes);
        Assert.Equal("factor", axis.Parameter);
        Assert.False(table.AddAxisCommand.CanExecute(null));
        (axis.From, axis.To, axis.Step) = ("1", "2", "1");
        table.GenerateCommand.Execute(null);
        Assert.Equal("", table.SweepError);
        Assert.Equal(["Ciclo = 2; factor = 1", "Ciclo = 2; factor = 2", "Ciclo = 3; factor = 1", "Ciclo = 3; factor = 2"],
            vm.Project.Variants.Select(variant => variant.Name));

        axis.Step = "x";
        table.GenerateCommand.Execute(null);
        Assert.Contains("Paso del parámetro 2", table.SweepError);
        axis.RemoveCommand.Execute(null);
        Assert.Empty(table.ExtraAxes);
    }

    [Fact]
    public async Task The_optimizer_tries_the_grid_and_keeps_the_best_in_scenarios()
    {
        var vm = WithCycle();
        vm.Replications = "3";
        vm.ApplyProjectCommand.Execute(null);
        var table = vm.ModelVariants;
        Assert.Equal(ScenarioMeasure.Plant, table.Objectives);
        table.Objective = table.Objectives.Single(measure => measure.Kind == ScenarioMeasureKind.TimeInSystem);
        (table.SweepParameter, table.SweepFrom, table.SweepTo, table.SweepStep) = ("Ciclo", "1", "4", "1");
        await table.OptimizeAsync();

        Assert.Equal("", table.OptimizeError);
        Assert.True(vm.IsBuildMode);
        Assert.Equal(["Ciclo = 1", "Ciclo = 2", "Ciclo = 3", "Ciclo = 4"], table.OptimizationRows.Select(row => row.Name));
        Assert.Equal(("La mejor", true), (table.OptimizationRows[0].Verdict, table.OptimizationRows[0].IsSelected));
        Assert.All(table.OptimizationRows.Skip(1), row => Assert.Equal(("Peor", false), (row.Verdict, row.IsSelected)));
        Assert.Contains("La mejor: «Ciclo = 1»", table.OptimizationSummary);
        Assert.Equal("Ciclo = 1", Assert.Single(vm.Scenarios.List).Name);
        Assert.Equal(4, vm.Project.GetParameterValue("Ciclo"));
        Assert.Empty(vm.Project.Variants);
    }

    [Fact]
    public async Task A_measure_with_a_goal_is_the_first_objective_and_bad_requests_are_explained()
    {
        var vm = WithCycle();
        vm.Observations.AddMeasureCommand.Execute(null);
        vm.Observations.SaveMeasuresCommand.Execute(null);
        var table = vm.ModelVariants;
        Assert.Equal(new ScenarioMeasure(ScenarioMeasureKind.Measure, "medida1") { Goal = MeasureGoal.Maximize }, table.Objective);

        (table.SweepParameter, table.SweepFrom, table.SweepTo, table.SweepStep) = ("Ciclo", "1", "4", "1");
        table.Budget = "muchas";
        await table.OptimizeAsync();
        Assert.Contains("Presupuesto", table.OptimizeError);
        table.Budget = "0";
        await table.OptimizeAsync();
        Assert.Contains("presupuesto", table.OptimizeError);
        Assert.False(table.HasOptimization);
        Assert.Empty(vm.Scenarios.List);
    }

    [Fact]
    public async Task Adaptive_optimization_uses_bounds_without_a_step_and_shows_infeasible_results()
    {
        var vm = WithCycle();
        var table = vm.ModelVariants;
        (table.SweepFrom, table.SweepTo, table.SweepStep) = ("1", "4", "");
        table.SearchMethod = table.SearchMethods[1];
        table.Objective = table.Objectives.Single(measure => measure.Kind == ScenarioMeasureKind.TimeInSystem);
        table.AddConstraintCommand.Execute(null);
        var row = Assert.Single(table.Constraints);
        row.Measure = table.Objective;
        row.Relation = table.ConstraintRelations[0];
        row.Limit = "2,5";

        await table.OptimizeAsync();

        Assert.Equal("", table.OptimizeError);
        Assert.Contains("sin rejilla", table.OptimizationSummary);
        Assert.Contains(table.OptimizationRows, trial => trial.Verdict == "Fuera de límites" && !trial.IsSelected
            && trial.Violations.Contains("Permanencia media"));
        Assert.Contains(table.OptimizationRows, trial => trial.IsSelected);
    }

    private static MainViewModel WithCycle()
    {
        var vm = Create();
        vm.ModelParameters.Name = "Ciclo";
        vm.ModelParameters.ExposeCommand.Execute(null);
        return vm;
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Discard;
    }
}
