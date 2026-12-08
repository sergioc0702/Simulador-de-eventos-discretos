using Simulador.Application;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class ModeTests
{
    private static MainViewModel Create() => new(new Dialogs(), TestServices.Projects());

    [Fact]
    public void The_editor_opens_in_build_mode_with_three_modes()
    {
        var vm = Create();
        Assert.Equal(EditorMode.Build, vm.Mode);
        Assert.True(vm.IsBuildMode);
        Assert.Equal(["Construir", "Simulación", "Analizar"], vm.ModeOptions.Select(option => option.Label));
    }

    [Fact]
    public async Task Running_switches_to_run_mode_and_keeps_the_results()
    {
        var vm = Create();
        await vm.RunForCaptureAsync();
        Assert.Equal(EditorMode.Run, vm.Mode);
        Assert.NotNull(vm.Results.Snapshot);
        vm.Mode = EditorMode.Analyze;
        Assert.True(vm.IsAnalyzeMode);
        Assert.NotNull(vm.Results.Snapshot);
    }

    [Fact]
    public void Leaving_build_mode_applies_pending_inspector_edits()
    {
        var vm = Create();
        vm.SelectNode("maquina");
        vm.Inspector.ProcessingTime = "6";
        vm.Mode = EditorMode.Run;
        Assert.Equal(EditorMode.Run, vm.Mode);
        Assert.Equal(new ConstantDistribution(6), vm.Project.Network.Nodes.OfType<ProcessorNodeDefinition>().Single().Processor.ProcessingTime);
    }

    [Fact]
    public void An_invalid_inspector_value_keeps_build_mode_and_shows_the_error()
    {
        var vm = Create();
        vm.SelectNode("maquina");
        vm.Inspector.ProcessingTime = "abc";
        vm.Mode = EditorMode.Analyze;
        Assert.Equal(EditorMode.Build, vm.Mode);
        Assert.True(vm.IsError);
    }

    [Fact]
    public void The_selected_element_position_is_shown_and_edited_in_metres()
    {
        var vm = Create();
        vm.SelectNode("maquina");
        var before = vm.Project.Layout!.Positions["maquina"];
        Assert.Equal(before.X.ToString(System.Globalization.CultureInfo.InvariantCulture), vm.PositionX);
        vm.PositionX = "12,5";
        vm.PositionY = "7";
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal(new NodePosition(12.5, 7), vm.Project.Layout!.Positions["maquina"]);
        vm.PositionY = "-1";
        Assert.True(vm.IsError);
        Assert.Equal(new NodePosition(12.5, 7), vm.Project.Layout!.Positions["maquina"]);
        Assert.Equal("7", vm.PositionY);
    }

    [Fact]
    public void Without_a_single_selection_there_is_no_position()
    {
        var vm = Create();
        Assert.False(vm.HasPosition);
        vm.SelectAllCommand.Execute(null);
        Assert.False(vm.HasPosition);
    }

    [Fact]
    public void The_pointer_is_reported_in_metres()
    {
        var vm = Create();
        vm.ShowPointer(new NodePosition(12.25, 3));
        Assert.Equal("X 12,25 m · Y 3 m", vm.CursorText);
        vm.ShowPointer(null);
        Assert.Equal("", vm.CursorText);
    }

    [Fact]
    public void Pasting_offsets_the_copy_by_two_metres()
    {
        var vm = Create();
        vm.SelectNode("cola");
        vm.CopyCommand.Execute(null);
        var original = vm.Project.Layout!.Positions["cola"];
        vm.PasteCommand.Execute(null);
        Assert.Equal(new NodePosition(original.X + 2, original.Y + 2), vm.Project.Layout!.Positions[vm.SelectedNodeId!]);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
