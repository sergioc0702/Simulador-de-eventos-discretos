using System.Collections.Specialized;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class PlantItemEditingTests
{
    [Fact]
    public void PropertyAndRouteChangesKeepThePlantListAndItsRows()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        var rows = vm.PlantItems;
        var machine = rows.Single(row => row.Id == "maquina");
        vm.SelectNode(machine.Id);
        vm.Inspector.ProcessingTime = "12";
        vm.ApplyCommand.Execute(null);
        vm.Connect("entrada", machine.Id);

        Assert.False(vm.IsError, vm.Status);
        Assert.Same(rows, vm.PlantItems);
        Assert.Same(machine, vm.PlantItems.Single(row => row.Id == machine.Id));
        Assert.Equal(machine.Id, vm.ListSelection);
        Assert.Equal("12", vm.Inspector.ProcessingTime);
    }

    [Fact]
    public void AddUndoAndRedoNotifyOnlyTheChangedRowInModelOrder()
    {
        var vm = new MainViewModel(new Dialogs(), TestServices.Projects());
        var rows = vm.PlantItems;
        var existing = rows.ToArray();
        var changes = new List<NotifyCollectionChangedEventArgs>();
        Assert.IsAssignableFrom<INotifyCollectionChanged>(rows).CollectionChanged += (_, args) => changes.Add(args);

        vm.AddNode(FlowNodeKind.Queue, new(10, 20));
        var id = Assert.IsType<string>(vm.ListSelection);
        vm.UndoCommand.Execute(null);
        Assert.Null(vm.ListSelection);
        vm.RedoCommand.Execute(null);

        Assert.Same(rows, vm.PlantItems);
        Assert.Equal(vm.Project.Network.Nodes.Select(node => node.Id), rows.Select(row => row.Id));
        Assert.Equal(id, rows[^1].Id);
        for (var i = 0; i < existing.Length; i++) Assert.Same(existing[i], rows[i]);
        Assert.Collection(changes,
            args => Assert.Equal(NotifyCollectionChangedAction.Add, args.Action),
            args => Assert.Equal(NotifyCollectionChangedAction.Remove, args.Action),
            args => Assert.Equal(NotifyCollectionChangedAction.Add, args.Action));
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Discard;
    }
}
