using System.IO;
using System.Net;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class ReportExportTests
{
    [Fact]
    public async Task AFinishedRunWritesOneHtmlToTheChosenPath()
    {
        var folder = Directory.CreateTempSubdirectory("simulador-informe");
        try
        {
            var path = Path.Combine(folder.FullName, "producción.html");
            var dialogs = new Dialogs(path);
            var vm = new MainViewModel(dialogs, TestServices.Projects());
            Assert.False(vm.ReportCommand.CanExecute(null));
            vm.ReportCommand.Execute(null);
            Assert.Equal(0, dialogs.Prompts);

            await vm.RunForCaptureAsync();
            vm.Scenarios.NewName = "Modelo <base>";
            vm.SaveScenarioCommand.Execute(null);
            Assert.True(vm.ReportCommand.CanExecute(null));
            var saved = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            vm.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(vm.Status) && vm.Status.StartsWith("Informe guardado", StringComparison.Ordinal))
                    saved.TrySetResult();
            };
            vm.ReportCommand.Execute(null);
            await saved.Task.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal(path, Assert.Single(Directory.GetFiles(folder.FullName)));
            var html = await File.ReadAllTextAsync(path);
            Assert.Contains("Informe de simulación", html);
            Assert.Contains("Comparación de escenarios", html);
            Assert.Contains("Modelo &lt;base&gt;", html);
            Assert.Contains(vm.Results.ResidenceText, WebUtility.HtmlDecode(html));
            Assert.Equal(1, dialogs.Prompts);
        }
        finally { folder.Delete(recursive: true); }
    }

    [Fact]
    public async Task CancellingTheDialogLeavesTheResultAndStatusAsTheyWere()
    {
        var dialogs = new Dialogs(null);
        var vm = new MainViewModel(dialogs, TestServices.Projects());
        vm.StopAt = "10";
        await vm.RunForCaptureAsync();
        Assert.False(vm.ReportCommand.CanExecute(null));
        vm.StopAt = "";
        await vm.RunForCaptureAsync();
        var status = vm.Status;
        var snapshot = vm.Results.Snapshot;

        vm.ReportCommand.Execute(null);

        Assert.Equal(1, dialogs.Prompts);
        Assert.Equal(status, vm.Status);
        Assert.Same(snapshot, vm.Results.Snapshot);
        Assert.True(vm.ReportCommand.CanExecute(null));
    }

    private sealed class Dialogs(string? reportPath) : IWindowDialogs
    {
        public int Prompts { get; private set; }
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
        public string? Report() { Prompts++; return reportPath; }
    }
}
