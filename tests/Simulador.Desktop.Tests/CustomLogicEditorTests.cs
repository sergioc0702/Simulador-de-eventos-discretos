using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class CustomLogicEditorTests
{
    [Fact]
    public void AppliesLabelsAndTriggersTogetherAndCanUndo()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        var editor = vm.Inspector.CustomLogic;
        editor.AddLabelCommand.Execute(null);
        editor.Labels[0].Name = "contador";
        editor.Labels[0].InitialValue = "-2,5";
        editor.BeforeExit = "esta.contador = esta.contador + 1";
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        var machine = vm.Project.Network.Nodes.Single(node => node.Id == "maquina");
        Assert.Equal(-2.5, Assert.Single(machine.Labels).InitialValue);
        Assert.Equal(editor.BeforeExit, Assert.Single(machine.Triggers!.BeforeExit).Text);
        vm.UndoCommand.Execute(null);
        Assert.Empty(vm.Project.Network.Nodes.Single(node => node.Id == "maquina").Labels);
    }

    [Fact]
    public void ShowsTheLineAndColumnWhileAnActionIsEdited()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        var editor = vm.Inspector.CustomLogic;
        editor.Enter = "pieza.peso = 1\nesta.contador = )";
        Assert.Contains("Línea 2", editor.EnterError);
        Assert.Contains("Columna 17", editor.EnterError);
        vm.ApplyCommand.Execute(null);
        Assert.True(vm.IsError);
    }

    [Fact]
    public void OffersExpressionOnlyForProcessingAndKeepsItsText()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        Assert.DoesNotContain(vm.Inspector.Arrival.TypeOptions, option => option.Value == DistributionType.Expression);
        Assert.DoesNotContain(vm.Inspector.SetupTime.TypeOptions, option => option.Value == DistributionType.Expression);
        var time = vm.Inspector.Service;
        time.Type = time.TypeOptions.Single(option => option.Value == DistributionType.Expression);
        time.First = "si(tiempo < 4; 3; 2)";
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        var machine = (ProcessorNodeDefinition)vm.Project.Network.Nodes.Single(node => node.Id == "maquina");
        Assert.Equal(time.First, Assert.IsType<ExpressionDistribution>(machine.Processor.ProcessingTime).Text);
    }

    [Fact]
    public async Task ShowsActualValuesForTheSelectedElementWhilePaused()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("entrada"));
        var editor = vm.Inspector.CustomLogic;
        editor.AddLabelCommand.Execute(null);
        editor.Labels[0].Name = "contador";
        editor.Enter = "esta.contador = 7";
        vm.ApplyCommand.Execute(null);
        await vm.StepForCaptureAsync();

        Assert.True(vm.IsPaused);
        Assert.True(vm.HasPausedLabels);
        Assert.Equal(7, Assert.Single(vm.PausedLabels).Value);
        Assert.True(vm.SelectNode("salida"));
        Assert.False(vm.HasPausedLabels);
    }

    private static MainViewModel Create() => new(new Dialogs(), TestServices.Projects());

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
