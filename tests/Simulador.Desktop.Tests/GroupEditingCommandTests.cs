using Simulador.Application;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class GroupEditingCommandTests
{
    [Fact]
    public void ToggleSelectionShowsGroupAndDoesNotModifyTheDocument()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        vm.SelectNode("entrada");
        vm.SelectNode("maquina", toggle: true);
        Assert.Equal(2, vm.SelectedNodeIds.Count);
        Assert.False(vm.Inspector.HasNode);
        Assert.False(vm.HasUnsavedChanges);
        vm.SelectNode("entrada", toggle: true);
        Assert.Equal("maquina", vm.SelectedNodeId);
        Assert.True(vm.Inspector.IsProcessor);
    }

    [Fact]
    public async Task SelectAllCopyAndPasteProduceAWorkingIndependentLine()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        Assert.False(vm.PasteCommand.CanExecute(null));
        vm.SelectAllCommand.Execute(null);
        vm.CopyCommand.Execute(null);
        Assert.False(vm.HasUnsavedChanges);
        vm.PasteCommand.Execute(null);
        Assert.Equal(8, vm.Project.Network.Nodes.Count);
        Assert.Equal(4, vm.SelectedNodeIds.Count);
        Assert.All(vm.SelectedNodeIds, id => Assert.Contains("copia", id));
        await vm.RunForCaptureAsync();
        Assert.Equal(8, vm.Results.Snapshot!.CompletedCount);
        vm.UndoCommand.Execute(null);
        Assert.Equal(4, vm.Project.Network.Nodes.Count);
        Assert.Empty(vm.SelectedNodeIds);
        Assert.False(vm.HasUnsavedChanges);
        vm.RedoCommand.Execute(null);
        Assert.Equal(8, vm.Project.Network.Nodes.Count);
    }

    [Fact]
    public void GroupDeleteAndMoveAreEachOneUndoStep()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        vm.SetSelectedNodes(["cola", "maquina"]);
        var before = vm.Project;
        vm.MoveNodes(new Dictionary<string, NodePosition> { ["cola"] = new(10, 50), ["maquina"] = new(200, 50) });
        vm.DeleteCommand.Execute(null);
        Assert.Equal(2, vm.Project.Network.Nodes.Count);
        vm.UndoCommand.Execute(null);
        Assert.Equal(4, vm.Project.Network.Nodes.Count);
        Assert.Equal(new NodePosition(10, 50), vm.Project.Layout!.Positions["cola"]);
        vm.UndoCommand.Execute(null);
        Assert.Equal(before.Layout!.Positions, vm.Project.Layout!.Positions);
    }

    [Fact]
    public void InvalidPropertiesKeepSelectionAndExistingClipboard()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        vm.SelectNode("salida");
        vm.CopyCommand.Execute(null);
        vm.SelectNode("maquina");
        vm.Inspector.ProcessingTime = "invalid";
        Assert.False(vm.SetSelectedNodes(["cola", "maquina"]));
        vm.CopyCommand.Execute(null);
        vm.PasteCommand.Execute(null);
        Assert.Equal(4, vm.Project.Network.Nodes.Count);
        Assert.Equal("maquina", vm.SelectedNodeId);
        vm.Inspector.ProcessingTime = "4";
        vm.PasteCommand.Execute(null);
        Assert.Single(vm.SelectedNodeIds);
        Assert.IsType<Simulador.Model.SinkNodeDefinition>(vm.Project.Network.Nodes[^1]);
    }

    [Fact]
    public async Task ClipboardSurvivesNewProjectAndSelectionIsReset()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        vm.SelectAllCommand.Execute(null);
        vm.CopyCommand.Execute(null);
        vm.NewCommand.Execute(null);
        Assert.Empty(vm.Project.Network.Nodes);
        Assert.Empty(vm.SelectedNodeIds);
        vm.PasteCommand.Execute(null);
        Assert.Equal(4, vm.Project.Network.Nodes.Count);
        await vm.RunForCaptureAsync();
        Assert.Equal(4, vm.Results.Snapshot!.CompletedCount);
    }

    [Fact]
    public void PreservingSelectionOnDragDoesNotCollapseTheGroup()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        vm.SetSelectedNodes(["cola", "maquina"]);
        Assert.True(vm.SelectNode("cola", preserveExisting: true));
        Assert.Equal(2, vm.SelectedNodeIds.Count);
        Assert.True(vm.SelectNode("salida", preserveExisting: true));
        Assert.Single(vm.SelectedNodeIds);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Discard;
    }
}
