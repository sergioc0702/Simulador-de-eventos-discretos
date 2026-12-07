using Simulador.Application;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class PathEditorTests
{
    private static MainViewModel Create() => new(new Dialogs(), TestServices.Projects());

    private static string AddWaypoint(MainViewModel vm, double x, double y)
    {
        vm.AddNode(FlowNodeKind.Waypoint, new NodePosition(x, y));
        Assert.True(vm.Inspector.IsWaypoint);
        Assert.False(vm.Inspector.HasRouting);
        Assert.Equal("Punto de paso", vm.Inspector.Role);
        return vm.SelectedNodeId!;
    }

    [Fact]
    public void Waypoints_are_joined_into_aisles_that_can_be_removed()
    {
        var vm = Create();
        var first = AddWaypoint(vm, 10, 30);
        var second = AddWaypoint(vm, 30, 30);
        vm.Connect(first, second);
        Assert.False(vm.IsError, vm.Status);
        Assert.Contains("pasillo", vm.Status);
        Assert.True(vm.SelectNode(first));
        var aisle = Assert.Single(vm.Inspector.Routes);
        Assert.Equal(second, aisle.TargetId);
        vm.Inspector.SelectedRoute = aisle;
        vm.RemoveRouteCommand.Execute(null);
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Empty(vm.Project.Network.Nodes.Single(node => node.Id == first).Routing.Routes);
        vm.Connect(first, "maquina");
        Assert.True(vm.IsError);
        Assert.Contains("puntos de paso", vm.Status);
    }

    [Fact]
    public void Aisle_rules_are_applied_and_undoable_in_the_waypoint_inspector()
    {
        var vm = Create();
        var first = AddWaypoint(vm, 10, 30);
        var second = AddWaypoint(vm, 30, 30);
        vm.Connect(first, second);
        Assert.True(vm.SelectNode(first));
        var row = Assert.Single(vm.Inspector.Routes);
        Assert.False(row.OneWay);
        Assert.False(row.Exclusive);
        row.OneWay = true;
        row.Exclusive = true;
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal(new RouteDefinition(second) { OneWay = true, Exclusive = true },
            Assert.Single(vm.Project.Network.Nodes.Single(node => node.Id == first).Routing.Routes));
        vm.UndoCommand.Execute(null);
        Assert.Equal(new RouteDefinition(second), Assert.Single(vm.Project.Network.Nodes.Single(node => node.Id == first).Routing.Routes));
        vm.RedoCommand.Execute(null);
        Assert.True(Assert.Single(vm.Inspector.Routes).Exclusive);
    }

    [Fact]
    public void Vehicles_and_walking_operators_can_go_home()
    {
        var vm = Create();
        vm.AddNode(FlowNodeKind.Transporters, new NodePosition(20, 12));
        var fleet = vm.SelectedNodeId!;
        Assert.False(vm.Inspector.FleetReturnHome);
        vm.Inspector.FleetReturnHome = true;
        vm.ApplyCommand.Execute(null);
        Assert.True(vm.Project.Network.Nodes.OfType<TransporterPoolNodeDefinition>().Single().Fleet.ReturnHome);
        Assert.True(vm.SelectNode(fleet));
        Assert.True(vm.Inspector.FleetReturnHome);

        vm.AddNode(FlowNodeKind.Operators, new NodePosition(40, 20));
        var pool = vm.SelectedNodeId!;
        vm.Inspector.OperatorsWalk = true;
        Assert.False(vm.Inspector.OperatorsReturnHome);
        vm.Inspector.OperatorsReturnHome = true;
        vm.ApplyCommand.Execute(null);
        Assert.Equal(new OperatorPoolDefinition(1, 1) { ReturnHome = true }, vm.Project.Network.Nodes.OfType<OperatorPoolNodeDefinition>().Single().Pool);
        // Only those who walk can go home: without walking the box no longer applies.
        Assert.True(vm.SelectNode(pool));
        Assert.True(vm.Inspector.OperatorsReturnHome);
        vm.Inspector.OperatorsWalk = false;
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal(new OperatorPoolDefinition(1), vm.Project.Network.Nodes.OfType<OperatorPoolNodeDefinition>().Single().Pool);
    }

    [Fact]
    public async Task Waypoints_stay_out_of_the_results()
    {
        var vm = Create();
        var waypoint = AddWaypoint(vm, 10, 30);
        await vm.RunForCaptureAsync();
        Assert.False(vm.IsError, vm.Status);
        Assert.NotEmpty(vm.Results.Rows);
        Assert.DoesNotContain(vm.Results.Rows, row => row.Element == waypoint);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
