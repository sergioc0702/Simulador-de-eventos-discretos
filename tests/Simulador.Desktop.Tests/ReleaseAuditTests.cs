using System.IO;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Application.Execution;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class ReleaseAuditTests
{
    private static Task<SimulationProject> Plant() =>
        TestServices.Projects().OpenAsync(Path.Combine(AppContext.BaseDirectory, "auditoria-33.sim.json"));

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public async Task BakeryShiftKeepsOutputAcrossOvenUnits(int index)
    {
        var projects = TestServices.Projects();
        var original = await projects.OpenAsync(Path.Combine(AppContext.BaseDirectory, "panaderia.simetra"));
        var vm = new MainViewModel(new Dialogs(), projects);
        vm.AdoptForCapture(original);
        Assert.True(vm.SelectNode("Horno"));
        if (index == 0) vm.Inspector.UnitIndex = 3;
        vm.Inspector.UnitIndex = index;
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        DurationUnit? expected = index == 0 ? null : (DurationUnit)(index - 1);
        Assert.Equal(expected, vm.Project.Network.Nodes.Single(n => n.Id == "Horno").TimeUnit);
        var result = await new ProjectRunner().RunAsync(vm.Project);
        Assert.Equal(480, result.Snapshot.CreatedCount);
        Assert.Equal(392, result.Snapshot.CompletedCount);
        Assert.Equal(14, result.Snapshot.Nodes.Single(n => n.Id == "Espera").Content);
        Assert.Equal((await new ProjectRunner().RunAsync(original)).Snapshot.Nodes, result.Snapshot.Nodes);
    }

    [Theory]
    [InlineData(DurationUnit.Seconds)]
    [InlineData(DurationUnit.Minutes)]
    [InlineData(DurationUnit.Hours)]
    [InlineData(DurationUnit.Days)]
    public async Task EachInstanceSurvivesInspectorEditUndoAndRedo(DurationUnit unit)
    {
        var original = await Plant();
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        vm.AdoptForCapture(original);
        Assert.Equal(44, original.Network.Nodes.Count);
        Assert.Equal(33, original.Network.Nodes.Select(n => (NodeKinds.Of(n), MachineCatalog.Of(n))).Distinct().Count());
        foreach (var node in original.Network.Nodes)
        {
            Assert.True(vm.SelectNode(node.Id), node.Id);
            Assert.Equal(MachineCatalog.Name(node), vm.Inspector.Role);
            vm.Inspector.UnitIndex = (int)unit + 1;
            vm.ApplyCommand.Execute(null);
            Assert.False(vm.IsError, $"{node.Id}: {vm.Status}");
            FlowNodeDefinition Current() => vm.Project.Network.Nodes.Single(n => n.Id == node.Id);
            Assert.True(Current().TimeUnit == unit, node.Id);
            Assert.Equal(MachineCatalog.Of(node), MachineCatalog.Of(Current()));
            Assert.Equal(node.Routing.Routes, Current().Routing.Routes);
            vm.UndoCommand.Execute(null);
            Assert.Equal(node.TimeUnit, Current().TimeUnit);
            vm.RedoCommand.Execute(null);
            Assert.Equal(unit, Current().TimeUnit);
        }
        Assert.Empty(vm.ConnectionIssues());
        var expected = await new ProjectRunner().RunAsync(original);
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            await vm.AutosaveAsync(folder.FullName);
            var restored = new MainViewModel(new Dialogs(), TestServices.Projects());
            await restored.RecoverAsync(Assert.Single(folder.GetFiles()).FullName);
            Assert.All(restored.Project.Network.Nodes, n => Assert.Equal(unit, n.TimeUnit));
            var replay = await new ProjectRunner().RunAsync(restored.Project);
            Assert.Equal(22, replay.Snapshot.CompletedCount);
            Assert.Equal(expected.Snapshot.Nodes, replay.Snapshot.Nodes);
        }
        finally { folder.Delete(true); }
    }

    [Fact]
    public async Task IndividualCopiesAndDeletesLeaveNoDanglingRoutesAndUndoExactly()
    {
        var plant = await Plant();
        var editor = new EditorDocument(plant);
        foreach (var node in plant.Network.Nodes)
        {
            var single = editor.CopyNodes([node.Id]);
            var id = Assert.Single(editor.Paste(single, new(60, 10)));
            var copy = editor.Current.Network.Nodes.Single(n => n.Id == id);
            Assert.Equal(MachineCatalog.Of(node), MachineCatalog.Of(copy));
            Assert.Equal(NodeKinds.Of(node), NodeKinds.Of(copy));
            Assert.Empty(copy.Routing.Routes);
            Assert.True(editor.Undo());
            editor.RemoveNode(node.Id);
            Assert.False(editor.Current.Layout!.Positions.ContainsKey(node.Id));
            Assert.DoesNotContain(editor.Current.Network.Nodes, n => n.Routing.Routes.Any(r => r.TargetId == node.Id));
            Assert.True(editor.Undo());
            Assert.Equal(plant.Network.Nodes, editor.Current.Network.Nodes);
            Assert.Equal(plant.Layout!.Positions[node.Id], editor.Current.Layout!.Positions[node.Id]);
        }
    }

    [Fact]
    public async Task DuplicatePlantCanRunWithoutOriginalAndUndoAsGroup()
    {
        var source = await Plant();
        var editor = new EditorDocument(source);
        var originals = source.Network.Nodes.Select(n => n.Id).ToArray();
        var copies = editor.Paste(editor.CopyNodes(originals), new(100, 3));
        Assert.Equal(44, copies.Count);
        Assert.Empty(editor.Validate());
        foreach (var node in editor.Current.Network.Nodes.Skip(44))
            Assert.All(node.Routing.Routes, route => Assert.Contains(route.TargetId, copies));
        editor.RemoveNodes(originals);
        Assert.Empty(editor.Validate());
        Assert.Equal(copies, editor.Current.Network.Nodes.Select(n => n.Id));
        var result = await new ProjectRunner().RunAsync(editor.Current);
        Assert.Equal(22, result.Snapshot.CompletedCount);
        Assert.True(editor.Undo());
        Assert.Equal(88, editor.Current.Network.Nodes.Count);
        Assert.True(editor.Undo());
        Assert.Equal(source.Network.Nodes, editor.Current.Network.Nodes);
        Assert.True(editor.Redo());
        Assert.True(editor.Redo());
        Assert.Equal(copies, editor.Current.Network.Nodes.Select(n => n.Id));
    }

    [Theory]
    [InlineData(RoutingRule.Weighted)]
    [InlineData(RoutingRule.RandomAvailable)]
    public void ZeroWeightDoesNotMakeAnUnreachableExitLookConnected(RoutingRule rule)
    {
        var network = new NetworkDefinition(
            new SourceNodeDefinition("entrada", new(0, 1, 3),
                new RoutingDefinition(rule, new RouteDefinition("activa"), new RouteDefinition("apagada", 0))),
            new SinkNodeDefinition("activa"), new SinkNodeDefinition("apagada"));
        var editor = new EditorDocument(new SimulationProject("Pesos", network, new RunSettings(10)));
        var run = new Simulador.Engine.NetworkRun(network);
        run.StartRecording();
        run.RunUntil(10);
        Assert.Equal(3, run.GetNodeSnapshot("activa").ReceivedCount);
        Assert.Equal(0, run.GetNodeSnapshot("apagada").ReceivedCount);
        Assert.Equal("Peso cero", run.InspectConnections().Rows[1].Status);
        Assert.Equal("apagada", Assert.Single(editor.FlowWarnings()).Id);
    }

    [Fact]
    public async Task ClosedValveExplainsTheStallAndCanBeReopened()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        await vm.LoadTemplateAsync("fluidos");
        Assert.True(vm.SelectNode("valvula"));
        vm.Inspector.ValveClosed = true;
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        var run = new Simulador.Engine.NetworkRun(vm.Project.Network);
        run.StartRecording();
        run.RunUntil(50);
        var report = run.InspectConnections();
        Assert.True(report.Stalled);
        Assert.Equal(0, run.CompletedCount);
        Assert.Equal(6, run.GetNodeSnapshot("tanque").Content);
        Assert.Equal("Válvula cerrada", Assert.Single(report.Rows, r => r.To == "valvula").Status);
        Assert.Contains("valvula", report.Detail);
        Assert.Contains(vm.ConnectionIssues(), issue => issue.Id == "valvula");
        vm.UndoCommand.Execute(null);
        Assert.Empty(vm.ConnectionIssues());
        var reopened = await new ProjectRunner().RunAsync(vm.Project);
        Assert.Equal(16, reopened.Snapshot.CompletedCount);
    }

    [Fact]
    public void RoleOnlyEditIsNotLost()
    {
        var editor = EditorDocument.New();
        var id = editor.AddNode(FlowNodeKind.Processor, new(2, 2));
        var original = Assert.IsType<ProcessorNodeDefinition>(editor.Current.Network.Nodes.Single());
        editor.ReplaceNode(original with { Role = StationRole.Inspection });
        Assert.Equal(MachinePreset.Inspection, MachineCatalog.Of(editor.Current.Network.Nodes.Single()));
        Assert.True(editor.Undo());
        Assert.Equal(id, editor.Current.Network.Nodes.Single().Id);
        Assert.Equal(MachinePreset.Simple, MachineCatalog.Of(editor.Current.Network.Nodes.Single()));
    }

    [Fact]
    public async Task ClassroomBottleneckMatchesHandCalculationAndRestarts()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        await vm.BeginLessonAsync();
        for (int i = 0; i < 7; i++) await vm.AdvanceLessonAsync();
        var machine = vm.Project.Network.Nodes.OfType<ProcessorNodeDefinition>().Single();
        Assert.True(vm.SelectNode(machine.Id));
        vm.Inspector.ProcessingTime = "12";
        vm.ApplyCommand.Execute(null);
        vm.Speed = vm.SpeedOptions.Single(s => s.Label == "Máxima");
        for (int repeat = 0; repeat < 2; repeat++)
        {
            await vm.RunForCaptureAsync();
            Assert.False(vm.IsError, vm.Status);
            var end = vm.PlantSnapshot!;
            Assert.Equal(40, end.Time);
            Assert.Equal(3, end.CompletedCount);
            Assert.Equal(1, end.Statistics.WorkInProcess);
            Assert.Equal(1.3, end.Statistics.MeanWorkInProcess, 9);
            Assert.Equal(14, end.Statistics.MeanCompletedTimeInSystem, 9);
            Assert.Equal(2, end.Statistics.MeanCompletedWaitingTime, 9);
            Assert.Equal(.3, end.Nodes.Single(n => n.Kind == FlowNodeKind.Queue).MeanContent, 9);
            Assert.Equal(1, end.Nodes.Single(n => n.Id == machine.Id).Utilization, 9);
            Assert.Contains("Salidas: 3", vm.LessonText);
            vm.RestartCommand.Execute(null);
            Assert.Equal(0, vm.PlantSnapshot!.Time);
            Assert.Equal("Ejecutar", vm.LessonAction);
        }
    }

    [Fact]
    public void InvalidWeightExplainsWhichStationToFix()
    {
        var network = new NetworkDefinition(
            new SourceNodeDefinition("entrada", new(0, 1, 3),
                new RoutingDefinition(RoutingRule.Weighted, new RouteDefinition("fin", 0))),
            new SinkNodeDefinition("fin"));
        var error = Assert.Throws<ArgumentException>(network.Validate);
        Assert.Contains("entrada", error.Message);
        Assert.Contains("peso", error.Message);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
