using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class EditingResultsTests
{
    [Fact]
    public async Task EditingRunSettingsClearsPreviousResults()
    {
        var vm = new MainViewModel(new Dialogs());
        await vm.RunForCaptureAsync();
        Assert.NotNull(vm.Result);
        vm.Horizon = "20";
        Assert.Null(vm.Result);
        Assert.Empty(vm.Rows);
    }

    [Fact]
    public async Task PendingInspectorEditClearsPreviousResultsAndAppliesOnSelection()
    {
        var vm = new MainViewModel(new Dialogs());
        await vm.RunForCaptureAsync();
        vm.SelectNode("maquina");
        vm.Inspector.ProcessingTime = "6";
        Assert.Null(vm.Result);
        Assert.True(vm.SelectNode("salida"));
        await vm.RunForCaptureAsync();
        Assert.Equal(6, vm.Result!.Statistics.MeanCompletedTimeInSystem);
    }

    [Fact]
    public void InvalidInspectorEditPreservesSelectionAndModel()
    {
        var vm = new MainViewModel(new Dialogs());
        vm.SelectNode("maquina");
        var before = vm.Project;
        vm.Inspector.ProcessingTime = "incorrecto";
        Assert.False(vm.SelectNode("salida"));
        Assert.Equal("maquina", vm.SelectedNodeId);
        Assert.Same(before, vm.Project);
        Assert.True(vm.IsError);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
