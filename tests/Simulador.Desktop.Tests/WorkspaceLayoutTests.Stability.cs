using System.IO;
using System.Windows.Threading;
using Simulador.Desktop.ViewModels;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed partial class WorkspaceLayoutTests
{
    [Fact]
    public Task ClassroomProjectsSurviveViewSwitchesAndReplay() => OnDesktop(() =>
    {
        var projects = TestServices.Projects();
        var window = new MainWindow(projects, new Dialogs())
        {
            CaptureMode = true, ShowActivated = false, ShowInTaskbar = false,
            Left = -10000, Width = 1000, Height = 620
        };
        window.Show();
        try
        {
            var vm = (MainViewModel)window.DataContext;
            var files = Directory.GetFiles(AppContext.BaseDirectory, "rc151-*.sim.json")
                .Append(Path.Combine(AppContext.BaseDirectory, "fluidos.sim.json")).ToArray();
            Assert.Equal(10, files.Length);
            foreach (var file in files)
            {
                var opened = projects.OpenAsync(file);
                Wait(opened);
                var project = opened.GetAwaiter().GetResult();
                vm.AdoptForCapture(project);
                vm.Is3D = false;
                Assert.Empty(vm.ConnectionIssues());
                vm.Speed = vm.SpeedOptions.Single(s => s.Factor == null && s.Pictures);
                Wait(vm.RunForCaptureAsync());
                Assert.False(vm.IsError, vm.Status);
                var first = vm.PlantSnapshot!;
                Assert.Equal(project.Run.Horizon, first.Time);
                vm.Is3D = true;
                Flush();
                window.View3D.FitToContent();
                window.View3D.RebuildNow();
                Wait(vm.RunForCaptureAsync());
                Assert.False(vm.IsError, vm.Status);
                Assert.Equal(first.Statistics, vm.PlantSnapshot!.Statistics);
                Assert.Equal(first.CompletedCount, vm.PlantSnapshot.CompletedCount);
                vm.Is3D = false;
                Flush();
                Assert.Equal(first.Time, vm.PlantSnapshot.Time);
            }
        }
        finally { window.Close(); }

        static void Wait(Task task)
        {
            if (!task.IsCompleted)
            {
                var frame = new DispatcherFrame();
                task.GetAwaiter().OnCompleted(() => frame.Continue = false);
                Dispatcher.PushFrame(frame);
            }
            task.GetAwaiter().GetResult();
        }
    });
}
