using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class ModelParameterEditingTests
{
    [Fact]
    public void ParameterEditorAppliesDecimalValuesAndFollowsInspectorAndHistory()
    {
        var main = new MainViewModel(new Dialogs(), TestServices.Projects());
        main.SelectNode("maquina");
        var parameters = main.ModelParameters;
        parameters.Name = "Ciclo";
        parameters.Target = parameters.AvailableTargets.Single(target => target.Field == Simulador.Application.ModelParameterField.ProcessingTime);
        parameters.ExposeCommand.Execute(null);
        Assert.Equal("Ciclo", parameters.Selected?.Name);

        parameters.Selected!.DraftValue = "6,5";
        parameters.Selected.ApplyCommand.Execute(null);
        Assert.Equal(6.5, main.Project.GetParameterValue("Ciclo"));
        Assert.Equal("6.5", main.Inspector.ProcessingTime);

        main.Inspector.ProcessingTime = "10";
        main.ApplyCommand.Execute(null);
        Assert.Equal("10", parameters.Selected!.DraftValue);

        main.UndoCommand.Execute(null);
        Assert.Equal("6.5", parameters.Selected!.DraftValue);
        Assert.False(main.IsError);

        parameters.RemoveCommand.Execute(null);
        Assert.Empty(parameters.Items);
        Assert.Equal(new ConstantDistribution(6.5),
            Assert.IsType<ProcessorNodeDefinition>(main.Project.Network.Nodes[2]).Processor.ProcessingTime);
    }

    [Fact]
    public void TableShowsUnitsKeepsInvalidEditsLocalAndLocatesTheBoundElement()
    {
        var main = new MainViewModel(new Dialogs(), TestServices.Projects());
        var parameters = main.ModelParameters;
        parameters.Name = "Ciclo";
        Assert.Contains("4", parameters.TargetPreview);
        parameters.ExposeCommand.Execute(null);
        var row = Assert.Single(parameters.Items);
        Assert.Equal("s/pieza", row.Unit);

        row.DraftValue = "-1";
        row.ApplyCommand.Execute(null);
        Assert.NotEmpty(row.Error);
        Assert.Equal(4, main.Project.GetParameterValue("Ciclo"));

        string? located = null;
        main.ParameterFocusRequested += nodeId => located = nodeId;
        row.LocateCommand.Execute(null);
        Assert.Equal("maquina", located);
        Assert.Equal("maquina", main.SelectedNodeId);
    }

    [Fact]
    public void TableDetailsRetainVariantValuesAndWarnBeforeRemovingTheBinding()
    {
        var main = new MainViewModel(new Dialogs(), TestServices.Projects());
        var parameters = main.ModelParameters;
        parameters.Name = "Ciclo";
        parameters.ExposeCommand.Execute(null);
        main.ModelVariants.Name = "Lenta";
        Assert.Single(main.ModelVariants.Rows).Value = "16";
        main.ModelVariants.SaveCommand.Execute(null);
        Assert.Contains("Lenta", parameters.RemovalImpact);

        parameters.EditName = "Ciclo de empaque";
        parameters.EditGroup = "Empaque";
        parameters.SaveDetailsCommand.Execute(null);
        Assert.Equal("Ciclo de empaque", parameters.Selected?.Name);
        Assert.Equal("Empaque", parameters.Selected?.Group);
        Assert.Equal(16, main.Project.Variants[0].Values["Ciclo de empaque"]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ParameterRowDistinguishesItsErrorsFromInspectorErrors(bool invalidInspector)
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        vm.SelectNode("maquina");
        vm.ModelParameters.Name = "Ciclo";
        vm.ModelParameters.ExposeCommand.Execute(null);
        if (invalidInspector) vm.Inspector.MachineCapacity = "abc";
        var row = Assert.Single(vm.ModelParameters.Items);
        row.DraftValue = invalidInspector ? "12" : "-1";
        row.ApplyCommand.Execute(null);
        if (invalidInspector) Assert.Empty(row.Error);
        else Assert.Contains("mayor o igual a cero", row.Error);
        Assert.True(vm.IsError);
        Assert.Equal(4, vm.Project.GetParameterValue("Ciclo"));
    }

    [Fact]
    public void FreeValuesAreAddedWithTheirReadingAndAcceptNegativeValues()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        var parameters = vm.ModelParameters;
        Assert.Contains(parameters.AvailableTargets, target => target.Field == Simulador.Application.ModelParameterField.MachineCapacity);
        parameters.FreeName = "costo";
        parameters.FreeValue = "-2,5";
        parameters.AddFreeCommand.Execute(null);
        var row = Assert.Single(parameters.Items);
        Assert.Equal("parametro.costo", row.Target.Link);
        Assert.False(row.LocateCommand.CanExecute(null));
        Assert.Equal(-2.5, vm.Project.GetParameterValue("costo"));

        row.DraftValue = "-4";
        row.ApplyCommand.Execute(null);
        Assert.Equal(-4, vm.Project.GetParameterValue("costo"));

        parameters.FreeName = "mal nombre";
        parameters.AddFreeCommand.Execute(null);
        Assert.NotEmpty(parameters.FreeError);
        Assert.Single(parameters.Items);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Discard;
    }
}
