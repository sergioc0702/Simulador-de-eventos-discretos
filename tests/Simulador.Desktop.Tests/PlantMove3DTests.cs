using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media.Media3D;
using Simulador.Application;
using Simulador.Desktop.Controls;
using Simulador.Desktop.Rendering;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class PlantMove3DTests
{
    [Fact]
    public async Task Perspective_projects_at_the_picked_height_and_rejects_points_outside_the_view()
    {
        await OnSta(() =>
        {
            var camera = new PerspectiveCamera(new(10, 10, 10), new(0, -1, 0), new(0, 0, -1), 90)
            {
                NearPlaneDistance = .1,
                FarPlaneDistance = 100
            };
            var viewport = new Size(200, 100);
            var center = PlantMoveProjection.Intersect(camera, viewport, new(100, 50), 2);
            var right = PlantMoveProjection.Intersect(camera, viewport, new(150, 50), 2);
            Assert.Equal(new NodePosition(10, 10), center);
            Assert.Equal(14, right!.Value.X, 10);
            Assert.Equal(10, right.Value.Y, 10);
            Assert.Null(PlantMoveProjection.Intersect(camera, viewport, new(205, 50), 2));
            Assert.Null(PlantMoveProjection.Intersect(camera, viewport, new(100, 50), 12));
            return Task.CompletedTask;
        });
    }

    [Fact]
    public async Task A_drag_updates_the_same_2d_project_once_and_can_be_undone_and_saved()
    {
        await OnSta(async () =>
        {
            var path = Path.Combine(Path.GetTempPath(), $"planta-3d-{Guid.NewGuid():N}.sim.json");
            try
            {
                var projects = TestServices.Projects();
                var vm = new MainViewModel(new Dialogs(path), projects) { Is3D = true, IsMove3D = true };
                var id = Assert.Single(vm.Project.Network.Nodes.OfType<Simulador.Model.SinkNodeDefinition>()).Id;
                var origin = vm.Project.Layout!.Positions[id];
                var surface = new GraphSurface { DataContext = vm };
                surface.SetBinding(GraphSurface.ProjectProperty, new Binding(nameof(vm.Project)));
                var view = new PlantView3D { DataContext = vm };
                view.SetBinding(PlantView3D.AllowEditingProperty, new Binding(nameof(vm.CanEditPlant)));
                view.SetBinding(PlantView3D.IsMoveToolActiveProperty, new Binding(nameof(vm.IsMove3D)));
                view.SetBinding(PlantView3D.SnapToGridProperty, new Binding(nameof(vm.SnapToGrid)));
                view.SetBinding(PlantView3D.ProjectProperty, new Binding(nameof(vm.Project)));
                view.SetBinding(PlantView3D.SelectedNodeIdProperty, new Binding(nameof(vm.SelectedNodeId)));
                view.SelectionRequest = vm.SelectNode;
                var committed = 0;
                view.MoveRequested += (node, destination) => { committed++; vm.MoveNode(node, destination); };
                view.Measure(new Size(800, 600));
                view.Arrange(new Rect(0, 0, 800, 600));
                view.RebuildNow();
                view.FitTo(new(origin.X - 6, origin.Y - 6, origin.X + 6, origin.Y + 6));
                var start = new Point(400, 300);
                var end = new Point(510, 340);

                Assert.True(view.TryStartObjectMove(start));
                view.PreviewObjectMove(end);
                Assert.Equal(origin, surface.Project!.Layout!.Positions[id]);
                Assert.True(view.CancelObjectMove());
                Assert.Equal(origin, surface.Project.Layout.Positions[id]);

                Assert.True(view.TryStartObjectMove(start));
                view.PreviewObjectMove(end);
                view.FinishObjectMove(new Point(-10, -10));
                Assert.Equal(0, committed);
                Assert.Equal(origin, surface.Project.Layout.Positions[id]);

                Assert.True(view.TryStartObjectMove(start));
                view.FinishObjectMove(end);
                Assert.Equal(1, committed);
                var moved = surface.Project.Layout.Positions[id];
                Assert.NotEqual(origin, moved);
                Assert.Equal(Math.Round(moved.X * 2), moved.X * 2);
                Assert.Equal(Math.Round(moved.Y * 2), moved.Y * 2);
                vm.UndoCommand.Execute(null);
                Assert.Equal(origin, surface.Project.Layout.Positions[id]);
                vm.RedoCommand.Execute(null);
                Assert.Equal(moved, surface.Project.Layout.Positions[id]);

                await projects.SaveAsync(path, vm.Project);
                var saved = await projects.OpenAsync(path);
                Assert.Equal(moved, saved.Layout!.Positions[id]);

                vm.Mode = EditorMode.Run;
                Assert.False(view.AllowEditing);
                Assert.False(view.IsMoveToolActive);
                Assert.False(view.TryStartObjectMove(start));
            }
            finally { File.Delete(path); }
        });
    }

    [Fact]
    public Task Palette_projects_all_entries_and_connections_share_history() => OnSta(() =>
    {
        var vm = new MainViewModel(new Dialogs(""), TestServices.Projects()) { Is3D = true };
        var view = new PlantView3D { Project = vm.Project, AllowEditing = true };
        view.Measure(new Size(800, 600));
        view.Arrange(new Rect(0, 0, 800, 600));
        view.RebuildNow();
        view.FitTo(new(30, 30, 50, 50));
        var center = new Point(400, 300);
        Assert.Equal(new NodePosition(40, 40), view.NextPlacement());
        Assert.Null(view.Placement(new(-1, 20)));
        view.AddRequested += vm.AddNode;
        var initial = vm.Project.Network.Nodes.Count;
        var count = 0;
        foreach (var kind in Enum.GetValues<FlowNodeKind>())
        foreach (var preset in kind == FlowNodeKind.Processor ? Enum.GetValues<MachinePreset>() : new[] { MachinePreset.Simple })
        {
            var data = new DataObject(GraphSurface.NodeDragFormat, (kind, preset));
            Assert.True(view.PlaceItem(data, center, false));
            Assert.Equal(initial, vm.Project.Network.Nodes.Count);
            Assert.True(view.PlaceItem(data, center, true));
            var node = vm.Project.Network.Nodes.Single(n => n.Id == vm.SelectedNodeId);
            Assert.Equal(kind, NodeKinds.Of(node));
            if (node is ProcessorNodeDefinition machine) Assert.Equal(preset, MachineCatalog.Of(machine));
            Assert.Equal(new NodePosition(40, 40), vm.Project.Layout!.Positions[node.Id]);
            vm.UndoCommand.Execute(null);
            Assert.Equal(initial, vm.Project.Network.Nodes.Count);
            count++;
        }
        Assert.Equal(27, count);
        var graph = new GraphSurface { Project = vm.Project, AllowEditing = true, IsConnecting = true };
        graph.ConnectionRequested += vm.Connect;
        graph.ConnectionOriginChanged += view.SetRouteOrigin;
        view.EndpointRequested += graph.ChooseConnectionEndpoint;
        view.IsConnecting = true;
        Assert.Null(view.Placement(center));
        void Pick(string id)
        {
            var pos = vm.Project.Layout!.Positions[id];
            view.FitTo(new(pos.X - 6, pos.Y - 6, pos.X + 6, pos.Y + 6));
            view.ChooseEndpoint(center);
        }
        Pick("cola");
        Assert.Contains("destino", graph.ConnectionInstruction);
        Pick("salida");
        Assert.Contains(vm.Project.Network.Nodes.Single(n => n.Id == "cola").Routing.Routes, r => r.TargetId == "salida");
        vm.UndoCommand.Execute(null);
        Assert.DoesNotContain(vm.Project.Network.Nodes.Single(n => n.Id == "cola").Routing.Routes, r => r.TargetId == "salida");
        view.IsConnecting = false;
        view.AllowEditing = false;
        Assert.Null(view.Placement(center));
        return Task.CompletedTask;
    });

    private static Task OnSta(Func<Task> action)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
            dispatcher.InvokeAsync(async () =>
            {
                try { await action(); completion.SetResult(); }
                catch (Exception error) { completion.SetException(error); }
                finally { dispatcher.InvokeShutdown(); }
            });
            System.Windows.Threading.Dispatcher.Run();
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }

    private sealed class Dialogs(string path) : IWindowDialogs
    {
        public string? Open() => path;
        public string? Save(string? currentPath) => path;
        public SaveChoice Unsaved() => SaveChoice.Discard;
    }
}
