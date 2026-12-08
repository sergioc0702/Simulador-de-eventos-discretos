using Simulador.Application;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Application.Analysis;
using Simulador.Engine;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class TransporterEditorTests
{
    private static MainViewModel Create() => new(new Dialogs(), TestServices.Projects());

    private static string AddFleet(MainViewModel vm)
    {
        vm.AddNode(FlowNodeKind.Transporters, new NodePosition(20, 12));
        Assert.True(vm.Inspector.IsTransporters);
        Assert.False(vm.Inspector.HasRouting);
        Assert.Equal("Transportadores", vm.Inspector.Role);
        return vm.SelectedNodeId!;
    }

    [Fact]
    public void A_fleet_is_added_from_the_palette_and_keeps_its_settings()
    {
        var vm = Create();
        var fleet = AddFleet(vm);
        Assert.Equal(("1", "1", "0", "0"), (vm.Inspector.FleetCount, vm.Inspector.FleetSpeed, vm.Inspector.FleetLoad, vm.Inspector.FleetUnload));
        Assert.Equal("10 m cargado: 10 s con carga y descarga", vm.Inspector.FleetSummary);
        vm.Inspector.FleetCount = "3";
        vm.Inspector.FleetSpeed = "2";
        vm.Inspector.FleetLoad = "1,5";
        vm.Inspector.FleetUnload = "1";
        Assert.Equal("10 m cargado: 7,5 s con carga y descarga", vm.Inspector.FleetSummary);
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal(new TransporterPoolDefinition(3, 2, 1.5, 1), vm.Project.Network.Nodes.OfType<TransporterPoolNodeDefinition>().Single().Fleet);
        Assert.True(vm.SelectNode(fleet));
        Assert.Equal("1.5", vm.Inspector.FleetLoad);
    }

    [Fact]
    public void Agv_battery_is_saved_by_the_inspector_and_supports_undo()
    {
        var vm = Create();
        AddFleet(vm);
        vm.Inspector.UseAgvBattery = true;
        vm.Inspector.AgvRange = "80,5";
        vm.Inspector.AgvReserve = "15";
        vm.Inspector.AgvChargeTime = "45";
        vm.Inspector.AgvChargingSlots = "2";
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal(new AgvBatteryDefinition(80.5, 15, 45, 2), vm.Project.Network.Nodes
            .OfType<TransporterPoolNodeDefinition>().Single().Fleet.Battery);
        vm.UndoCommand.Execute(null);
        Assert.Null(vm.Project.Network.Nodes.OfType<TransporterPoolNodeDefinition>().Single().Fleet.Battery);
    }

    [Theory]
    [InlineData("0", "1", "0", "Cantidad de vehículos")]
    [InlineData("1001", "1", "0", "Cantidad de vehículos")]
    [InlineData("1", "0", "0", "Velocidad (m/s)")]
    [InlineData("1", "1", "-1", "Tiempo de carga (s)")]
    public void Invalid_fleets_are_explained(string count, string speed, string load, string expected)
    {
        var vm = Create();
        AddFleet(vm);
        vm.Inspector.FleetCount = count;
        vm.Inspector.FleetSpeed = speed;
        vm.Inspector.FleetLoad = load;
        Assert.Equal("", vm.Inspector.FleetSummary);
        vm.ApplyCommand.Execute(null);
        Assert.True(vm.IsError);
        Assert.Contains(expected, vm.Status);
    }

    [Fact]
    public void The_sending_element_chooses_a_fleet_and_can_drop_it()
    {
        var vm = Create();
        var fleet = AddFleet(vm);
        Assert.True(vm.SelectNode("cola"));
        Assert.Equal(new[] { fleet }, vm.Inspector.TransporterGroups);
        Assert.False(vm.Inspector.UsesTransporter);
        vm.Inspector.UsesTransporter = true;
        Assert.Equal(fleet, vm.Inspector.Transporter); // the only group is chosen for you
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal(fleet, vm.Project.Network.Nodes.Single(node => node.Id == "cola").Routing.TransporterId);
        Assert.True(vm.SelectNode("cola"));
        Assert.True(vm.Inspector.UsesTransporter);
        vm.Inspector.UsesTransporter = false;
        vm.ApplyCommand.Execute(null);
        Assert.Null(vm.Project.Network.Nodes.Single(node => node.Id == "cola").Routing.TransporterId);
    }

    [Fact]
    public void A_walking_operator_group_can_be_selected_in_the_sending_element()
    {
        var vm = Create();
        vm.AddNode(FlowNodeKind.Operators, new NodePosition(20, 12));
        var group = vm.SelectedNodeId!;
        Assert.True(vm.SelectNode("cola"));
        Assert.Empty(vm.Inspector.TransporterGroups);

        Assert.True(vm.SelectNode(group));
        vm.Inspector.OperatorsWalk = true;
        vm.Inspector.OperatorDispatch = OperatorDispatchMode.PreemptivePriority;
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.True(vm.SelectNode("cola"));
        Assert.Equal(group, Assert.Single(vm.Inspector.TransporterGroups));
        vm.Inspector.UsesTransporter = true;
        vm.ApplyCommand.Execute(null);
        Assert.False(vm.IsError, vm.Status);
        Assert.Equal(group, vm.Project.Network.Nodes.Single(node => node.Id == "cola").Routing.TransporterId);

        Assert.True(vm.SelectNode(group));
        Assert.Equal(OperatorDispatchMode.PreemptivePriority, vm.Inspector.OperatorDispatch);
        vm.Inspector.OperatorsWalk = false;
        vm.ApplyCommand.Execute(null);
        Assert.True(vm.IsError);
        Assert.Contains("velocidad", vm.Status);
    }

    [Fact]
    public void Using_a_transporter_without_any_group_is_explained()
    {
        var vm = Create();
        Assert.True(vm.SelectNode("cola"));
        Assert.Empty(vm.Inspector.TransporterGroups);
        vm.Inspector.UsesTransporter = true;
        vm.ApplyCommand.Execute(null);
        Assert.True(vm.IsError);
        Assert.Contains("Usar transportador", vm.Status);
    }

    [Fact]
    public void Results_describe_the_fleet_and_the_origin_waiting_for_it()
    {
        // One cart 10 m away from the queue at 1 m/s: the first part waits 10 s for it.
        var run = new NetworkRun(new NetworkDefinition(
                new SourceNodeDefinition("entrada", new SourceDefinition(0, 1000, 1), RoutingDefinition.To("cola")),
                new QueueNodeDefinition("cola", new QueueDefinition(), new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("salida")) { TransporterId = "carros" }),
                new TransporterPoolNodeDefinition("carros", new TransporterPoolDefinition(1, 1)),
                new SinkNodeDefinition("salida")),
            positions: new Dictionary<string, PlantPoint>
            {
                ["entrada"] = new(0, 0), ["cola"] = new(0, 0), ["carros"] = new(10, 0), ["salida"] = new(20, 0)
            });
        var results = new ResultsViewModel();
        ResultRow Row(string id) { results.Show(run.GetSnapshot()); return results.Rows.Single(row => row.Element == id); }
        Assert.Equal("Libres", Row("carros").State);
        run.RunUntil(5);
        Assert.Equal("Transportando", Row("carros").State);
        Assert.Equal("Esperando transporte", Row("cola").State);
        run.RunUntil(40); // loaded at 10, delivered at 30
        Assert.Equal("Libres", Row("carros").State);
        Assert.Equal("1", Row("carros").Outputs);
        Assert.Equal("75,0 %", Row("carros").Utilization);
        Assert.Equal("Libre", Row("cola").State);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Cancel;
    }
}
