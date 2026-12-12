using Simulador.Application;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Engine;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class WalkingOperatorEditorTests
{
    private static MainViewModel Create() => new(new Dialogs(), TestServices.Projects());

    private static string AddWalkers(MainViewModel vm, string speed = "2")
    {
        vm.AddNode(FlowNodeKind.Operators, new NodePosition(40, 20));
        var pool = vm.SelectedNodeId!;
        Assert.False(vm.Inspector.OperatorsWalk);
        vm.Inspector.OperatorsWalk = true;
        Assert.Equal("1", vm.Inspector.WalkSpeed);
        vm.Inspector.WalkSpeed = speed;
        vm.ApplyCommand.Execute(null);
        return pool;
    }

    [Fact]
    public void Fixed_team_and_resource_rules_survive_inspector_changes()
    {
        var vm = Create();
        vm.AddNode(FlowNodeKind.Operators, new NodePosition(40, 20));
        var group = vm.SelectedNodeId!;
        vm.Inspector.OperatorDispatch = OperatorDispatchMode.Priority;
        vm.ApplyCommand.Execute(null);
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.HasOperators = true;
        vm.Inspector.OperatorGroup = group;
        vm.Inspector.OperatorPriority = "-3";
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        vm.AddNode(FlowNodeKind.Resource, new NodePosition(44, 20));
        var resource = vm.SelectedNodeId!;
        vm.Inspector.ResourceRule = ResourceDispatch.FirstFit;
        vm.ApplyCommand.Execute(null);
        Assert.True(vm.SelectNode(group));
        Assert.Equal(OperatorDispatchMode.Priority, vm.Inspector.OperatorDispatch);
        Assert.True(vm.SelectNode(resource));
        Assert.Equal(ResourceDispatch.FirstFit, vm.Inspector.ResourceRule);
        Assert.True(vm.SelectNode("maquina"));
        Assert.Equal("-3", vm.Inspector.OperatorPriority);
    }

    [Fact]
    public void A_group_can_walk_and_keeps_its_speed()
    {
        var vm = Create();
        var pool = AddWalkers(vm, "1,5");
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal(new OperatorPoolDefinition(1, 1.5), vm.Project.Network.Nodes.OfType<OperatorPoolNodeDefinition>().Single().Pool);
        Assert.True(vm.SelectNode(pool));
        Assert.True(vm.Inspector.OperatorsWalk);
        Assert.Equal("1.5", vm.Inspector.WalkSpeed);
        vm.Inspector.OperatorsWalk = false;
        vm.ApplyCommand.Execute(null);
        Assert.Null(vm.Project.Network.Nodes.OfType<OperatorPoolNodeDefinition>().Single().Pool.WalkSpeed);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("rápido")]
    public void Invalid_walking_speeds_are_explained(string speed)
    {
        var vm = Create();
        AddWalkers(vm, speed);
        Assert.True(vm.IsError);
        Assert.Contains("Velocidad al caminar (m/s)", vm.Status);
    }

    [Fact]
    public async Task The_machine_shows_its_operator_on_the_way_and_moving_discards_the_run()
    {
        var vm = Create();
        var pool = AddWalkers(vm, "0,5");
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.HasOperators = true;
        Assert.Equal(pool, vm.Inspector.OperatorGroup);
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        vm.StopAt = "3";
        await vm.RunForCaptureAsync();
        Assert.Equal("Operario en camino", vm.Results.Rows.Single(row => row.Element == "maquina").State);
        var person = Assert.Single(vm.PlantMotion!.Operators);
        Assert.True(person.Walking);
        vm.Mode = EditorMode.Build;
        vm.MoveNode("maquina", new NodePosition(30, 4));
        Assert.Null(vm.Results.Snapshot);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
