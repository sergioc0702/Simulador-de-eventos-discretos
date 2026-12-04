using Simulador.Application;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class OperatorEditorTests
{
    private static MainViewModel Create() => new(new Dialogs(), TestServices.Projects());

    private static ProcessorDefinition Machine(MainViewModel vm) =>
        vm.Project.Network.Nodes.OfType<ProcessorNodeDefinition>().Single(node => node.Id == "maquina").Processor;

    private static string AddPool(MainViewModel vm, string count = "2")
    {
        vm.AddNode(FlowNodeKind.Operators, new NodePosition(400, 200));
        var id = vm.SelectedNodeId!;
        Assert.True(vm.Inspector.IsOperators);
        Assert.False(vm.Inspector.HasRouting);
        Assert.Equal("Operarios", vm.Inspector.Role);
        vm.Inspector.OperatorCount = count;
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        return id;
    }

    [Fact]
    public void A_group_is_added_from_the_palette_and_keeps_its_size()
    {
        var vm = Create();
        var pool = AddPool(vm, "3");
        Assert.Equal(new OperatorPoolDefinition(3), vm.Project.Network.Nodes.OfType<OperatorPoolNodeDefinition>().Single().Pool);
        Assert.True(vm.SelectNode(pool));
        Assert.Equal("3", vm.Inspector.OperatorCount);
    }

    [Fact]
    public void A_machine_borrows_operators_from_a_group()
    {
        var vm = Create();
        var pool = AddPool(vm);
        Assert.True(vm.SelectNode("maquina"));
        Assert.Equal([pool], vm.Inspector.OperatorGroups);
        vm.Inspector.HasOperators = true;
        Assert.Equal(pool, vm.Inspector.OperatorGroup);
        vm.Inspector.OperatorsNeeded = "2";
        vm.Inspector.OperatorModeChoice = vm.Inspector.OperatorModeOptions.Single(option => option.Value == OperatorMode.SetupAndProcessing);
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal(new OperatorUse(pool, 2, OperatorMode.SetupAndProcessing), Machine(vm).Operators);

        Assert.True(vm.SelectNode("maquina"));
        Assert.True(vm.Inspector.HasOperators);
        Assert.Equal(("2", OperatorMode.SetupAndProcessing), (vm.Inspector.OperatorsNeeded, vm.Inspector.OperatorModeChoice.Value));
        vm.Inspector.HasOperators = false;
        vm.ApplyCommand.Execute(null);
        Assert.Null(Machine(vm).Operators);
    }

    [Theory]
    [InlineData("0", null, "Cantidad de operarios")]
    [InlineData("x", null, "Cantidad de operarios")]
    [InlineData("2", "0", "Operarios que necesita")]
    [InlineData("2", "3", "solo tiene 2")]
    public void Invalid_values_are_explained_in_spanish(string poolSize, string? needed, string expected)
    {
        var vm = Create();
        vm.AddNode(FlowNodeKind.Operators, new NodePosition(400, 200));
        vm.Inspector.OperatorCount = poolSize;
        if (needed is not null)
        {
            vm.ApplyCommand.Execute(null);
            Assert.True(vm.SelectNode("maquina"));
            vm.Inspector.HasOperators = true;
            vm.Inspector.OperatorsNeeded = needed;
        }
        var before = vm.Project;
        vm.ApplyCommand.Execute(null);
        Assert.Same(before, vm.Project);
        Assert.Contains(expected, vm.Status);
    }

    [Fact]
    public void Needing_operators_without_any_group_is_explained()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.HasOperators = true;
        vm.ApplyCommand.Execute(null);
        Assert.Contains("Agrega un grupo de operarios", vm.Status);
    }

    [Fact]
    public async Task Results_show_the_group_and_the_waiting_machine()
    {
        // Reference line: the machine works 4 s of every 10, so one operator is busy 40 % of the time.
        var vm = Create();
        var pool = AddPool(vm, "1");
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.HasOperators = true;
        vm.ApplyCommand.Execute(null);
        await vm.RunForCaptureAsync();
        Assert.False(vm.IsError, vm.Status);
        var row = vm.Results.Rows.Single(r => r.Element == pool);
        Assert.Equal(0.4.ToString("P1"), row.Utilization);
        Assert.Equal("—", row.Outputs);
        Assert.Equal("Libres", row.State);
        Assert.Equal(4, vm.Results.Snapshot!.CompletedCount);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
