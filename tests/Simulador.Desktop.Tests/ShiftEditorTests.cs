using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class ShiftEditorTests
{
    private static MainViewModel Create() => new(new Dialogs(), TestServices.Projects());
    private static ProcessorDefinition Machine(MainViewModel vm) => ((ProcessorNodeDefinition)vm.Project.Network.Nodes[2]).Processor;

    [Fact]
    public void Several_parts_at_once_and_shifts_are_written_and_read_back()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        Assert.Equal(("1", false, "24", "6:00-14:00; 14:00-22:00", ShiftEnd.Finish),
            (vm.Inspector.MachineCapacity, vm.Inspector.HasShifts, vm.Inspector.ShiftCycle, vm.Inspector.ShiftPeriods, vm.Inspector.ShiftEndChoice.Value));
        Assert.StartsWith("Trabaja 16 h de cada 24 (67", vm.Inspector.ShiftSummary);

        vm.Inspector.MachineCapacity = "3";
        vm.Inspector.HasShifts = true;
        vm.Inspector.ShiftPeriods = "6:00-14:00; 15:00-23:00";
        vm.Inspector.ShiftEndChoice = vm.Inspector.ShiftEndOptions.Single(option => option.Value == ShiftEnd.Pause);
        Assert.StartsWith("Trabaja 16 h de cada 24 (67", vm.Inspector.ShiftSummary);
        vm.Inspector.ShiftCycle = "32";
        Assert.StartsWith("Trabaja 16 h de cada 32 (50", vm.Inspector.ShiftSummary);
        vm.Inspector.ShiftCycle = "24";
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal(new ProcessorDefinition(4)
        {
            Capacity = 3,
            Shifts = new ShiftDefinition(86400, [new WorkPeriod(21600, 50400), new WorkPeriod(54000, 82800)]) { AtEnd = ShiftEnd.Pause }
        }, Machine(vm));

        Assert.True(vm.SelectNode("cola"));
        Assert.True(vm.SelectNode("maquina"));
        Assert.Equal(("3", true, "24", "6:00-14:00; 15:00-23:00", ShiftEnd.Pause),
            (vm.Inspector.MachineCapacity, vm.Inspector.HasShifts, vm.Inspector.ShiftCycle, vm.Inspector.ShiftPeriods, vm.Inspector.ShiftEndChoice.Value));

        vm.Inspector.MachineCapacity = "1";
        vm.Inspector.HasShifts = false;
        vm.ApplyCommand.Execute(null);
        Assert.Equal(new ProcessorDefinition(4), Machine(vm));
    }

    [Theory]
    [InlineData("0", "24", "6:00-14:00", "Piezas a la vez")]
    [InlineData("1001", "24", "6:00-14:00", "Piezas a la vez")]
    [InlineData("1,5", "24", "6:00-14:00", "Piezas a la vez")]
    [InlineData("1", "0", "6:00-14:00", "Ciclo (h)")]
    [InlineData("1", "9000", "6:00-14:00", "Ciclo (h)")]
    [InlineData("1", "24", "22:00-6:00", "Horario de trabajo")]
    [InlineData("1", "8", "6:00-14:00; 14:30-22:00", "pasa del final del ciclo (8:00)")]
    public void Invalid_values_are_explained_and_nothing_changes(string capacity, string cycle, string periods, string expected)
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.MachineCapacity = capacity;
        vm.Inspector.HasShifts = true;
        vm.Inspector.ShiftCycle = cycle;
        vm.Inspector.ShiftPeriods = periods;
        vm.ApplyCommand.Execute(null);
        Assert.True(vm.IsError);
        Assert.Contains(expected, vm.Status);
        Assert.Equal(new ProcessorDefinition(4), Machine(vm));
        if (expected != "Piezas a la vez") Assert.Equal("", vm.Inspector.ShiftSummary);
    }

    [Fact]
    public void Several_parts_at_once_cannot_batch()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.MachineCapacity = "2";
        vm.Inspector.HasBatch = true;
        vm.Inspector.BatchSize = "3";
        vm.ApplyCommand.Execute(null);
        Assert.True(vm.IsError);
        Assert.Contains("no puede procesar por lotes, ensamblar ni separar", vm.Status);
    }

    [Fact]
    public async Task A_machine_off_shift_says_so_in_the_results()
    {
        // Works the first 20 s of every hour: the parts that arrive at 20 and 30 wait, and from 20 to 40
        // the machine is off shift.
        var vm = Create();
        Assert.True(vm.SelectNode("maquina"));
        vm.Inspector.HasShifts = true;
        vm.Inspector.ShiftCycle = "1";
        vm.Inspector.ShiftPeriods = "0:00-0:00:20";
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        await vm.RunForCaptureAsync();
        Assert.False(vm.IsError, vm.Status);
        var row = Assert.Single(vm.Results.Rows, row => row.Element == "maquina");
        Assert.Equal("Fuera de turno", row.State);
        Assert.StartsWith("50", row.OffShift);
        Assert.Equal("—", Assert.Single(vm.Results.Rows, row => row.Element == "cola").OffShift);
        Assert.Equal(2, vm.Results.Rows.Single(row => row.Element == "cola").Content);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
