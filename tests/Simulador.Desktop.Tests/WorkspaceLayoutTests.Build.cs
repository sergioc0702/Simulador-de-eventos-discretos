using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Simulador.Desktop.Controls;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed partial class WorkspaceLayoutTests
{
    [Theory]
    [InlineData(1000, 620)]
    [InlineData(1360, 820)]
    public Task FloatingPanelsKeepDraftsTabsAndDockOnClose(int width, int height) => OnDesktop(() =>
    {
        var window = new MainWindow(TestServices.Projects(), new Dialogs()) { CaptureMode = true,
            Width = width, Height = height, Left = -10000, Top = -10000, ShowActivated = false, ShowInTaskbar = false };
        try
        {
            window.Show();
            window.ShowObjects = window.ShowInspector = true;
            var view = (MainViewModel)window.DataContext;
            view.SelectNode("maquina");
            Flush();
            void Click(string name)
            {
                Control<Button>(window, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Flush();
            }
            Click("FloatExplorer");
            Click("FloatProperties");
            Assert.False(view.Inspector.IsDirty);
            view.Inspector.MachineCapacity = "7";
            var explorer = Window.GetWindow(window.ElementLibrary)!;
            var properties = Window.GetWindow(window.InspectorScroll)!;
            Assert.NotSame(window, explorer);
            Assert.NotSame(window, properties);
            Assert.True(explorer.IsVisible && properties.IsVisible);
            Assert.Equal(0, window.PlantExplorer.ActualWidth);
            window.SetExplorerTab(true);
            Flush();
            Assert.True(window.InventoryPane.IsVisible);
            Assert.True(explorer.IsVisible);
            window.IsPlantFullScreen = true;
            Flush();
            Assert.False(explorer.IsVisible || properties.IsVisible);
            window.IsPlantFullScreen = false;
            Flush();
            Assert.True(explorer.IsVisible && properties.IsVisible);
            view.Mode = EditorMode.Run;
            Flush();
            Assert.False(properties.IsVisible);
            view.Mode = EditorMode.Build;
            Flush();
            Assert.True(properties.IsVisible);
            Assert.Equal("7", view.Inspector.MachineCapacity);
            Assert.False(view.Inspector.IsDirty);
            view.Inspector.MachineCapacity = "8";
            properties.Close();
            Flush();
            Assert.Same(window, Window.GetWindow(window.InspectorScroll));
            Assert.Equal("8", view.Inspector.MachineCapacity);
            Assert.True(view.Inspector.IsDirty);
            window.ShowSettings = true;
            Flush();
            Click("FloatSettings");
            Assert.NotSame(window, Window.GetWindow(window.ProjectSettings));
            window.ResetWorkspace();
            Flush();
            Assert.Empty(window.OwnedWindows.Cast<Window>());
            Assert.Same(window, Window.GetWindow(window.ElementLibrary));
            Assert.Same(window, Window.GetWindow(window.ProjectSettings));
            window.ShowObjects = true;
            Flush();
            Click("FloatExplorer");
            Click("FloatExplorer");
            Assert.Same(window, Window.GetWindow(window.ElementLibrary));
            Click("FloatExplorer");
        }
        finally { window.Close(); }
    });

    [Fact]
    public Task DashboardSwitchesTabsAndExportsStandaloneImages() => OnDesktop(() =>
    {
        var window = new MainWindow(TestServices.Projects(), new Dialogs()) { CaptureMode = true, Width = 1000, Height = 620,
            Left = -10000, Top = -10000, ShowActivated = false, ShowInTaskbar = false };
        try
        {
            window.Show();
            var view = (MainViewModel)window.DataContext;
            view.Mode = EditorMode.Run;
            view.DashboardExpanded = true;
            view.CreateBoard("Uso", "Recursos");
            view.CreateBoard("A & B", "Producción");
            Flush();
            Assert.Equal("A & B", window.BoardSwitcher.SelectedItem);
            Assert.Equal(3, window.BoardItems.Items.Count);
            var html = window.BoardReport();
            Assert.Contains("A &amp; B", html);
            Assert.Equal(3, html.Split("data:image/png;base64,").Length - 1);
            window.BoardSwitcher.SelectedItem = "Uso";
            Flush();
            Assert.Equal("Uso", view.ActiveBoard);
            Assert.Single(window.BoardItems.Items.Cast<object>());
            Assert.True(window.AddDashboardCard.IsVisible);
        }
        finally { window.Close(); }
    });

    [Fact]
    public Task TimeUnitChangesConvertDraftsAndKeepExplicitDurations() => OnDesktop(() =>
    {
        var window = new MainWindow(TestServices.Projects(), new Dialogs()) { CaptureMode = true,
            Left = -10000, Top = -10000, ShowActivated = false, ShowInTaskbar = false };
        try
        {
            window.Show();
            window.ShowInspector = true;
            var view = (MainViewModel)window.DataContext;
            view.SelectNode("maquina");
            Flush();
            var time = Descendants<DurationBox>(window.InspectorScroll).Single(box => box.IsVisible &&
                box.GetBindingExpression(DurationBox.RawProperty)?.ParentBinding.Path.Path == "Inspector.Service.First");
            Assert.Equal("4", time.Text);
            var inherited = (ComboBoxItem)window.ObjectUnit.Items[0];
            foreach (var (unit, label) in new[]
            {
                (DurationUnit.Seconds, "segundos"), (DurationUnit.Minutes, "minutos"),
                (DurationUnit.Hours, "horas"), (DurationUnit.Days, "días")
            })
            {
                view.ProjectUnit = unit;
                Flush();
                Assert.Equal($"Predeterminado ({label})", inherited.Content);
                Assert.Equal(unit, DurationBox.GetUnit(time));
            }
            view.ProjectUnit = DurationUnit.Seconds;
            Flush();
            time.Text = "43200";
            foreach (var index in new[] { 1, 2, 3, 4, 0 })
            {
                window.ObjectUnit.SelectedIndex = index;
                Flush();
                var values = new[] { 43200d, 43200d, 720d, 12d, 0.5d };
                Assert.Equal(values[index].ToString(System.Globalization.CultureInfo.CurrentCulture), time.Text);
                Assert.Equal("43200", view.Inspector.Service.First);
            }
            time.Text = "4";
            view.ProjectUnit = DurationUnit.Minutes;
            Flush();
            Assert.Equal(DurationUnit.Minutes, DurationBox.GetUnit(time));
            Assert.Equal("4", view.Inspector.Service.First);
            time.Text = "5";
            Assert.Equal("300", view.Inspector.Service.First);
            window.ObjectUnit.SelectedIndex = 3;
            Flush();
            Assert.Equal(DurationUnit.Hours, DurationBox.GetUnit(time));
            Assert.Equal("300", view.Inspector.Service.First);
            time.Text = "01:30:00";
            Assert.Equal("5400", view.Inspector.Service.First);
            view.ApplyCommand.Execute(null);
            Assert.Equal(DurationUnit.Hours, view.Project.Network.Nodes.Single(n => n.Id == "maquina").TimeUnit);
            view.SelectNode("entrada");
            Assert.Equal(DurationUnit.Minutes, view.Inspector.EffectiveUnit);
            view.SelectNode("maquina");
            Flush();
            Assert.Equal(DurationUnit.Hours, view.Inspector.EffectiveUnit);
            Assert.Equal("5400", view.Inspector.Service.First);
            view.ClockAsDuration = true;
            view.ApplyProjectCommand.Execute(null);
            Assert.Equal(DurationUnit.Minutes, view.Project.Run.TimeUnit);
            Assert.Equal("t = 00:00:00", view.WorkspaceClockText);
            Assert.Equal("27:00:01", Simulador.Application.DurationDisplay.Clock(97201));
        }
        finally { window.Close(); }
    });

    [Fact]
    public Task ContextInspectorAdvancedEditorSharesTheDraft() => OnDesktop(() =>
    {
        var window = new MainWindow(TestServices.Projects(), new Dialogs()) { CaptureMode = true,
            Left = -10000, Top = -10000, ShowActivated = false, ShowInTaskbar = false };
        try
        {
            window.Show();
            var view = (MainViewModel)window.DataContext;
            window.ShowInspector = true;
            view.SelectNode("maquina");
            view.Inspector.MachineCapacity = "4";
            Flush();
            var opened = false;
            window.Dispatcher.BeginInvoke(new Action(() =>
            {
                foreach (Window child in window.OwnedWindows.Cast<Window>().ToArray())
                {
                    opened = child.Content is DockPanel && child.DataContext == view && window.InspectorTabs.IsVisible;
                    child.Close();
                }
            }));
            window.OpenAdvancedInspector();
            Flush();
            Assert.True(opened);
            Assert.False(Control<ListBox>(window, "InspectorTabs").IsVisible);
            Assert.Equal("4", view.Inspector.MachineCapacity);
            Assert.True(view.Inspector.IsDirty);
        }
        finally { window.Close(); }
    });

    [Theory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public Task ContextInspectorCoversEveryCatalogEntryAndPreservesDrafts(string theme) => OnDesktop(() =>
    {
        var window = new MainWindow(TestServices.Projects(), new Dialogs()) { CaptureMode = true, Left = -10000,
            Top = -10000, ShowActivated = false, ShowInTaskbar = false };
        try
        {
            window.Show();
            window.ShowInspector = true;
            var view = (MainViewModel)window.DataContext;
            var tabs = Control<ListBox>(window, "InspectorTabs");
            window.ApplyAppearance(new(theme));
            int count = 0;
            foreach (var kind in Enum.GetValues<FlowNodeKind>())
            foreach (var preset in Simulador.Application.MachineCatalog.Presets(kind))
            {
                view.AddNode(kind, new Simulador.Application.NodePosition(10, 10), preset);
                Flush();
                var selected = view.Project.Network.Nodes.Single(n => n.Id == view.SelectedNodeId);
                Assert.Equal(kind, Simulador.Application.NodeKinds.Of(selected));
                if (selected is ProcessorNodeDefinition machine)
                    Assert.Equal(preset, Simulador.Application.MachineCatalog.Of(machine));
                Assert.Equal(DurationUnit.Seconds, view.Inspector.EffectiveUnit);
                view.ProjectUnit = DurationUnit.Days;
                Assert.Equal(DurationUnit.Days, view.Inspector.EffectiveUnit);
                view.ProjectUnit = DurationUnit.Seconds;
                Assert.NotNull(view.InspectorPreview);
                Assert.Contains("General", view.InspectorPages);
                Assert.Equal(kind != FlowNodeKind.Waypoint, view.InspectorPages.Contains("Estadísticas"));
                Assert.Equal(view.InspectorPage, tabs.SelectedItem);
                Assert.False(tabs.IsVisible);
                Assert.True(window.InspectorScroll.ExtentHeight > 0);
                Control<ToggleButton>(window, "MoreOptions").IsChecked = true;
                Flush();
                Assert.True(tabs.IsVisible);
                foreach (var page in view.InspectorPages)
                {
                    tabs.SelectedItem = page;
                    Flush();
                    Assert.Equal(page, view.InspectorPage);
                    Assert.True(Control<ScrollViewer>(window, "InspectorScroll").ExtentHeight > 0, $"{kind} {preset} {page}");
                }
                count++;
            }
            Assert.Equal(33, count);
            view.SelectNode("maquina");
            view.Inspector.MachineCapacity = "0";
            Flush();
            Assert.Contains(Descendants<TextBlock>(window.InspectorScroll),
                block => block.IsVisible && block.Text == "Escribe un entero mayor que cero.");
            view.Inspector.MachineCapacity = "5";
            Control<ToggleButton>(window, "MoreOptions").IsChecked = true;
            view.InspectorPage = "Flujo";
            Control<ToggleButton>(window, "MoreOptions").IsChecked = false;
            Assert.Equal("Proceso", view.InspectorPage);
            Assert.Equal("5", view.Inspector.MachineCapacity);
            view.ResetInspector();
            Assert.Equal("1", view.Inspector.MachineCapacity);
            Assert.False(view.Inspector.IsDirty);
        }
        finally { window.ApplyAppearance(new()); window.Close(); }
    });

    [Fact]
    public Task IndustrialLibraryRendersDistinctCachedEquipment() => OnDesktop(() =>
    {
        var images = new HashSet<string>();
        foreach (var kind in new[] { FlowNodeKind.Source, FlowNodeKind.Queue, FlowNodeKind.Sink, FlowNodeKind.Processor,
            FlowNodeKind.Operators, FlowNodeKind.Transporters, FlowNodeKind.Storage, FlowNodeKind.Conveyor })
        {
            var image = Simulador.Desktop.Rendering.EquipmentPreview.Get(kind, Simulador.Application.MachinePreset.Simple);
            Assert.Same(image, Simulador.Desktop.Rendering.EquipmentPreview.Get(kind, Simulador.Application.MachinePreset.Simple));
            Assert.True(image.IsFrozen);
            var bytes = new byte[image.PixelWidth * image.PixelHeight * 4];
            image.CopyPixels(bytes, image.PixelWidth * 4, 0);
            Assert.True(bytes.Count(b => b != 0) > 500);
            Assert.True(images.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes))), kind.ToString());
        }
        foreach (var kind in Enum.GetValues<FlowNodeKind>())
            Assert.True(Rendering.EquipmentPreview.Get(kind, Simulador.Application.MachinePreset.Simple).IsFrozen);
        foreach (var preset in Enum.GetValues<Simulador.Application.MachinePreset>().Skip(1))
        {
            var preview = Rendering.EquipmentPreview.Get(Simulador.Application.MachineCatalog.Kind(preset), preset);
            var bytes = new byte[preview.PixelWidth * preview.PixelHeight * 4];
            preview.CopyPixels(bytes, preview.PixelWidth * 4, 0);
            Assert.True(images.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes))), preset.ToString());
        }
    });

    [Theory]
    [InlineData(1000, 620)]
    [InlineData(1440, 900)]
    public Task WorkspaceMenuKeepsProjectActionsAcrossModes(int width, int height) => OnDesktop(() =>
    {
        var window = new MainWindow(TestServices.Projects(), new Dialogs())
        {
            Width = width, Height = height, Left = -10000, Top = -10000, ShowActivated = false,
            ShowInTaskbar = false, CaptureMode = true
        };
        try
        {
            window.Show();
            Flush();
            var view = Assert.IsType<MainViewModel>(window.DataContext);
            var header = Control<UserControl>(window, "ProjectHeader");
            var menu = Control<Menu>(header, "WorkspaceMenu");
            var ribbon = Control<UserControl>(window, "PlantRibbon");
            Assert.Equal(new[] { "Archivo", "Editar", "Vista", "Modelo", "Datos", "Análisis", "Ayuda" },
                menu.Items.Cast<MenuItem>().Select(m => m.Header));
            Assert.Same(view.SaveCommand, Control<MenuItem>(header, "SaveProject").Command);
            Assert.Same(view.UndoCommand, Control<Button>(ribbon, "UndoTool").Command);
            foreach (var mode in new[] { EditorMode.Build, EditorMode.Run, EditorMode.Analyze })
            {
                view.Mode = mode;
                Flush();
                Assert.True(menu.IsVisible);
                Assert.True(menu.ActualWidth >= menu.Items.Cast<MenuItem>().Sum(i => i.ActualWidth));
                if (mode == EditorMode.Analyze) continue;
                var run = Control<Button>(ribbon, "WorkspaceRunButton");
                Assert.True(run.IsVisible);
                Assert.True(run.TranslatePoint(new Point(run.ActualWidth, 0), window).X <= window.ActualWidth);
                Assert.True(ribbon.ActualHeight < 100, $"Ribbon height {ribbon.ActualHeight}");
            }
            Control<MenuItem>(header, "TablesAction").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Flush();
            Assert.True(view.IsBuildMode && window.ShowSettings);
            Assert.Equal(2, Control<TabControl>(Control<UserControl>(window, "ProjectSettings"), "SettingsTabs").SelectedIndex);
            Control<MenuItem>(header, "DashboardAction").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Flush();
            Assert.True(view.ShowDashboard);
            Assert.True(Control<Button>(window, "AddDashboardCard").IsVisible);
        }
        finally { window.Close(); }
    });

    [Fact]
    public Task IndustrialThemeSuppliesReadableChromeAndVectorTools() => OnDesktop(() =>
    {
        var window = new MainWindow(TestServices.Projects(), new Dialogs()) { CaptureMode = true };
        try
        {
            double Light(string key)
            {
                var color = Assert.IsType<System.Windows.Media.SolidColorBrush>(window.FindResource(key)).Color;
                return .2126 * color.ScR + .7152 * color.ScG + .0722 * color.ScB;
            }
            foreach (var (dark, light) in new[] { ("Header", "HeaderText"), ("DockHeader", "HeaderText"),
                ("Ink", "PanelSurface"), ("MutedInk", "ShellSurface"), ("Accent", "PanelSurface"), ("Header", "RunTint") })
                Assert.True((Light(light) + .05) / (Light(dark) + .05) >= 4.5, dark);
            foreach (var tool in new[] { "Cube", "Save", "Open", "New", "Step", "Reset", "Pause", "Connect" })
                Assert.False(Assert.IsAssignableFrom<System.Windows.Media.Geometry>(window.FindResource("Icon" + tool)).Bounds.IsEmpty);
        }
        finally { window.Close(); }
    });

    [Theory]
    [InlineData(1000, 620)]
    [InlineData(1440, 900)]
    public Task IndicatorsFollowTheViewAndOpenTheMachineChart(int width, int height) => OnDesktop(() =>
    {
        var window = new MainWindow(TestServices.Projects(), new Dialogs())
        {
            Width = width, Height = height, Left = -10000, Top = -10000, ShowActivated = false,
            ShowInTaskbar = false, CaptureMode = true
        };
        try
        {
            window.Show();
            Flush();
            var view = Assert.IsType<MainViewModel>(window.DataContext);
            var task = view.RunForCaptureAsync();
            var elapsed = Stopwatch.StartNew();
            while (!task.IsCompleted && elapsed.Elapsed < TimeSpan.FromSeconds(10)) Flush();
            Assert.True(task.IsCompletedSuccessfully, view.Status);
            view.ShowIndicators = true;
            Assert.True(view.SelectNode("salida"));
            view.TogglePinCommand.Execute(null);
            view.AddCard("Rate");
            Flush();
            Assert.True(Control<Button>(window, "AddDashboardCard").IsVisible);
            Assert.Equal("360/h", Assert.Single(view.CardValues).Value);
            view.DashboardExpanded = false;
            Assert.True(view.SelectNode("maquina"));
            Flush();
            var surface = Control<GraphSurface>(window, "Surface");
            surface.FitToContent();
            Flush();
            Assert.Equal(2, surface.Indicators!.Count);
            Assert.True(surface.ActualHeight > 110);
            view.Is3D = true;
            Flush();
            var space = Control<PlantView3D>(window, "View3D");
            space.FitToContent();
            Flush();
            Assert.True(space.IsVisible);
            Assert.Equal(2, space.Indicators!.Count);
            var overlay = Assert.IsAssignableFrom<FrameworkElement>(space.Children[space.Children.Count - 1]);
            Assert.False(overlay.IsHitTestVisible);
            Assert.False(System.Windows.Media.VisualTreeHelper.GetDrawing(overlay)!.Bounds.IsEmpty);
            var gantt = Descendants<Button>(window).Single(button => Equals(button.Content, "Ver Gantt"));
            Assert.True(gantt.IsVisible && gantt.IsEnabled);
            gantt.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Flush();
            Assert.True(view.IsAnalyzeMode);
            Assert.True(window.Analysis.CourseTab.IsSelected);
            var plot = Assert.IsType<TimelinePlot>(view.CourseCharts.CurrentPage.Graph);
            Assert.Equal("maquina", plot.Rows[0].Id);
        }
        finally { window.Close(); }
    });

    [Fact]
    public void WorkspaceLayoutCanBeRestoredAndDamagedPreferencesUseDefaults()
    {
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            var layout = new WorkspacePreferences(false, true, true, true, false);
            layout.Save(path);
            Assert.Equal(layout, WorkspacePreferences.Load(path));
            System.IO.File.WriteAllText(path, "{");
            Assert.Null(WorkspacePreferences.Load(path));
        }
        finally { System.IO.File.Delete(path); }
    }

    private static void CheckBuildPanels(MainWindow window, MainViewModel view)
    {
        var inspector = Control<Border>(window, "ElementInspector");
        var inspectorFields = Control<ScrollViewer>(window, "InspectorScroll");
        var settings = Control<UserControl>(window, "ProjectSettings");
        var apply = Control<Button>(window, "ApplyProperties");
        Control<ToggleButton>(window, "MoreOptions").IsChecked = true;
        foreach (var (tab, name) in new[] { ("Proceso", "Etapas adicionales"), ("Proceso", "Averías y turnos"),
            ("Recursos", "Operarios"), ("Lógica", "Disparadores") })
        {
            view.InspectorPage = tab;
            Flush();
            Assert.False(Assert.Single(Descendants<Expander>(inspectorFields), section => section.IsVisible && Equals(section.Header, name)).IsExpanded);
        }
        view.InspectorPage = "Proceso";
        Flush();

        var capacity = Descendants<TextBox>(inspectorFields).Single(box =>
            box.GetBindingExpression(TextBox.TextProperty)?.ParentBinding.Path.Path == "Inspector.MachineCapacity");
        capacity.Text = "3";
        TogglePanel(window, "SettingsToggle", true);
        Assert.False(inspector.IsVisible);
        Assert.True(settings.IsVisible);
        var settingsTabs = Assert.IsType<TabControl>(settings.FindName("SettingsTabs"));
        Assert.Equal(new[] { "Corrida", "Parámetros", "Tablas", "Variantes", "Medidas" },
            settingsTabs.Items.Cast<TabItem>().Select(tab => tab.Header));
        settingsTabs.SelectedIndex = 3;
        TogglePanel(window, "InspectorToggle", true);
        Assert.False(settings.IsVisible);
        Assert.True(inspector.IsVisible);
        Assert.Equal("3", capacity.Text);
        Assert.True(view.Inspector.IsDirty);
        apply.Command.Execute(null);
        Assert.Equal(3, view.Project.Network.Nodes.OfType<ProcessorNodeDefinition>()
            .Single(node => node.Id == "maquina").Processor.Capacity);
        TogglePanel(window, "SettingsToggle", true);
        Assert.Equal(3, settingsTabs.SelectedIndex);
        RaiseKey(settingsTabs, Key.Escape);
        Assert.False(settings.IsVisible);
        Assert.Equal("maquina", view.SelectedNodeId);
    }

    private static void CheckBuildAndRun(MainWindow window, MainViewModel view)
    {
        var inspector = Control<Border>(window, "ElementInspector");
        var inspectorFields = Control<ScrollViewer>(window, "InspectorScroll");
        var library = Control<UserControl>(window, "ElementLibrary");
        var pin = Control<ToggleButton>(window, "ExplorerPin");
        var search = Control<TextBox>(library, "ObjectsSearch");
        var connect = Control<Button>(Control<UserControl>(window, "PlantRibbon"), "ConnectButton");
        var plant = Control<GraphSurface>(window, "Surface");
        view.Mode = EditorMode.Build;
        view.SelectAllCommand.Execute(null);
        view.DeleteCommand.Execute(null);
        Assert.Empty(view.Project.Network.Nodes);
        TogglePanel(window, "InventoryToggle", false);
        TogglePanel(window, "ObjectsToggle", true);
        pin.IsChecked = true;
        var nodes = new List<string>();
        foreach (var kind in new[] { "entrada", "cola", "máquina", "salida" })
        {
            search.Text = kind;
            RaiseKey(search, Key.Enter);
            Flush();
            nodes.Add(Assert.IsType<string>(view.SelectedNodeId));
        }
        Assert.Equal(4, view.Project.Network.Nodes.Count);
        TogglePanel(window, "ObjectsToggle", false);
        connect.Command.Execute(null);
        Assert.True(view.IsConnecting);
        for (var i = 1; i < nodes.Count; i++) view.Connect(nodes[i - 1], nodes[i]);
        Assert.Equal(3, view.Project.Network.Nodes.Sum(node => node.Routing.Routes.Count));
        connect.Command.Execute(null);
        Assert.True(plant.SelectionRequest!(nodes[2], false, true));
        Flush();
        Assert.True(inspector.IsVisible);
        Control<ToggleButton>(window, "MoreOptions").IsChecked = true;
        Flush();
        inspectorFields.ScrollToEnd();
        Flush();
        Assert.True(inspectorFields.VerticalOffset > 0);
        Assert.True(plant.SelectionRequest(nodes[0], false, false));
        Flush();
        Assert.Equal(0, inspectorFields.VerticalOffset);
        Assert.True(plant.SelectionRequest(nodes[2], false, false));
        Flush();
        var duration = Descendants<DurationBox>(inspectorFields).Single(box =>
            box.IsVisible && box.GetBindingExpression(DurationBox.RawProperty)?.ParentBinding.Path.Path == "Inspector.Service.First");
        duration.Text = "6";
        var ribbon = Control<UserControl>(window, "PlantRibbon");
        var run = Control<Button>(ribbon, "WorkspaceRunButton");
        Assert.True(run.IsVisible);
        run.Command.Execute(null);
        var timeout = Stopwatch.StartNew();
        while (view.IsBusy && timeout.Elapsed < TimeSpan.FromSeconds(10)) Flush();
        Assert.False(view.IsBusy, view.Status);
        Assert.True(view.IsRunMode, view.Status);
        Assert.True(view.PlantSnapshot?.CompletedCount > 0, view.Status);
        Assert.Equal(new ConstantDistribution(6), view.Project.Network.Nodes.OfType<ProcessorNodeDefinition>()
            .Single().Processor.ProcessingTime);
    }
    private static void CheckDockedWorkspace(MainWindow window, MainViewModel view)
    {
        view.Mode = EditorMode.Build;
        var plant = Control<GraphSurface>(window, "Surface");
        var explorer = Control<Border>(window, "PlantExplorer");
        var inspector = Control<Border>(window, "ElementInspector");
        var ribbon = Control<UserControl>(window, "PlantRibbon");
        var connect = Control<Button>(ribbon, "ConnectButton");
        var prompt = Control<TextBlock>(window, "ConnectionPrompt");
        var diagnostics = Control<Expander>(window, "BuildDiagnostics");
        var issues = Control<ListBox>(window, "BuildIssues");
        window.ShowSettings = window.ShowInspector = window.ShowInventory = window.ShowObjects = false;
        Flush();
        var original = plant.ActualWidth;
        window.ExplorerPinned = false;
        TogglePanel(window, "ObjectsToggle", true);
        Control<ToggleButton>(window, "ExplorerPin").IsChecked = true;
        Flush();
        Assert.True(explorer.IsVisible);
        Assert.True(plant.ActualWidth < original);
        var docked = plant.ActualWidth;
        Control<ToggleButton>(window, "ModelTab").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Flush();
        Assert.Equal(docked, plant.ActualWidth);
        Assert.True(Control<ListBox>(window, "PlantInventory").IsVisible);

        var machine = Assert.Single(view.Project.Network.Nodes.OfType<ProcessorNodeDefinition>());
        var sink = Assert.Single(view.Project.Network.Nodes.OfType<SinkNodeDefinition>());
        view.SelectNode(machine.Id);
        view.Inspector.SelectedRoute = Assert.Single(view.Inspector.Routes);
        view.RemoveRouteCommand.Execute(null);
        view.ApplyCommand.Execute(null);
        diagnostics.IsExpanded = true;
        Flush();
        Assert.Single(issues.Items);
        var locate = Descendants<Button>(issues).Single(button => Equals(button.Content, "Ir al elemento"));
        locate.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Flush();
        Assert.Equal(machine.Id, view.SelectedNodeId);
        Assert.True(inspector.IsVisible);
        view.InspectorPage = "Flujo";
        Flush();
        Assert.Contains(Descendants<Button>(inspector), button => Equals(button.Content,
            Assert.Single(view.Project.Network.Nodes.OfType<QueueNodeDefinition>()).Id));

        connect.Command.Execute(null);
        Flush();
        Assert.True(view.IsConnecting, view.Status);
        Assert.True(plant.IsConnecting);
        Assert.True(plant.AllowEditing);
        Assert.Contains("origen", prompt.Text);
        plant.ChooseConnectionEndpoint(machine.Id);
        Flush();
        Assert.Contains("destino", prompt.Text);
        RaiseKey(window, Key.Escape, Keyboard.PreviewKeyDownEvent);
        Flush();
        Assert.False(view.IsConnecting);
        Assert.False(prompt.IsVisible);
        connect.Command.Execute(null);
        Flush();
        plant.ChooseConnectionEndpoint(machine.Id);
        plant.ChooseConnectionEndpoint(sink.Id);
        Flush();
        Assert.Empty(issues.Items);
        Assert.Equal(sink.Id, Assert.Single(view.Inspector.Routes).TargetId);

        RaiseKey(window, Key.F11, Keyboard.PreviewKeyDownEvent);
        Flush();
        Assert.False(explorer.IsVisible);
        Assert.False(inspector.IsVisible);
        RaiseKey(window, Key.F11, Keyboard.PreviewKeyDownEvent);
        Flush();
        Assert.True(explorer.IsVisible);
        Assert.True(inspector.IsVisible);
        Assert.True(window.ShowInventory);
    }
}
