using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class ArrivalEditorTests
{
    private static MainViewModel Create() => new(new Dialogs(), TestServices.Projects());
    private static SourceDefinition Source(MainViewModel vm) => ((SourceNodeDefinition)vm.Project.Network.Nodes[0]).Source;
    private static readonly string Lines = $"6:00 20{Environment.NewLine}10:00 15 tipo 2{Environment.NewLine}14:00 20";

    [Fact]
    public void Arrivals_by_interval_can_keep_to_a_schedule()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("entrada"));
        Assert.Equal(ArrivalMode.Interval, vm.Inspector.ArrivalModeChoice.Value);
        Assert.True(vm.Inspector.IsIntervalArrival);
        Assert.False(vm.Inspector.HasArrivalSchedule);
        Assert.StartsWith("Llegan durante 9 h de cada 24 (3", vm.Inspector.ArrivalScheduleSummary);

        vm.Inspector.HasArrivalSchedule = true;
        vm.Inspector.ArrivalPeriods = "8:00-12:00; 13:00-17:00";
        Assert.StartsWith("Llegan durante 8 h de cada 24 (33", vm.Inspector.ArrivalScheduleSummary);
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal(new SourceDefinition(0, 10, 4)
        {
            Schedule = new ShiftDefinition(86400, [new WorkPeriod(28800, 43200), new WorkPeriod(46800, 61200)])
        }, Source(vm));

        Assert.True(vm.SelectNode("cola"));
        Assert.True(vm.SelectNode("entrada"));
        Assert.Equal((true, "24", "8:00-12:00; 13:00-17:00"), (vm.Inspector.HasArrivalSchedule, vm.Inspector.ArrivalCycle, vm.Inspector.ArrivalPeriods));
        vm.Inspector.HasArrivalSchedule = false;
        vm.ApplyCommand.Execute(null);
        Assert.Null(Source(vm).Schedule);
    }

    [Fact]
    public void Arrivals_by_table_are_written_and_read_back()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("entrada"));
        vm.Inspector.ArrivalModeChoice = vm.Inspector.ArrivalModeOptions.Single(option => option.Value == ArrivalMode.Table);
        Assert.True(vm.Inspector.IsTableArrival);
        Assert.False(vm.Inspector.IsIntervalArrival);
        vm.Inspector.ArrivalRows = "14:00 20; 6:00 20\n10:00 15 tipo 2";
        Assert.Equal("55 piezas en 3 llegadas, cada 24 h", vm.Inspector.ArrivalTableSummary);
        // The hidden interval fields are not checked while the source arrives by table.
        vm.Inspector.FirstArrival = "x";
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal(new SourceDefinition(0, 10, 4)
        {
            Table = new ArrivalTable([new ArrivalRow(21600, 20), new ArrivalRow(36000, 15, 2), new ArrivalRow(50400, 20)]) { Cycle = 86400 }
        }, Source(vm));

        Assert.True(vm.SelectNode("cola"));
        Assert.True(vm.SelectNode("entrada"));
        Assert.Equal((ArrivalMode.Table, Lines, true, "24"),
            (vm.Inspector.ArrivalModeChoice.Value, vm.Inspector.ArrivalRows, vm.Inspector.RepeatsTable, vm.Inspector.TableCycle));
        vm.Inspector.RepeatsTable = false;
        Assert.Equal("55 piezas en 3 llegadas, una vez", vm.Inspector.ArrivalTableSummary);
        vm.ApplyCommand.Execute(null);
        Assert.Null(Source(vm).Table!.Cycle);

        vm.Inspector.ArrivalModeChoice = vm.Inspector.ArrivalModeOptions[0];
        vm.ApplyCommand.Execute(null);
        Assert.Equal(new SourceDefinition(0, 10, 4), Source(vm));
    }

    [Theory]
    [InlineData(ArrivalMode.Table, "6:00", true, "24", "Tabla de llegadas")]
    [InlineData(ArrivalMode.Table, "6:00 20; 9:00 5", true, "8", "9:00 no está dentro del ciclo")]
    [InlineData(ArrivalMode.Table, "6:00 20", true, "0", "Repetir cada (h)")]
    [InlineData(ArrivalMode.Interval, "", false, "", "Horario de llegadas")]
    public void Invalid_arrivals_are_explained_and_nothing_changes(ArrivalMode mode, string rows, bool repeats, string cycle, string expected)
    {
        var vm = Create();
        Assert.True(vm.SelectNode("entrada"));
        vm.Inspector.ArrivalModeChoice = vm.Inspector.ArrivalModeOptions.Single(option => option.Value == mode);
        vm.Inspector.ArrivalRows = rows;
        vm.Inspector.RepeatsTable = repeats;
        vm.Inspector.TableCycle = cycle;
        vm.Inspector.HasArrivalSchedule = true;
        vm.Inspector.ArrivalPeriods = "17:00-8:00";
        vm.ApplyCommand.Execute(null);
        Assert.True(vm.IsError);
        Assert.Contains(expected, vm.Status);
        Assert.Equal(new SourceDefinition(0, 10, 4), Source(vm));
        Assert.Equal("", mode == ArrivalMode.Table ? vm.Inspector.ArrivalTableSummary : vm.Inspector.ArrivalScheduleSummary);
    }

    [Fact]
    public async Task A_source_outside_its_schedule_says_so_in_the_results()
    {
        // Open the first 20 s of every hour: parts at 0 and 10; from 20 to 40 the source is closed.
        var vm = Create();
        Assert.True(vm.SelectNode("entrada"));
        vm.Inspector.HasArrivalSchedule = true;
        vm.Inspector.ArrivalCycle = "1";
        vm.Inspector.ArrivalPeriods = "0:00-0:00:20";
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        await vm.RunForCaptureAsync();
        Assert.False(vm.IsError, vm.Status);
        var row = Assert.Single(vm.Results.Rows, row => row.Element == "entrada");
        Assert.Equal("Fuera de horario", row.State);
        Assert.StartsWith("50", row.OffShift);
        Assert.Equal("2", vm.Results.Rows.Single(row => row.Element == "salida").Outputs);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
