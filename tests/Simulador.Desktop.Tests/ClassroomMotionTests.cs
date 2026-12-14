using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Simulador.Desktop.ViewModels;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed partial class WorkspaceLayoutTests
{
    private static SimulationProject TeachingPlant(int size)
    {
        var editor = EditorDocument.New();
        for (int row = 0; row < size / 5; row++)
        {
            double y = 3 + row * 4;
            var input = editor.AddNode(FlowNodeKind.Source, new(3, y), MachinePreset.People);
            var path = editor.AddNode(FlowNodeKind.Conveyor, new(11, y), MachinePreset.Walkway);
            var queue = editor.AddNode(FlowNodeKind.Queue, new(19, y));
            var machine = editor.AddNode(FlowNodeKind.Processor, new(24, y));
            var output = editor.AddNode(FlowNodeKind.Sink, new(29, y));
            editor.Connect(input, path);
            editor.Connect(path, queue);
            editor.Connect(queue, machine);
            editor.Connect(machine, output);
        }
        return editor.Current;
    }

    [Fact]
    public Task ClassroomMotion() => OnDesktop(() =>
    {
        var report = Environment.GetEnvironmentVariable("SIMULADOR_MEDICION");
        var measure = !string.IsNullOrWhiteSpace(report);
        var window = new MainWindow(TestServices.Projects(), new Dialogs())
        {
            CaptureMode = true, ShowActivated = false, Width = 1000, Height = 620,
            Left = measure ? 40 : -10000, ShowInTaskbar = measure
        };
        window.Show();
        if (measure && Environment.GetEnvironmentVariable("SIMULADOR_SOFTWARE") == "1")
            ((System.Windows.Interop.HwndSource)PresentationSource.FromVisual(window)).CompositionTarget.RenderMode =
                System.Windows.Interop.RenderMode.SoftwareOnly;
        try
        {
            var vm = (MainViewModel)window.DataContext;
            var scale = measure && Environment.GetEnvironmentVariable("SIMULADOR_ESCALA") == "1";
            var startup = scale && Environment.GetEnvironmentVariable("SIMULADOR_INICIO") == "1";
            foreach (int size in startup ? new[] { 10, 10 } : scale ? new[] { 10, 25, 50, 100 } : new[] { 3 })
            foreach (bool three in new[] { false, true })
            {
                if (scale) vm.AdoptForCapture(TeachingPlant(size));
                else Pump(vm.LoadTemplateAsync("personas"));
                vm.Is3D = three;
                vm.Speed = vm.SpeedOptions.Single(s => s.Factor == (scale ? 2 : 1));
                vm.StopAt = measure ? (scale ? "12" : "6") : "1";
                var task = vm.RunForCaptureAsync();
                Flush();
                window.Surface.FitToContent();
                window.View3D.FitToContent();
                var plan = window.Surface.CapturePlanView("Base");
                var clock = Stopwatch.StartNew();
                var samples = new List<double>();
                var updates = new List<double>();
                var previous = -1d;
                var lastFrame = TimeSpan.MinValue;
                double angle = 0;
                var overviewFrames = 0;
                void Render(object? sender, EventArgs e)
                {
                    var stamp = ((RenderingEventArgs)e).RenderingTime;
                    if (stamp == lastFrame) return;
                    lastFrame = stamp;
                    var ms = clock.Elapsed.TotalMilliseconds;
                    var wave = Math.Sin(ms / 850);
                    if (three)
                    {
                        window.View3D.Orbit(25 * wave - angle, 0);
                        angle = 25 * wave;
                    }
                    else window.Surface.RestorePlanView(plan with { Zoom = plan.Zoom * (1 + .12 * wave) });
                    if (!startup && ms < 750) return;
                    if (three && window.View3D.UsingOverview) overviewFrames++;
                    samples.Add(ms);
                    if (vm.PlantMotion is { } motion && motion.Time != previous)
                    {
                        updates.Add(ms);
                        previous = motion.Time;
                    }
                }
                CompositionTarget.Rendering += Render;
                try { Pump(task); }
                finally { CompositionTarget.Rendering -= Render; }
                Assert.Equal(measure ? (scale ? 12 : 6) : 1, vm.PlantSnapshot!.Time);
                Assert.True(vm.IsPaused, vm.Status);
                if (!measure) continue;
                Assert.True(updates.Count > 1, vm.Status);
                var gaps = updates.Zip(updates.Skip(1), (a,b) => b - a).Order().ToArray();
                double Rate(List<double> times) => (times.Count - 1) * 1000 / (times[^1] - times[0]);
                File.AppendAllText(report!,
                    FormattableString.Invariant($"{size} objetos, {(three ? 3 : 2)}D: {Rate(samples):F1} cuadros/s, {Rate(updates):F1} cambios/s, p95 {gaps[(int)(.95 * (gaps.Length - 1))]:F1} ms, max {gaps[^1]:F1} ms, >50ms {gaps.Count(g => g > 50)}, vista ligera {overviewFrames}/{samples.Count}\n"));
            }
        }
        finally { window.Close(); }

        static void Pump(Task task)
        {
            var frame = new DispatcherFrame();
            task.GetAwaiter().OnCompleted(() => frame.Continue = false);
            Dispatcher.PushFrame(frame);
            task.GetAwaiter().GetResult();
        }
    });
}
