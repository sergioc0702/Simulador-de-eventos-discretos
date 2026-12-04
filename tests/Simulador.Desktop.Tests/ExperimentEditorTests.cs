using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class ExperimentEditorTests
{
    private static MainViewModel Create() => new(new Dialogs(), TestServices.Projects());

    [Fact]
    public void Warm_up_and_replications_are_project_settings()
    {
        var vm = Create();
        Assert.Equal(("0", "1"), (vm.WarmUp, vm.Replications));
        vm.WarmUp = "12,5";
        Assert.True(vm.HasUnsavedChanges);
        vm.Replications = "8";
        vm.ApplyProjectCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal((12.5, 8), (vm.Project.Run.WarmUp, vm.Project.Run.Replications));
        Assert.Equal(("12.5", "8"), (vm.WarmUp, vm.Replications));
        vm.UndoCommand.Execute(null);
        Assert.Equal((0d, 1), (vm.Project.Run.WarmUp, vm.Project.Run.Replications));
        Assert.Equal(("0", "1"), (vm.WarmUp, vm.Replications));
    }

    [Theory]
    [InlineData("-1", "1", "Calentamiento")]
    [InlineData("40", "1", "Calentamiento")]
    [InlineData("x", "1", "Calentamiento")]
    [InlineData("0", "0", "Réplicas")]
    [InlineData("0", "1001", "Réplicas")]
    [InlineData("0", "2,5", "Réplicas")]
    public void Invalid_settings_are_explained_in_spanish(string warmUp, string replications, string expected)
    {
        var vm = Create();
        vm.WarmUp = warmUp;
        vm.Replications = replications;
        var before = vm.Project;
        vm.ApplyProjectCommand.Execute(null);
        Assert.Same(before, vm.Project);
        Assert.True(vm.IsError);
        Assert.Contains(expected, vm.Status);
    }

    [Fact]
    public async Task Results_cover_only_the_measured_period()
    {
        // Reference line: arrivals every 10 s, processing 4 s, horizon 40. Measured from 12: departures 14, 24, 34.
        var vm = Create();
        vm.WarmUp = "12";
        await vm.RunForCaptureAsync();
        Assert.True(vm.Results.IsExperiment);
        Assert.Equal("3", vm.Results.OutputsText);
        Assert.Equal(ResultsViewModel.Number(10 / 28d), vm.Results.WipText);
        Assert.Equal("4 s", vm.Results.ResidenceText);
        Assert.Contains("12", vm.Results.TimeText);
        Assert.Equal("En el sistema (medio)", vm.Results.WipLabel);
        var machine = vm.Results.Rows.Single(row => row.Element == "maquina");
        Assert.Equal((10 / 28d).ToString("P1"), machine.Utilization);
        Assert.Equal("3", machine.Outputs);
        Assert.Single(vm.Results.ReplicationRows);
    }

    [Fact]
    public async Task Replications_show_mean_and_interval_and_one_row_each()
    {
        var vm = Create();
        vm.SelectNode("maquina");
        vm.Inspector.Service.Type = vm.Inspector.Service.TypeOptions.Single(option => option.Label == "Exponencial");
        vm.Inspector.Service.First = "4";
        vm.ApplyCommand.Execute(null);
        vm.Horizon = "4000";
        vm.Replications = "5";
        vm.SelectNode("entrada");
        vm.Inspector.Count = "1000";
        vm.ApplyCommand.Execute(null);
        await vm.RunForCaptureAsync();
        Assert.False(vm.IsError, vm.Status);
        Assert.Contains("5 réplicas", vm.Results.TimeText);
        Assert.Contains(" ± ", vm.Results.ResidenceText);
        Assert.Contains(" ± ", vm.Results.Rows.Single(row => row.Element == "maquina").Utilization);
        Assert.Equal(["1", "2", "3", "4", "5"], vm.Results.ReplicationRows.Select(row => row.Number));
        Assert.Equal(["42", "43", "44", "45", "46"], vm.Results.ReplicationRows.Select(row => row.Seed));
        Assert.Contains(" ± ", Assert.Single(vm.Results.TypeRows).MeanTimeInSystem);
    }

    [Fact]
    public async Task A_plain_run_keeps_the_usual_presentation()
    {
        var vm = Create();
        await vm.RunForCaptureAsync();
        Assert.False(vm.Results.IsExperiment);
        Assert.Equal("4", vm.Results.OutputsText);
        Assert.Equal("En el sistema", vm.Results.WipLabel);
        Assert.Equal("Tiempo simulado: 40 s", vm.Results.TimeText);
        Assert.DoesNotContain("±", vm.Results.ResidenceText);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}

public sealed class EstimateFormatTests
{
    [Theory]
    [InlineData(1793.9, 30.694, false, "1.794 ± 31")]
    [InlineData(3.8574, 0.60612, false, "3,86 ± 0,61")]
    [InlineData(38.623, 5.8796, false, "38,6 ± 5,9")]
    [InlineData(0.79085, 0.021932, true, "79,1 % ± 2,2 %")]
    [InlineData(4, double.NaN, false, "4")]
    [InlineData(2, 0, false, "2 ± 0")]
    public void Half_width_has_two_significant_digits(double mean, double half, bool percent, string expected)
    {
        // A fixed Spanish-style format, independent of the machine's culture.
        var culture = System.Globalization.CultureInfo.CurrentCulture;
        var spanish = (System.Globalization.CultureInfo)System.Globalization.CultureInfo.InvariantCulture.Clone();
        spanish.NumberFormat.NumberDecimalSeparator = spanish.NumberFormat.PercentDecimalSeparator = ",";
        spanish.NumberFormat.NumberGroupSeparator = spanish.NumberFormat.PercentGroupSeparator = ".";
        spanish.NumberFormat.PercentPositivePattern = 0; // "n %"
        System.Globalization.CultureInfo.CurrentCulture = spanish;
        try
        {
            var text = Simulador.Desktop.ViewModels.ResultsViewModel.Format(
                new Simulador.Application.Execution.Estimate(mean, half, 5), percent, "");
            Assert.Equal(expected, text);
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = culture; }
    }
}
