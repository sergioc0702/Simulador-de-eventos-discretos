using Simulador.Application;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class StorageEditorTests
{
    private static MainViewModel Create() => new(new Dialogs(), TestServices.Projects());

    [Fact]
    public void A_rack_is_added_with_bays_levels_and_a_minimum_stay()
    {
        var vm = Create();
        vm.AddNode(FlowNodeKind.Storage, new NodePosition(20, 20));
        var rack = vm.SelectedNodeId!;
        Assert.StartsWith("almacen", rack);
        Assert.True(vm.Inspector.IsStorage);
        Assert.True(vm.Inspector.HasRouting);
        Assert.Equal("Almacén", vm.Inspector.Role);
        Assert.Equal(("4", "3", false), (vm.Inspector.StorageBays, vm.Inspector.StorageLevels, vm.Inspector.HasMinimumStay));
        Assert.Equal("Caben 12 piezas · ocupa 4 × 1,2 m", vm.Inspector.StorageSummary);

        vm.Inspector.StorageBays = "5";
        vm.Inspector.StorageLevels = "2";
        Assert.Equal("Caben 10 piezas · ocupa 5 × 1,2 m", vm.Inspector.StorageSummary);
        vm.Inspector.HasMinimumStay = true;
        vm.Inspector.MinimumStay.First = "30";
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal(new StorageDefinition(5, 2, new ConstantDistribution(30)),
            vm.Project.Network.Nodes.OfType<StorageNodeDefinition>().Single().Storage);

        Assert.True(vm.SelectNode(rack));
        Assert.Equal(("5", "2", true, "30"), (vm.Inspector.StorageBays, vm.Inspector.StorageLevels, vm.Inspector.HasMinimumStay, vm.Inspector.MinimumStay.First));
        vm.Inspector.StorageBays = "0";
        Assert.Equal("", vm.Inspector.StorageSummary);
        vm.ApplyCommand.Execute(null);
        Assert.True(vm.IsError);
        Assert.Contains("Bahías", vm.Status);
    }

    [Fact]
    public void Picking_is_applied_with_the_rack_and_participates_in_undo()
    {
        var vm = Create();
        vm.AddNode(FlowNodeKind.Storage, new(20, 20));
        vm.Inspector.StorageByOrder = true;
        var plan = new StoragePickPlan([new("Turno 1", 12.5, 2, 8)]);
        vm.Inspector.SetStoragePickPlan(plan);
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal(plan, vm.Project.Network.Nodes.OfType<StorageNodeDefinition>().Single().Storage.Picking);
        vm.UndoCommand.Execute(null);
        Assert.Null(vm.Project.Network.Nodes.OfType<StorageNodeDefinition>().Single().Storage.Picking);
        vm.RedoCommand.Execute(null);
        Assert.Equal(plan, vm.Project.Network.Nodes.OfType<StorageNodeDefinition>().Single().Storage.Picking);
    }

    [Fact]
    public void Vehicles_carry_several_pieces_per_trip()
    {
        var vm = Create();
        vm.AddNode(FlowNodeKind.Transporters, new NodePosition(20, 12));
        var fleet = vm.SelectedNodeId!;
        Assert.Equal("1", vm.Inspector.FleetCapacity);
        vm.Inspector.FleetCapacity = "3";
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal(3, vm.Project.Network.Nodes.OfType<TransporterPoolNodeDefinition>().Single().Fleet.Capacity);
        Assert.True(vm.SelectNode(fleet));
        Assert.Equal("3", vm.Inspector.FleetCapacity);
        vm.Inspector.FleetCapacity = "0";
        vm.ApplyCommand.Execute(null);
        Assert.True(vm.IsError);
        Assert.Contains("Piezas por viaje", vm.Status);
    }

    [Fact]
    public async Task A_rack_in_the_line_has_its_row_in_the_results()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("cola"));
        vm.Inspector.SelectedRoute = vm.Inspector.Routes.Single();
        vm.Inspector.RemoveSelectedRoute();
        vm.ApplyCommand.Execute(null);
        vm.AddNode(FlowNodeKind.Storage, new NodePosition(20, 20));
        var rack = vm.SelectedNodeId!;
        vm.Connect("cola", rack);
        vm.Connect(rack, "maquina");
        Assert.False(vm.IsError, vm.Status);
        await vm.RunForCaptureAsync();
        Assert.False(vm.IsError, vm.Status);
        var row = Assert.Single(vm.Results.Rows, row => row.Element == rack);
        Assert.True(row.State is "Vacío" or "Bloqueado" or "Lleno" || row.State.EndsWith(" guardadas", StringComparison.Ordinal), row.State);
        Assert.Equal("—", row.Utilization);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
