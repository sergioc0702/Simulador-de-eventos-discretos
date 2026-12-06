using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using Simulador.Desktop.Controls;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;
using Xunit.Abstractions;

namespace Simulador.Desktop.Tests;

public sealed class PlantEditingMeasurementTests(ITestOutputHelper output)
{
    [Fact]
    public async Task BuildTwentyLinesThroughEditorCommands()
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                Measure();
                completion.SetResult();
            }
            catch (Exception error) { completion.SetException(error); }
            finally { Dispatcher.CurrentDispatcher.InvokeShutdown(); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        await completion.Task;
    }

    private void Measure()
    {
        var mode = Environment.GetEnvironmentVariable("SIMULADOR_MEDIR_EDICION");
        var profile = Environment.GetEnvironmentVariable("SIMULADOR_PERFIL_EDICION");
        var projects = TestServices.Projects();
        MainViewModel vm;
        MainWindow? window = null;
        ListBox? list = null;
        try
        {
            if (mode is "2D" or "3D")
            {
                new App().InitializeComponent();
                window = new MainWindow(projects, new Dialogs())
                {
                    CaptureMode = true, ShowActivated = false, ShowInTaskbar = false,
                    Left = -10000, Top = -10000
                };
                vm = (MainViewModel)window.DataContext;
                vm.Is3D = mode == "3D";
                window.Show();
                FlushWpf();
                list = Descendants(window).OfType<ListBox>().Single(item => AutomationProperties.GetName(item) == "Elementos en la planta");
                switch (profile)
                {
                    case "lista": list.ItemsSource = null; break;
                    case "inspector": ((FrameworkElement)window.FindName("InspectorScroll")).DataContext = null; break;
                    case "plano": BindingOperations.ClearBinding((GraphSurface)window.FindName("Surface"), GraphSurface.ProjectProperty); break;
                    case "escena": BindingOperations.ClearBinding((PlantView3D)window.FindName("View3D"), PlantView3D.ProjectProperty); break;
                }
                if (mode == "3D" && Environment.GetEnvironmentVariable("SIMULADOR_COMPROBAR_REFRESCO_3D") == "1")
                {
                    var view = (PlantView3D)window.FindName("View3D");
                    var viewport = Descendants(view).OfType<Viewport3D>().Single();
                    var fixedLayer = (System.Windows.Media.Media3D.ModelVisual3D)viewport.Children[2];
                    var original = fixedLayer.Content;
                    Assert.NotNull(original);
                    vm.MoveNode("maquina", new(45, 5));
                    vm.MoveNode("maquina", new(50, 5));
                    Assert.Same(original, fixedLayer.Content);
                    FlushWpf();
                    Assert.NotSame(original, fixedLayer.Content);
                }
            }
            else vm = new MainViewModel(new Dialogs(), projects);

            vm.NewCommand.Execute(null);
            Assert.Empty(vm.Project.Network.Nodes);
            if (window is not null) FlushWpf();
            var kinds = new[] { FlowNodeKind.Source, FlowNodeKind.Queue, FlowNodeKind.Conveyor,
                FlowNodeKind.Storage, FlowNodeKind.Processor, FlowNodeKind.Sink };
            var positions = new double[] { 3, 8, 16, 28, 37, 43 };
            var add = new Stopwatch();
            var apply = new Stopwatch();
            var connect = new Stopwatch();
            var refresh = new Stopwatch();
            var total = Stopwatch.StartNew();
            for (var line = 1; line <= 20; line++)
            {
                var ids = new string[kinds.Length];
                for (var i = 0; i < kinds.Length; i++)
                {
                    add.Start();
                    vm.AddNode(kinds[i], new(positions[i], line * 6));
                    add.Stop();
                    ids[i] = Assert.IsType<string>(vm.SelectedNodeId);

                    apply.Start();
                    switch (kinds[i])
                    {
                        case FlowNodeKind.Source: vm.Inspector.Count = "100000"; break;
                        case FlowNodeKind.Conveyor: vm.Inspector.BeltLength = "9"; break;
                        case FlowNodeKind.Storage: vm.Inspector.StorageBays = "10"; break;
                        case FlowNodeKind.Processor: vm.Inspector.ProcessingTime = "30"; break;
                    }
                    vm.ApplyCommand.Execute(null);
                    apply.Stop();
                    RefreshWindow();

                    if (i == 0) continue;
                    connect.Start();
                    vm.Connect(ids[i - 1], ids[i]);
                    connect.Stop();
                    RefreshWindow();
                }
            }
            total.Stop();
            Assert.False(vm.IsError, vm.Status);
            Assert.Equal(120, vm.Project.Network.Nodes.Count);
            Assert.Equal(100, vm.Project.Network.Nodes.Sum(node => node.Routing.Routes.Count));
            Assert.Equal(20, vm.Project.Network.Nodes.OfType<ProcessorNodeDefinition>()
                .Count(node => node.Processor.ProcessingTime == 30));
            output.WriteLine(string.Create(CultureInfo.InvariantCulture,
                $"Armado ({mode ?? "sin ventana"}): {total.Elapsed.TotalMilliseconds:F2} ms. Agregar: {add.Elapsed.TotalMilliseconds:F2} ms. Inspector y aplicar: {apply.Elapsed.TotalMilliseconds:F2} ms. Conectar: {connect.Elapsed.TotalMilliseconds:F2} ms. Actualizar WPF: {refresh.Elapsed.TotalMilliseconds:F2} ms."));
            if (list is not null)
            {
                window!.ShowInventory = true;
                FlushWpf();
                output.WriteLine($"Filas realizadas: {Descendants(list).OfType<ListBoxItem>().Count()} de {list.Items.Count}.");
                if (profile != "lista")
                {
                    Assert.Equal(120, list.Items.Count);
                    Assert.Equal(vm.SelectedNodeId, list.SelectedValue);
                }
            }

            void RefreshWindow()
            {
                if (window is null) return;
                refresh.Start();
                FlushWpf();
                refresh.Stop();
            }
        }
        finally { window?.Close(); }
    }

    private static void FlushWpf() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.Background);

    private static IEnumerable<DependencyObject> Descendants(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            yield return child;
            foreach (var descendant in Descendants(child)) yield return descendant;
        }
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Discard;
    }
}
