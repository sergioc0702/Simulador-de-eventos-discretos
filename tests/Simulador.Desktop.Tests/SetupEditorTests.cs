using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class SetupEditorTests
{
    private static MainViewModel Create() => new(new Dialogs(), TestServices.Projects());
    private static ProcessorDefinition Machine(MainViewModel vm) => ((ProcessorNodeDefinition)vm.Project.Network.Nodes[2]).Processor;

    [Fact]
    public void Setup_is_off_by_default_and_round_trips_through_the_inspector()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        Assert.False(vm.Inspector.HasSetup);
        Assert.Equal(SetupMode.OnTypeChange, vm.Inspector.SetupModeChoice.Value);
        vm.Inspector.HasSetup = true;
        Assert.True(vm.Inspector.IsDirty);
        vm.Inspector.SetupModeChoice = vm.Inspector.SetupModeOptions.Single(option => option.Value == SetupMode.Always);
        vm.Inspector.SetupTime.First = "1.5";
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal(new SetupDefinition(1.5, SetupMode.Always), Machine(vm).Setup);

        Assert.True(vm.SelectNode("maquina"));
        Assert.True(vm.Inspector.HasSetup);
        Assert.Equal(SetupMode.Always, vm.Inspector.SetupModeChoice.Value);
        Assert.Equal("1.5", vm.Inspector.SetupTime.First);
        vm.Inspector.HasSetup = false;
        vm.ApplyCommand.Execute(null);
        Assert.Null(Machine(vm).Setup);
    }

    [Fact]
    public async Task Results_show_setups_of_machines()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.HasSetup = true;
        vm.Inspector.SetupModeChoice = vm.Inspector.SetupModeOptions.Single(option => option.Value == SetupMode.Always);
        vm.Inspector.SetupTime.First = "1";
        vm.ApplyCommand.Execute(null);
        await vm.RunForCaptureAsync();
        // Four entities, one second of setup each, over 40 s: 10 %.
        Assert.Equal($"4 · {0.1.ToString("P1")}", vm.Results.Rows.Single(row => row.Element == "maquina").Setups);
        Assert.Equal("—", vm.Results.Rows.Single(row => row.Element == "cola").Setups);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
