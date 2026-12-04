using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class EditorHistoryCommandTests
{
    [Fact]
    public void UndoNewNodeClearsSelectionAndRedoRestoresIt()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        Assert.False(vm.UndoCommand.CanExecute(null));
        vm.AddNode(FlowNodeKind.Sink, new(20, 20));
        var id = vm.SelectedNodeId;
        Assert.Equal(5, vm.Project.Network.Nodes.Count);
        vm.UndoCommand.Execute(null);
        Assert.Null(vm.SelectedNodeId);
        Assert.False(vm.Inspector.HasNode);
        Assert.False(vm.HasUnsavedChanges);
        Assert.Equal(4, vm.Project.Network.Nodes.Count);
        vm.RedoCommand.Execute(null);
        Assert.Contains(vm.Project.Network.Nodes, node => node.Id == id);
        Assert.True(vm.HasUnsavedChanges);
    }

    [Fact]
    public void UndoCommitsAndReversesPendingPropertiesBeforeEarlierEdits()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        vm.SelectNode("maquina");
        vm.Inspector.ProcessingTime = "6";
        Assert.True(vm.UndoCommand.CanExecute(null));
        vm.UndoCommand.Execute(null);
        Assert.Equal("4", vm.Inspector.ProcessingTime);
        Assert.False(vm.HasUnsavedChanges);
        vm.RedoCommand.Execute(null);
        Assert.Equal("6", vm.Inspector.ProcessingTime);
        Assert.True(vm.HasUnsavedChanges);
    }

    [Fact]
    public void InvalidPendingPropertiesBlockHistoryWithoutLosingInput()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        vm.AddNode(FlowNodeKind.Sink, new(20, 20));
        vm.SelectNode("maquina");
        vm.Inspector.ProcessingTime = "error";
        vm.UndoCommand.Execute(null);
        Assert.Equal(5, vm.Project.Network.Nodes.Count);
        Assert.Equal("error", vm.Inspector.ProcessingTime);
        Assert.True(vm.IsError);
        Assert.False(vm.RedoCommand.CanExecute(null));
    }

    [Fact]
    public async Task HistoryClearsResultsAndRestoresProjectSettings()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        await vm.RunForCaptureAsync();
        vm.ProjectName = "Otra planta";
        vm.Horizon = "20";
        vm.Seed = "17";
        vm.ApplyProjectCommand.Execute(null);
        Assert.Equal(20, vm.Project.Run.Horizon);
        vm.UndoCommand.Execute(null);
        Assert.Equal("Línea de referencia", vm.ProjectName);
        Assert.Equal("40", vm.Horizon);
        Assert.Equal("42", vm.Seed);
        Assert.Null(vm.Results.Snapshot);
        Assert.False(vm.HasUnsavedChanges);
        vm.RedoCommand.Execute(null);
        Assert.Equal("Otra planta", vm.ProjectName);
        Assert.Equal("20", vm.Horizon);
        Assert.Equal("17", vm.Seed);
    }

    [Fact]
    public void PendingNewEditDropsRedoInsteadOfOverwritingTheEdit()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        vm.SelectNode("maquina");
        vm.Inspector.ProcessingTime = "6";
        vm.ApplyCommand.Execute(null);
        vm.UndoCommand.Execute(null);
        vm.Inspector.ProcessingTime = "8";
        vm.RedoCommand.Execute(null);
        Assert.Equal(8, ((ProcessorNodeDefinition)vm.Project.Network.Nodes[2]).Processor.ProcessingTime);
        Assert.False(vm.RedoCommand.CanExecute(null));
        vm.UndoCommand.Execute(null);
        Assert.Equal("4", vm.Inspector.ProcessingTime);
    }

    [Fact]
    public void InvalidSettingsDoNotCommitInspectorOrDiscardRedo()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        vm.SelectNode("maquina");
        vm.Inspector.ProcessingTime = "6";
        vm.ApplyCommand.Execute(null);
        vm.UndoCommand.Execute(null);
        var before = vm.Project;
        vm.Inspector.ProcessingTime = "8";
        vm.Horizon = "error";
        vm.RedoCommand.Execute(null);
        Assert.Same(before, vm.Project);
        Assert.True(vm.RedoCommand.CanExecute(null));
        Assert.Equal("8", vm.Inspector.ProcessingTime);
        Assert.Equal("error", vm.Horizon);
        Assert.True(vm.IsError);
    }

    [Fact]
    public async Task HistoryCommandsAreDisabledWhileRunning()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        vm.Horizon = "100000000";
        vm.ApplyProjectCommand.Execute(null);
        vm.SelectNode("entrada");
        vm.Inspector.Count = "100000000";
        vm.ApplyCommand.Execute(null);
        vm.MoveNode("entrada", new(10, 10));
        vm.UndoCommand.Execute(null);
        Assert.True(vm.RedoCommand.CanExecute(null));
        var running = vm.RunForCaptureAsync();
        try
        {
            Assert.True(vm.IsBusy);
            Assert.False(vm.UndoCommand.CanExecute(null));
            Assert.False(vm.RedoCommand.CanExecute(null));
            Assert.False(vm.CopyCommand.CanExecute(null));
            Assert.False(vm.PasteCommand.CanExecute(null));
            Assert.False(vm.SelectAllCommand.CanExecute(null));
            Assert.False(vm.SetSelectedNodes(["salida"]));
        }
        finally
        {
            vm.PauseCommand.Execute(null);
            await running;
        }
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public void HistoryCancelsConnectingAndKeepsExistingSelection()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        vm.SelectNode("maquina");
        vm.MoveNode("maquina", new(10, 10));
        vm.IsConnecting = true;
        vm.UndoCommand.Execute(null);
        Assert.False(vm.IsConnecting);
        Assert.Equal("maquina", vm.SelectedNodeId);
        Assert.True(vm.Inspector.IsProcessor);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
