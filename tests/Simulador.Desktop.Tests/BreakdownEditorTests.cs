using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class BreakdownEditorTests
{
    private static MainViewModel Create() => new(new Dialogs(), TestServices.Projects());
    private static ProcessorDefinition Machine(MainViewModel vm) => ((ProcessorNodeDefinition)vm.Project.Network.Nodes[2]).Processor;

    [Fact]
    public void Breakdowns_are_off_by_default_and_can_be_enabled_and_disabled()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        Assert.False(vm.Inspector.HasBreakdowns);
        vm.Inspector.HasBreakdowns = true;
        Assert.True(vm.Inspector.IsDirty);
        vm.Inspector.Failures.First = "30";
        vm.Inspector.Repair.First = "5";
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal(new BreakdownDefinition(new ExponentialDistribution(30), new ExponentialDistribution(5)), Machine(vm).Breakdowns);

        Assert.True(vm.SelectNode("maquina"));
        Assert.True(vm.Inspector.HasBreakdowns);
        Assert.Equal("30", vm.Inspector.Failures.First);
        vm.Inspector.HasBreakdowns = false;
        vm.ApplyCommand.Execute(null);
        Assert.Null(Machine(vm).Breakdowns);
    }

    [Fact]
    public void Zero_constant_time_between_failures_is_explained_in_spanish()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.HasBreakdowns = true;
        vm.Inspector.Failures.Type = vm.Inspector.Failures.TypeOptions.Single(option => option.Value == DistributionType.Constant);
        vm.Inspector.Failures.First = "0";
        var before = vm.Project;
        vm.ApplyCommand.Execute(null);
        Assert.Same(before, vm.Project);
        Assert.Contains("Tiempo entre averías", vm.Status);
        Assert.Contains("mayor que cero", vm.Status);
    }

    [Fact]
    public async Task Results_show_failures_of_machines()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.HasBreakdowns = true;
        vm.Inspector.Failures.Type = vm.Inspector.Failures.TypeOptions.Single(option => option.Value == DistributionType.Constant);
        vm.Inspector.Failures.First = "10";
        vm.Inspector.Repair.Type = vm.Inspector.Repair.TypeOptions.Single(option => option.Value == DistributionType.Constant);
        vm.Inspector.Repair.First = "2";
        vm.ApplyCommand.Execute(null);
        await vm.RunForCaptureAsync();
        var machine = vm.Results.Rows.Single(row => row.Element == "maquina");
        // Horizon 40: failures at 10, 22 and 34; down [10,12), [22,24) and [34,36) = 6 s = 15 %.
        Assert.Equal($"3 · {0.15.ToString("P1")}", machine.Failures);
        Assert.Equal("—", vm.Results.Rows.Single(row => row.Element == "cola").Failures);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
