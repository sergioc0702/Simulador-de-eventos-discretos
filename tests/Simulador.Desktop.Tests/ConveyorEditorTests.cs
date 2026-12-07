using Simulador.Application;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Engine;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class ConveyorEditorTests
{
    private static MainViewModel Create() => new(new Dialogs(), TestServices.Projects());

    private static string AddBelt(MainViewModel vm)
    {
        vm.AddNode(FlowNodeKind.Conveyor, new NodePosition(400, 200));
        Assert.True(vm.Inspector.IsConveyor);
        Assert.True(vm.Inspector.HasRouting);
        Assert.Equal("Cinta", vm.Inspector.Role);
        return vm.SelectedNodeId!;
    }

    [Fact]
    public void A_belt_is_added_from_the_palette_and_keeps_its_settings()
    {
        var vm = Create();
        var belt = AddBelt(vm);
        Assert.Equal(("10", "1", "1"), (vm.Inspector.BeltLength, vm.Inspector.BeltSpeed, vm.Inspector.BeltSpacing));
        Assert.Equal("Recorrido 10 s · caben 11 piezas", vm.Inspector.BeltSummary);
        vm.Inspector.BeltLength = "6";
        vm.Inspector.BeltSpeed = "0,5";
        Assert.Equal("Recorrido 12 s · caben 7 piezas", vm.Inspector.BeltSummary);
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal(new ConveyorDefinition(6, 0.5, 1), vm.Project.Network.Nodes.OfType<ConveyorNodeDefinition>().Single().Conveyor);
        Assert.True(vm.SelectNode(belt));
        Assert.Equal("0.5", vm.Inspector.BeltSpeed);
    }

    [Fact]
    public void Points_and_pull_are_applied_together_and_can_be_undone()
    {
        var vm = Create();
        AddBelt(vm);
        vm.Inspector.SetBeltCheckpoints([new("Inspección", 3, 2), new("Sensor", 5)]);
        Assert.True(vm.Inspector.ShowPull);
        vm.Inspector.Pulls = true;
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        var belt = vm.Project.Network.Nodes.OfType<ConveyorNodeDefinition>().Single();
        Assert.Equal(2, belt.Conveyor.Checkpoints.Length);
        Assert.NotNull(belt.Pull);
        Assert.Contains("12 s", vm.Inspector.BeltSummary);
        vm.UndoCommand.Execute(null);
        Assert.Empty(vm.Project.Network.Nodes.OfType<ConveyorNodeDefinition>().Single().Conveyor.Checkpoints);
    }

    [Theory]
    [InlineData("0", "1", "1", "Largo (m)")]
    [InlineData("10", "0", "1", "Velocidad (m/s)")]
    [InlineData("10", "1", "abc", "Espacio entre piezas (m)")]
    [InlineData("10", "1", "11", "Espacio entre piezas: no puede superar el largo.")]
    [InlineData("100000", "1", "0,5", "caben como máximo")]
    public void Invalid_belts_are_explained(string length, string speed, string spacing, string expected)
    {
        var vm = Create();
        AddBelt(vm);
        vm.Inspector.BeltLength = length;
        vm.Inspector.BeltSpeed = speed;
        vm.Inspector.BeltSpacing = spacing;
        Assert.Equal("", vm.Inspector.BeltSummary);
        vm.ApplyCommand.Execute(null);
        Assert.True(vm.IsError);
        Assert.Contains(expected, vm.Status);
    }

    [Fact]
    public void Results_describe_what_the_belt_is_doing()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 2.5, long.MaxValue), RoutingDefinition.To("cinta")),
            new ConveyorNodeDefinition("cinta", new ConveyorDefinition(10, 1, 1), RoutingDefinition.To("maquina")),
            new ProcessorNodeDefinition("maquina", new ProcessorDefinition(100), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        var results = new ResultsViewModel();
        string State() { results.Show(run.GetSnapshot()); return results.Rows.Single(row => row.Element == "cinta").State; }
        Assert.Equal("Vacía", State());
        run.RunUntil(0.25);
        Assert.Equal("Moviendo", State());
        run.RunUntil(13); // the machine took the first part at 10; the second waits at the end since 12,5
        Assert.Equal("Bloqueada", State());
        run.RunUntil(50);
        Assert.Equal("Llena", State());
        Assert.Equal("—", results.Rows.Single(row => row.Element == "cinta").Utilization);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
