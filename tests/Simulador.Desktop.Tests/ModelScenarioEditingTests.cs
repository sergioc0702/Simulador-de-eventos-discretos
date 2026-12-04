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

    [Theory]
    [InlineData("Lenta", "Lenta 16")]
    [InlineData("lenta", "Lenta")]
    public async Task RenamingAVariantRenamesItsComparisonRow(string oldName, string newName)
    {
        var vm = WithVariant(oldName);
        await vm.RunVariantAsync(vm.ModelVariants.Selected);
        vm.ModelVariants.Name = newName;
        vm.ModelVariants.SaveCommand.Execute(null);
        Assert.Equal(newName, Assert.Single(vm.Scenarios.List).Name);
        await vm.RunVariantAsync(vm.ModelVariants.Selected);
        var result = Assert.Single(vm.Scenarios.List);
        Assert.Equal(newName, result.Name);
        Assert.Equal(newName, result.ModelVariantName);
    }

    [Fact]
    public async Task RemovingAVariantKeepsItsResultAsAPlainScenario()
    {
        var vm = WithVariant("Lenta");
        await vm.RunVariantAsync(vm.ModelVariants.Selected);
        vm.ModelVariants.RemoveCommand.Execute(null);
        Assert.Null(Assert.Single(vm.Scenarios.List).ModelVariantName);
        vm.ModelVariants.Name = "Lenta";
        vm.ModelVariants.SaveCommand.Execute(null);
        await vm.RunVariantAsync(vm.ModelVariants.Selected);
        Assert.Equal(2, vm.Scenarios.List.Count);
        Assert.Equal("Lenta · variante", vm.Scenarios.List[1].Name);
    }

    [Fact]
    public async Task RerunningTheBaseKeepsTheChosenReference()
    {
        var vm = WithVariant("Lenta");
        await vm.RunVariantAsync(null);
        await vm.RunVariantAsync(vm.ModelVariants.Selected);
        vm.Scenarios.BaseIndex = 1;
        await vm.RunVariantAsync(null);
        Assert.Equal(1, vm.Scenarios.BaseIndex);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void VariantDraftSurvivesParameterRename(bool existing)
    {
        var vm = WithVariant("Lenta");
        var table = vm.ModelVariants;
        if (!existing)
        {
            table.NewCommand.Execute(null);
            table.Name = "Otra";
        }
        Assert.Single(table.Rows).Value = "20";
        vm.ModelParameters.EditName = "Tiempo ciclo";
        vm.ModelParameters.SaveDetailsCommand.Execute(null);
        var row = Assert.Single(table.Rows);
        Assert.Equal("Tiempo ciclo", row.Name);
        Assert.Equal("20", row.Value);
        Assert.True(table.HasDraft);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RunAllRecordsEveryVariantAndUpdatesExistingRows(bool repeat)
    {
        var vm = WithVariant("Lenta");
        vm.ModelVariants.NewCommand.Execute(null);
        vm.ModelVariants.Name = "Rápida";
        Assert.Single(vm.ModelVariants.Rows).Value = "2";
        vm.ModelVariants.SaveCommand.Execute(null);
        var opened = 0;
        vm.ScenariosRequested += () => opened++;
        await vm.RunAllVariantsAsync();
        if (repeat) await vm.RunAllVariantsAsync();
        Assert.Equal(["Modelo base", "Lenta", "Rápida"], vm.Scenarios.List.Select(item => item.Name));
        Assert.Equal(EditorMode.Analyze, vm.Mode);
        Assert.Equal(repeat ? 2 : 1, opened);
    }

    [Fact]
    public async Task RunAllWithoutVariantsRunsOnlyTheBase()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        await vm.RunAllVariantsAsync();
        Assert.Equal("Modelo base", Assert.Single(vm.Scenarios.List).Name);
    }

    [Fact]
    public async Task RunAllRefusesWhenTheComparisonWouldOverflow()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        vm.ModelParameters.Name = "Ciclo";
        vm.ModelParameters.ExposeCommand.Execute(null);
        vm.EditProjectFromPanel(editor => editor.GenerateSweep("Ciclo", 1, 20, 1), "Barrido creado.");
        vm.EditProjectFromPanel(editor => editor.GenerateSweep("Ciclo", 21, 30, 1), "Barrido creado.");
        await vm.RunAllVariantsAsync();
        Assert.Empty(vm.Scenarios.List);
        Assert.Contains("filas nuevas", vm.Status);
    }

    [Theory]
    [InlineData("2", "4", "1", "Ciclo = 2", 3)]
    [InlineData("0,5", "1", "0,5", "Ciclo = 0.5", 2)]
    [InlineData("2", "4", "abc", null, 0)]
    [InlineData("", "4", "1", null, 0)]
    public void GenerateSweepFromThePanel(string from, string to, string step, string? firstName, int expected)
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        vm.ModelParameters.Name = "Ciclo";
        vm.ModelParameters.ExposeCommand.Execute(null);
        var table = vm.ModelVariants;
        table.SweepParameter = "Ciclo";
        table.SweepFrom = from;
        table.SweepTo = to;
        table.SweepStep = step;
        table.GenerateCommand.Execute(null);
        Assert.Equal(expected, vm.Project.Variants.Count);
        Assert.Equal(firstName, table.Selected?.Name);
        Assert.Equal(expected > 0, table.SweepError.Length == 0);
    }

    private static MainViewModel WithVariant(string name)
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        vm.ModelParameters.Name = "Ciclo";
        vm.ModelParameters.ExposeCommand.Execute(null);
        vm.ModelVariants.Name = name;
        Assert.Single(vm.ModelVariants.Rows).Value = "16";
        vm.ModelVariants.SaveCommand.Execute(null);
        return vm;
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Discard;
    }
}
