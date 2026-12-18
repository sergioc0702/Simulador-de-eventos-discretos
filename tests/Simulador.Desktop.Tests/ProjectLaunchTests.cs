using System.IO;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class ProjectLaunchTests
{
    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => throw new InvalidOperationException();
        public string? Save(string? currentPath) => throw new InvalidOperationException();
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }

    [Theory]
    [InlineData(".simetra")]
    [InlineData(".SIMETRA")]
    [InlineData(".sim.json")]
    [InlineData(".json")]
    public async Task StartupOpensProjectWithoutDialog(string extension)
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
            var path = Path.Combine(dir.FullName, "Línea de producción" + extension);
            File.Copy(Path.Combine(AppContext.BaseDirectory, "rc151-banco.sim.json"), path);
            await vm.OpenStartupAsync(path);
            Assert.False(vm.IsError, vm.Status);
            Assert.Equal("Banco con una ventanilla", vm.Project.Name);
            Assert.False(vm.HasUnsavedChanges);
            Assert.Equal("Línea de producción.simetra", WindowDialogs.SuggestedName(path));
            vm.Speed = vm.SpeedOptions.Last();
            await vm.RunForCaptureAsync();
            Assert.Equal(4, vm.PlantSnapshot!.CompletedCount);
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public async Task InvalidFileLeavesTheCurrentProjectIntact()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        var initial = vm.Project;
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(dir.FullName, "roto.simetra");
            File.WriteAllText(path, "{");
            await vm.OpenStartupAsync(path);
            Assert.True(vm.IsError);
            Assert.Same(initial, vm.Project);
            Assert.False(vm.IsBusy);
        }
        finally { dir.Delete(true); }
    }
}
