using Simulador.Application;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Engine;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class LogicInspectorTests
{
    private static MainViewModel Create() => new(new Dialogs(), TestServices.Projects());
    private static T Node<T>(MainViewModel vm, string id) where T : FlowNodeDefinition => (T)vm.Project.Network.Nodes.Single(node => node.Id == id);

    private static string Add(MainViewModel vm, FlowNodeKind kind)
    {
        vm.AddNode(kind, new NodePosition(20, 20 + vm.Project.Network.Nodes.Count * 2));
        Assert.False(vm.IsError, vm.Status);
        return vm.SelectedNodeId!;
    }

    private static void Apply(MainViewModel vm)
    {
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
    }

    [Fact]
    public void An_assign_block_sets_or_adds_to_attributes_and_can_change_the_type()
    {
        var vm = Create();
        var id = Add(vm, FlowNodeKind.Assign);
        Assert.True(vm.Inspector.IsAssign);
        Assert.True(vm.Inspector.HasRouting);
        Assert.Equal("Asignar", vm.Inspector.Role);
        Assert.Empty(vm.Inspector.Changes);
        Assert.False(vm.Inspector.HasNewType);

        vm.Inspector.NewChangeName = "1 peso";
        vm.Inspector.AddChangeCommand.Execute(null);
        Assert.Empty(vm.Inspector.Changes);
        Assert.StartsWith("El nombre empieza con una letra", vm.Inspector.ChangeError);

        vm.Inspector.NewChangeName = "peso";
        vm.Inspector.AddChangeCommand.Execute(null);
        Assert.Equal("", vm.Inspector.ChangeError);
        var change = vm.Inspector.Changes.Single();
        Assert.Equal(ChangeOperation.Set, change.OperationChoice.Value);
        change.OperationChoice = change.OperationOptions.Single(option => option.Value == ChangeOperation.Add);
        change.Editor.First = "5";
        change.Type = "2";
        Assert.True(vm.Inspector.IsDirty);
        vm.Inspector.HasNewType = true;
        vm.Inspector.NewType = "3";
        Apply(vm);
        Assert.Equal(new AssignDefinition { Changes = [new AttributeChange("peso", ChangeOperation.Add, 5) { Type = 2 }], NewType = 3 },
            Node<AssignNodeDefinition>(vm, id).Assign);

        Assert.True(vm.SelectNode(id));
        Assert.Contains("peso", vm.Inspector.KnownAttributes);
        change = vm.Inspector.Changes.Single();
        Assert.Equal(("peso", ChangeOperation.Add, "2", "5"), (change.Name, change.OperationChoice.Value, change.Type, change.Editor.First));
        Assert.Equal((true, "3"), (vm.Inspector.HasNewType, vm.Inspector.NewType));

        vm.Inspector.NewType = "0";
        vm.ApplyCommand.Execute(null);
        Assert.True(vm.IsError);
        Assert.StartsWith("Tipo nuevo", vm.Status);
        change.RemoveCommand.Execute(null);
        vm.Inspector.HasNewType = false;
        Apply(vm);
        Assert.Equal(new AssignDefinition(), Node<AssignNodeDefinition>(vm, id).Assign);
    }

    [Fact]
    public void A_wait_block_watches_an_element_that_holds_parts_or_groups_them()
    {
        var vm = Create();
        var id = Add(vm, FlowNodeKind.Wait);
        Assert.True(vm.Inspector.IsWait);
        Assert.Equal("Esperar", vm.Inspector.Role);
        Assert.Equal((WaitRule.UntilBelow, "5", null, true), (vm.Inspector.WaitRuleChoice.Value, vm.Inspector.WaitCount, vm.Inspector.WaitWatched, vm.Inspector.IsUntilBelow));
        // Only elements that keep parts can be watched, and never the block itself.
        Assert.Equal(["cola", "entrada", "maquina"], vm.Inspector.WatchableElements);

        vm.Inspector.WaitWatched = "maquina";
        vm.Inspector.WaitCount = "2";
        Apply(vm);
        Assert.Equal(new WaitDefinition(WaitRule.UntilBelow, 2, "maquina"), Node<WaitNodeDefinition>(vm, id).Wait);
        Assert.True(vm.SelectNode(id));
        Assert.Equal("maquina", vm.Inspector.WaitWatched);
        Assert.Equal("Deja pasar una pieza cuando «maquina» tiene menos de 2.", vm.Inspector.WaitSummary);

        vm.Inspector.WaitRuleChoice = vm.Inspector.WaitRuleOptions.Single(option => option.Value == WaitRule.Batch);
        Assert.False(vm.Inspector.IsUntilBelow);
        vm.Inspector.WaitCount = "4";
        Assert.Equal("Deja salir las piezas de 4 en 4.", vm.Inspector.WaitSummary);
        vm.Inspector.Unlimited = false;
        vm.Inspector.Capacity = "3";
        vm.ApplyCommand.Execute(null);
        Assert.True(vm.IsError);
        Assert.StartsWith("Capacidad: con grupos de 4, deja lugar para al menos 4 piezas.", vm.Status);
        vm.Inspector.Capacity = "8";
        Apply(vm);
        Assert.Equal(new WaitDefinition(WaitRule.Batch, 4, null, 8), Node<WaitNodeDefinition>(vm, id).Wait);

        vm.Inspector.WaitCount = "0";
        Assert.Equal("", vm.Inspector.WaitSummary);
        vm.ApplyCommand.Execute(null);
        Assert.True(vm.IsError);
        Assert.StartsWith("Cantidad", vm.Status);
    }

    [Fact]
    public void Take_and_release_blocks_choose_a_resource_and_the_units()
    {
        var vm = Create();
        var cards = Add(vm, FlowNodeKind.Resource);
        Assert.True(vm.Inspector.IsResource);
        Assert.False(vm.Inspector.HasRouting);
        Assert.Equal(("Recurso", "1"), (vm.Inspector.Role, vm.Inspector.ResourceUnits));
        vm.Inspector.ResourceUnits = "2";
        Apply(vm);
        Assert.Equal(new ResourceDefinition(2), Node<ResourceNodeDefinition>(vm, cards).Resource);
        vm.Inspector.ResourceUnits = "0";
        vm.ApplyCommand.Execute(null);
        Assert.True(vm.IsError);
        Assert.StartsWith("Unidades", vm.Status);
        vm.Inspector.ResourceUnits = "2";

        var take = Add(vm, FlowNodeKind.Acquire);
        Assert.True(vm.Inspector.IsAcquire);
        Assert.False(vm.Inspector.CanUseTransporter);
        Assert.Equal([cards], vm.Inspector.Resources);
        Assert.Equal((cards, "1"), (vm.Inspector.ResourceChoice, vm.Inspector.AcquireUnits));
        vm.Inspector.AcquireUnits = "3";
        vm.ApplyCommand.Execute(null);
        Assert.True(vm.IsError);
        Assert.StartsWith($"Unidades que toma: pides 3 y «{cards}» solo tiene 2.", vm.Status);
        vm.Inspector.AcquireUnits = "2";
        vm.Inspector.Unlimited = false;
        vm.Inspector.Capacity = "5";
        Apply(vm);
        Assert.Equal(new AcquireDefinition(cards, 2, 5), Node<AcquireNodeDefinition>(vm, take).Acquire);

        var give = Add(vm, FlowNodeKind.Release);
        Assert.True(vm.Inspector.IsRelease);
        Assert.True(vm.Inspector.CanUseTransporter);
        Assert.Equal(cards, vm.Inspector.ResourceChoice);
        Apply(vm);
        Assert.Equal(new ReleaseDefinition(cards), Node<ReleaseNodeDefinition>(vm, give).Release);
        Assert.Contains(vm.PlantItems, item => item.Id == cards && item.Kind == FlowNodeKind.Resource && item.Role == "Recurso");
    }

    [Fact]
    public void A_synchronize_block_can_match_parts_by_an_attribute()
    {
        var vm = Create();
        var id = Add(vm, FlowNodeKind.Synchronize);
        Assert.True(vm.Inspector.IsSynchronize);
        Assert.Equal("Sincronizar", vm.Inspector.Role);
        Assert.False(vm.Inspector.HasMatchAttribute);
        vm.Inspector.HasMatchAttribute = true;
        vm.Inspector.MatchAttribute = "orden";
        Apply(vm);
        Assert.Equal(new SynchronizeDefinition("orden"), Node<SynchronizeNodeDefinition>(vm, id).Synchronize);
        Assert.True(vm.SelectNode(id));
        Assert.Equal((true, "orden"), (vm.Inspector.HasMatchAttribute, vm.Inspector.MatchAttribute));

        vm.Inspector.MatchAttribute = "1 orden";
        vm.ApplyCommand.Execute(null);
        Assert.True(vm.IsError);
        Assert.StartsWith("Emparejar por", vm.Status);
        vm.Inspector.HasMatchAttribute = false;
        Apply(vm);
        Assert.Equal(new SynchronizeDefinition(), Node<SynchronizeNodeDefinition>(vm, id).Synchronize);
    }

    [Fact]
    public void Results_show_how_much_of_a_resource_was_used_and_no_outputs()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 1, 10), RoutingDefinition.To("tomar")),
            new AcquireNodeDefinition("tomar", new AcquireDefinition("tarjetas"), RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
            new ProcessorNodeDefinition("maquina", new ProcessorDefinition(3), RoutingDefinition.To("soltar")),
            new ReleaseNodeDefinition("soltar", new ReleaseDefinition("tarjetas"), RoutingDefinition.To("salida")),
            new ResourceNodeDefinition("tarjetas", new ResourceDefinition(2)),
            new SinkNodeDefinition("salida")));
        run.RunUntil(5);
        var results = new ResultsViewModel();
        results.Show(run.GetSnapshot());
        var cards = results.Rows.Single(row => row.Element == "tarjetas");
        Assert.Equal(("—", 2), (cards.Outputs, cards.Content));
        Assert.Equal("1 en espera", cards.State);
        Assert.Equal("Esperando unidades", results.Rows.Single(row => row.Element == "tomar").State);

        run.RunUntil(40);
        results.Show(run.GetSnapshot());
        cards = results.Rows.Single(row => row.Element == "tarjetas");
        Assert.Equal((0.7.ToString("P1"), "Libres"), (cards.Utilization, cards.State));
        Assert.Equal("10", results.Rows.Single(row => row.Element == "soltar").Outputs);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
