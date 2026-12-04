using Simulador.Application;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class CompositionTests
{
    [Fact]
    public void ViewModelRequiresItsServices()
    {
        Assert.Throws<ArgumentNullException>(() => new MainViewModel(null!, TestServices.Projects()));
        Assert.Throws<ArgumentNullException>(() => new MainViewModel(new Dialogs(), null!));
    }

    [Fact]
    public async Task OpeningUsesTheInjectedStoreInsteadOfTheFileSystem()
    {
        var stored = new SimulationProject("Desde memoria", new NetworkDefinition(
            new SourceNodeDefinition("s", new SourceDefinition(0, 1, 1), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")), new RunSettings(5));
        var store = new MemoryStore(stored);
        var vm = new MainViewModel(new Dialogs(), new ProjectService(store));

        vm.OpenCommand.Execute(null);
        await store.Loaded.Task.WaitAsync(TimeSpan.FromSeconds(5));
        // The command adopts the loaded project after awaiting the store; wait for that continuation.
        for (var i = 0; i < 100 && vm.Project.Name != "Desde memoria"; i++) await Task.Delay(20);

        Assert.Equal("memoria://proyecto", store.LastPath);
        Assert.Equal("Desde memoria", vm.Project.Name);
    }

    private sealed class MemoryStore(SimulationProject project) : IProjectStore
    {
        public string? LastPath { get; private set; }
        public TaskCompletionSource Loaded { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<SimulationProject> LoadAsync(string path, CancellationToken cancellationToken = default)
        {
            LastPath = path;
            Loaded.TrySetResult();
            return Task.FromResult(project);
        }

        public Task SaveAsync(string path, SimulationProject value, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => "memoria://proyecto";
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Discard;
    }
}
