using Simulador.Application.Execution;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class ModelScenarioEditingTests
{
    [Fact]
    public async Task TableSavesRunsAndUpdatesOneComparisonWithoutChangingTheBase()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        vm.ModelParameters.Name = "Ciclo";
        vm.ModelParameters.ExposeCommand.Execute(null);
        var table = vm.ModelVariants;
        table.Name = "Lenta";
        Assert.Single(table.Rows).Value = "16";
        table.SaveCommand.Execute(null);
        Assert.Equal("Lenta", table.Selected?.Name);
        var project = vm.Project;

        await vm.RunVariantAsync(null);
        Assert.Equal(4, vm.Results.Snapshot!.CompletedCount);
        await vm.RunVariantAsync(table.Selected);
        Assert.Equal(2, vm.Results.Snapshot!.CompletedCount);
        Assert.Same(project, vm.Project);
        Assert.Equal(4, vm.Project.GetParameterValue("Ciclo"));

        Assert.Single(table.Rows).Value = "8";
        table.SaveCommand.Execute(null);
        await vm.RunVariantAsync(table.Selected);
        Assert.Equal(4, vm.Results.Snapshot!.CompletedCount);
        Assert.Equal(2, vm.Scenarios.List.Count);
    }

    [Fact]
    public async Task VariantResultsPreserveManualResultsAndBaseCanBeRunLast()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        vm.ModelParameters.Name = "Ciclo";
        vm.ModelParameters.ExposeCommand.Execute(null);
        var manual = (await new ProjectRunner().RunAsync(vm.Project)).Experiment!;
        vm.Scenarios.NewName = "Lenta";
        Assert.Null(vm.Scenarios.Save(manual));
        var table = vm.ModelVariants;
        table.Name = "Lenta";
        Assert.Single(table.Rows).Value = "16";
        table.SaveCommand.Execute(null);

        await vm.RunVariantAsync(table.Selected);
        await vm.RunVariantAsync(null);

        Assert.Same(manual, vm.Scenarios.List[0].Experiment);
        Assert.Equal(3, vm.Scenarios.List.Count);
        Assert.Equal("Modelo base", vm.Scenarios.List[vm.Scenarios.BaseIndex].Name);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Discard;
    }
}
