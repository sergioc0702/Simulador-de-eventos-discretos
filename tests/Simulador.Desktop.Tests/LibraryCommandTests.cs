using System.IO;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class LibraryCommandTests
{
    [Fact]
    public async Task SavedCellCanBeInsertedTwiceEditedUndoneAndReopened()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(folder.FullName, "linea.simcelda");
            var vm = new MainViewModel(new Dialogs(path), TestServices.Projects());
            Assert.False(vm.SaveCellCommand.CanExecute(null));
            vm.SelectAllCommand.Execute(null);
            Assert.True(vm.SaveCellCommand.CanExecute(null));
            await vm.SaveCellAsync();
            Assert.False(vm.HasUnsavedChanges);
            await vm.InsertCellAsync();
            var first = vm.SelectedNodeIds.ToHashSet();
            await vm.InsertCellAsync();
            Assert.Equal(4, vm.SelectedNodeIds.Count);
            Assert.Empty(first.Intersect(vm.SelectedNodeIds));
            var machines = vm.Project.Network.Nodes.OfType<ProcessorNodeDefinition>().ToArray();
            var positions = vm.Project.Layout!.Positions;
            Assert.NotEqual(positions[machines[1].Id], positions[machines[2].Id]);
            vm.SelectNode(machines[1].Id);
            vm.Inspector.ProcessingTime = "9";
            vm.ApplyCommand.Execute(null);
            var projectPath = Path.Combine(folder.FullName, "modelo.sim.json");
            var store = new JsonProjectStore();
            await store.SaveAsync(projectPath, vm.Project);
            var reopened = await store.LoadAsync(projectPath);
            Assert.Equal(new double[] {4, 9, 4}, reopened.Network.Nodes.OfType<ProcessorNodeDefinition>()
                .Select(machine => ((ConstantDistribution)machine.Processor.ProcessingTime).Value));
            vm.UndoCommand.Execute(null);
            vm.UndoCommand.Execute(null);
            Assert.Equal(8, vm.Project.Network.Nodes.Count);
        }
        finally { folder.Delete(true); }
    }

    private sealed class Dialogs(string path) : IWindowDialogs
    {
        public string? OpenCell() => path;
        public string? SaveCell() => path;
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Discard;
    }
}
