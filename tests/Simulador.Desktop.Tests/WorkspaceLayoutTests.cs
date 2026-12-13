using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Simulador.Desktop.Controls;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

// Application resources belong to this dispatcher. Other STA tests create their own visual trees.
[CollectionDefinition("WPF workspace", DisableParallelization = true)]
public sealed class WorkspaceCollection { }

[Collection("WPF workspace")]
public sealed partial class WorkspaceLayoutTests(DesktopDispatcher desktop) : IClassFixture<DesktopDispatcher>
{
    private Task OnDesktop(Action check) => desktop.InvokeAsync(check);

    [Fact]
    public Task AuditBothViewsAtTheSameSimulationTime() => OnDesktop(() =>
    {
        var sample = System.IO.Path.Combine(AppContext.BaseDirectory, "auditoria-33.sim.json");
        var project = Task.Run(() => TestServices.Projects().OpenAsync(sample)).GetAwaiter().GetResult();
        var run = new Simulador.Engine.NetworkRun(project.Network, positions: project.Layout!.Positions
            .ToDictionary(p => p.Key, p => new PlantPoint(p.Value.X, p.Value.Y)));
        run.RunUntil(12);
        var snapshot = run.GetSnapshot();
        var motion = run.GetMotion();
        var view = new PlantView3D { Project = project, Snapshot = snapshot, Motion = motion };
        var host = new Window { Content = view, Width = 1000, Height = 620, ShowInTaskbar = false, Left = -10000 };
        host.Show();
        try
        {
            view.RebuildNow();
            foreach (var node in project.Network.Nodes)
            {
                view.SelectedNodeId = node.Id;
                var state = snapshot.Nodes.Single(n => n.Id == node.Id);
                var work = motion.Work.FirstOrDefault(m => m.NodeId == node.Id);
                var status = GraphSurface.Status(node, Simulador.Application.NodeKinds.Of(node), state, work);
                var label = Simulador.Application.MachineCatalog.Name(node);
                Assert.Contains(Descendants<TextBlock>(view), t => t.Text == $"{label} · {status}");
            }
        }
        finally { host.Close(); }
    });

    [Fact]
    public Task IdleLayerSurvivesTimingEditsButNotMovementOrSimulation() => OnDesktop(() =>
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        var view = new PlantView3D { Project = vm.Project };
        var host = new Window { Content = view, Width = 640, Height = 480, ShowInTaskbar = false, Left = -10000 };
        host.Show();
        try
        {
            Flush();
            var viewport = Assert.Single(Descendants<Viewport3D>(view));
            var layer = Assert.IsType<System.Windows.Media.Media3D.ModelVisual3D>(viewport.Children[3]);
            var original = layer.Content;
            Assert.NotNull(original);
            vm.SelectNode("maquina");
            vm.Inspector.ProcessingTime = "12";
            vm.ApplyCommand.Execute(null);
            Assert.False(vm.IsError, vm.Status);
            view.Project = vm.Project;
            Flush();
            Assert.Same(original, layer.Content);
            vm.MoveNode("maquina", new(45, 5));
            view.Project = vm.Project;
            Flush();
            Assert.NotSame(original, layer.Content);
            var idle = layer.Content;
            var run = new Simulador.Engine.NetworkRun(vm.Project.Network);
            run.RunUntil(1);
            view.Snapshot = run.GetSnapshot();
            Flush();
            var running = layer.Content;
            Assert.NotSame(idle, running);
            run.RunUntil(2);
            view.Snapshot = run.GetSnapshot();
            view.Motion = run.GetMotion();
            Flush();
            Assert.Same(running, layer.Content);
            run.RunUntil(11);
            view.Snapshot = run.GetSnapshot();
            view.Motion = run.GetMotion();
            Flush();
            Assert.NotSame(running, layer.Content);
            running = layer.Content;
            view.Snapshot = null;
            Flush();
            Assert.NotSame(running, layer.Content);
        }
        finally { host.Close(); }
    });

    [Theory]
    [InlineData("valve", "Válvula")]
    [InlineData("peaton", "Senda peatonal")]
    [InlineData("tank", "Tanque")]
    [InlineData("fluido tuberia", "Tubería")]
    [InlineData("robot", "Robot industrial")]
    public Task FindSpecializedEquipmentFromKeyboard(string query, string expected) => OnDesktop(() =>
    {
        var palette = new PlantObjectPalette();
        var view = new MainViewModel(new Dialogs(), TestServices.Projects());
        palette.AddRequested += (kind, preset) => view.AddNode(kind, new(50, 50), preset);
        var host = new Window { Content = palette, Width = 230, Height = 480, ShowInTaskbar = false, Left = -10000 };
        host.Show();
        try
        {
            var search = Assert.IsType<TextBox>(palette.FindName("ObjectsSearch"));
            search.Text = query;
            RaiseKey(search, Key.Enter);
            Assert.Equal(expected, view.PlantItems[^1].Role);
            RaiseKey(search, Key.Escape);
            Assert.Empty(search.Text);
        }
        finally { host.Close(); }
    });

    [Fact]
    public Task CompactWindowKeepsThePlantAndItsToolsReachable() => OnDesktop(CheckCompactWindow);

    private static void CheckCompactWindow()
    {
        var projects = TestServices.Projects();
        var window = new MainWindow(projects, new Dialogs())
        {
            Width = 1000, Height = 620, Left = -10000, Top = -10000, ShowActivated = false,
            ShowInTaskbar = false, CaptureMode = true
        };
        var view = Assert.IsType<MainViewModel>(window.DataContext);
        try
        {
            window.Show();
            Flush();
            var ribbon = Find<FrameworkElement>("PlantRibbon");
            var plant = Find<GraphSurface>("Surface");
            var library = Find<FrameworkElement>("ElementLibrary");
            var inventory = Find<ListBox>("PlantInventory");
            var inspector = Find<Border>("ElementInspector");
            var inspectorFields = Find<ScrollViewer>("InspectorScroll");
            var results = Control<TabControl>(window.Analysis, "ResultTabs");

            CheckProcessCanvas(window, view);
            var width = plant.ActualWidth;
            Assert.True(width >= ribbon.ActualWidth - 24);
            Assert.False(library.IsVisible);
            Assert.False(inventory.IsVisible);
            Assert.False(inspector.IsVisible);
            Assert.Null(inventory.ItemsSource);
            Assert.Null(inspectorFields.DataContext);

            var add = Toggle("ObjectsToggle", true);
            Assert.True(library.IsVisible);
            Assert.Equal(width, plant.ActualWidth);
            var search = Assert.IsType<TextBox>(library.FindName("ObjectsSearch"));
            var pin = Find<ToggleButton>("ExplorerPin");
            var count = view.Project.Network.Nodes.Count;
            search.Text = "xyzz";
            RaiseKey(search, Key.Enter);
            Assert.Equal(count, view.Project.Network.Nodes.Count);
            Assert.True(library.IsVisible);

            search.Text = "maquina";
            RaiseKey(search, Key.Enter);
            Flush();
            Assert.Equal(count + 1, view.Project.Network.Nodes.Count);
            Assert.IsType<ProcessorNodeDefinition>(view.Project.Network.Nodes[^1]);
            Assert.False(library.IsVisible);
            Assert.False(add.IsChecked);

            Toggle("ObjectsToggle", true);
            pin.IsChecked = true;
            search.Text = "cola";
            RaiseKey(search, Key.Enter);
            Flush();
            Assert.True(library.IsVisible);
            Assert.IsType<QueueNodeDefinition>(view.Project.Network.Nodes[^1]);

            Toggle("InventoryToggle", true);
            Assert.False(library.IsVisible);
            Assert.True(inventory.IsVisible);
            Assert.Same(view.PlantItems, inventory.ItemsSource);
            Assert.True(plant.ActualWidth < width);
            var dockedWidth = plant.ActualWidth;
            var prior = view.SelectedNodeId;
            Find<TextBox>("InventorySearch").Text = "MAQUINA";
            Flush();
            Assert.Equal(prior, view.SelectedNodeId);
            Assert.All(inventory.Items.Cast<PlantItem>(), item => Assert.Equal(FlowNodeKind.Processor, item.Kind));
            var centered = false;
            plant.ZoomChanged += _ => centered = true;
            inventory.SetCurrentValue(Selector.SelectedValueProperty, "maquina");
            Flush();
            Assert.Equal("maquina", view.SelectedNodeId);
            Assert.True(centered);

            Toggle("InspectorToggle", true);
            Assert.True(inspector.IsVisible);
            Assert.Same(view, inspectorFields.DataContext);
            view.Inspector.ProcessingTime = "21";
            var apply = Find<Button>("ApplyProperties");
            Assert.True(apply.IsVisible);
            Assert.NotNull(apply.Command);
            apply.Command.Execute(apply.CommandParameter);
            Assert.False(view.Inspector.IsDirty);
            Assert.False(view.IsError, view.Status);
            Assert.Equal("21", view.Inspector.ProcessingTime);
            CheckFitDialog(window, view, inspectorFields);
            apply.Command.Execute(apply.CommandParameter);
            Assert.False(view.Inspector.IsDirty);
            Assert.False(view.IsError, view.Status);
            Assert.IsNotType<ConstantDistribution>(view.Project.Network.Nodes.OfType<ProcessorNodeDefinition>()
                .Single(node => node.Id == "maquina").Processor.ProcessingTime);
            CheckBuildPanels(window, view);
            var connect = Assert.IsType<Button>(ribbon.FindName("ConnectButton"));
            Assert.Same(view.ConnectCommand, connect.Command);
            Assert.True(connect.IsVisible);
            Assert.True(ribbon.ActualHeight < 83, $"La cinta ocupa {ribbon.ActualHeight} DIP.");
            Flush();
            Assert.Equal(dockedWidth, plant.ActualWidth);

            RaiseKey(window, Key.F11, Keyboard.PreviewKeyDownEvent);
            Flush();
            Assert.Equal(WindowStyle.None, window.WindowStyle);
            Assert.Equal(WindowState.Maximized, window.WindowState);
            Assert.False(Find<FrameworkElement>("ProjectHeader").IsVisible);
            Assert.False(inspector.IsVisible);
            Assert.True(ribbon.IsVisible);
            Assert.True(Assert.IsType<Button>(ribbon.FindName("WorkspaceRunButton")).IsVisible);
            RaiseKey(window, Key.Escape, Keyboard.PreviewKeyDownEvent);
            Flush();
            Assert.Equal(WindowStyle.SingleBorderWindow, window.WindowStyle);
            Assert.Equal(WindowState.Normal, window.WindowState);
            Assert.Equal(ResizeMode.CanResize, window.ResizeMode);
            Assert.True(Find<FrameworkElement>("ProjectHeader").IsVisible);
            Assert.Equal(dockedWidth, plant.ActualWidth);

            var move3D = Assert.IsType<ToggleButton>(ribbon.FindName("Move3DToggle"));
            Assert.False(move3D.IsVisible);
            view.Is3D = true;
            Flush();
            Assert.True(move3D.IsVisible);
            move3D.SetCurrentValue(ToggleButton.IsCheckedProperty, true);
            Flush();
            Assert.True(view.IsMove3D);
            Assert.True(Find<PlantView3D>("View3D").IsMoveToolActive);
            view.Is3D = false;
            Flush();
            Assert.False(view.IsMove3D);

            view.Mode = EditorMode.Run;
            Flush();
            Assert.True(ribbon.IsVisible);
            Assert.True(plant.IsVisible);
            Assert.False(library.IsVisible);

            view.Mode = EditorMode.Analyze;
            Flush();
            Assert.False(ribbon.IsVisible);
            Assert.False(plant.IsVisible);
            Assert.True(results.IsVisible);
            var prompt = Control<TextBlock>(window.Analysis, "EmptyActiveResults");
            results.SelectedItem = Control<TabItem>(window.Analysis, "ExperimentsTab");
            Flush();
            Assert.False(prompt.IsVisible);
            RaiseKey(window, Key.F11, Keyboard.PreviewKeyDownEvent);
            Assert.Equal(WindowState.Normal, window.WindowState);

            CheckBuildAndRun(window, view);
            CheckDockedWorkspace(window, view);
        }
        finally { window.Close(); }

        T Find<T>(string name) where T : DependencyObject => Control<T>(window, name);
        ToggleButton Toggle(string name, bool value) => TogglePanel(window, name, value);
    }

    private static T Control<T>(FrameworkElement root, string name) where T : DependencyObject =>
        Assert.IsAssignableFrom<T>(root.FindName(name));

    private static ToggleButton TogglePanel(MainWindow window, string name, bool value)
    {
        var button = Control<ToggleButton>(Control<UserControl>(window, "PlantRibbon"), name);
        button.SetCurrentValue(ToggleButton.IsCheckedProperty, value);
        Flush();
        return button;
    }

    private static void RaiseKey(UIElement target, Key key, RoutedEvent? routedEvent = null)
    {
        var source = Assert.IsAssignableFrom<PresentationSource>(PresentationSource.FromVisual(target));
        target.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, key)
        {
            RoutedEvent = routedEvent ?? Keyboard.KeyDownEvent
        });
    }

    private static void CheckProcessCanvas(Window owner, MainViewModel view)
    {
        var canvas = new ProcessCanvasWindow(view) { Owner = owner, ShowInTaskbar = false, ShowActivated = false,
            WindowStartupLocation = WindowStartupLocation.Manual, Left = -10000, Top = -10000 };
        Exception? error = null;
        canvas.ContentRendered += (_, _) =>
        {
            try
            {
                void Click(string name) => Assert.IsType<Button>(canvas.FindName(name)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Click("AddFlowButton");
                Click("AddDelayButton");
                Flush();
                var cards = Assert.IsType<ListBox>(canvas.FindName("Cards"));
                Assert.IsType<ProcessCardDraft>(Assert.Single(cards.Items.Cast<object>()));
                Click("ApplyButton");
            }
            catch (Exception caught) { error = caught; }
            finally { if (canvas.IsVisible) canvas.Close(); }
        };
        var applied = canvas.ShowDialog();
        Assert.Null(error);
        Assert.True(applied);
        Assert.Equal(new ProcessDelay(1), Assert.Single(Assert.Single(view.Project.ProcessFlows).Activities));
        view.UndoCommand.Execute(null);
        Assert.Empty(view.Project.ProcessFlows);
    }

    /// <summary>«Ajustar a datos…» under the machine time opens the fitting window, which fills that editor and closes.</summary>
    private static void CheckFitDialog(MainWindow window, MainViewModel view, ScrollViewer fields)
    {
        view.AdvancedInspector = true;
        Flush();
        var button = Descendants<Button>(fields).First(candidate =>
            Equals(candidate.Content, "Ajustar a datos…") && ReferenceEquals(candidate.DataContext, view.Inspector.Service) && candidate.IsVisible);
        DistributionFitWindow? dialog = null;
        Exception? failure = null;
        window.Dispatcher.BeginInvoke(() =>
        {
            try
            {
                dialog = System.Windows.Application.Current.Windows.OfType<DistributionFitWindow>().Single();
                Assert.True(dialog.IsVisible);
                Assert.Same(window, dialog.Owner);
                var fit = Assert.IsType<DistributionFitViewModel>(dialog.DataContext);
                fit.Data = "1,2 3,4 2,2 5,1 0,8 2,9 4,4 1,7 2,6 3,3";
                var fitting = fit.FitAsync();
                var frame = new DispatcherFrame();
                fitting.ContinueWith(_ => frame.Continue = false, TaskScheduler.FromCurrentSynchronizationContext());
                Dispatcher.PushFrame(frame);
                fitting.GetAwaiter().GetResult();
                Flush();
                var grid = Assert.IsType<DataGrid>(dialog.FindName("Candidates"));
                Assert.Equal(fit.Rows.Count, grid.Items.Count);
                Assert.Same(fit.Selected, grid.SelectedItem);
                Assert.True(Assert.IsType<FitChart>(dialog.FindName("Chart")).ActualWidth > 300);
                var use = Assert.IsType<Button>(dialog.FindName("UseButton"));
                Assert.True(use.IsEnabled);
                use.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
            }
            catch (Exception error)
            {
                failure = error;
                dialog?.Close();
            }
        }, DispatcherPriority.Background);
        button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        if (failure is not null) ExceptionDispatchInfo.Throw(failure);
        Assert.NotNull(dialog);
        Assert.False(dialog.IsVisible);
        Assert.True(view.Inspector.IsDirty);
        Assert.NotEqual(DistributionType.Constant, view.Inspector.Service.Type.Value);
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match) yield return match;
            foreach (var nested in Descendants<T>(child)) yield return nested;
        }
    }

    private static void Flush() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Background);

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Discard;
    }
}
