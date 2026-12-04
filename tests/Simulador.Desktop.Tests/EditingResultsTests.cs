using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class EditingResultsTests
{
    [Fact]
    public async Task EditingRunSettingsClearsPreviousResults()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        await vm.RunForCaptureAsync();
        Assert.NotNull(vm.Results.Snapshot);
        vm.Horizon = "20";
        Assert.Null(vm.Results.Snapshot);
        Assert.Empty(vm.Results.Rows);
    }

    [Fact]
    public async Task PendingInspectorEditClearsPreviousResultsAndAppliesOnSelection()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        await vm.RunForCaptureAsync();
        vm.SelectNode("maquina");
        vm.Inspector.ProcessingTime = "6";
        Assert.Null(vm.Results.Snapshot);
        Assert.True(vm.SelectNode("salida"));
        await vm.RunForCaptureAsync();
        Assert.Equal(6, vm.Results.Snapshot!.Statistics.MeanCompletedTimeInSystem);
    }

    [Fact]
    public void InvalidInspectorEditPreservesSelectionAndModel()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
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
