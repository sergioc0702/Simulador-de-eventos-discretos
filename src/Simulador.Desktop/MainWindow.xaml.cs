using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using Simulador.Desktop.Controls;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;

namespace Simulador.Desktop;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private bool _closing, _allowClose;
    private readonly DispatcherTimer _backupTimer = new() { Interval = TimeSpan.FromSeconds(30) };
    internal string? StartupProject { get; init; }
    internal bool CaptureMode { get; set; }
    internal async Task PrepareCaptureAsync()
    {
        await _viewModel.RunForCaptureAsync();
        _viewModel.SelectNode("maquina");
    }
    /// <summary>Two entity types, a machine time for type 2 and the per-type results tab.</summary>
    internal async Task PrepareTypesCaptureAsync()
    {
        _viewModel.SelectNode("entrada");
        _viewModel.Inspector.EntityTypes = "1:3; 2:1";
        _viewModel.Inspector.Count = "40";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.SelectNode("maquina");
        _viewModel.Inspector.NewTimeType = "2";
        _viewModel.Inspector.AddTypeTimeCommand.Execute(null);
        _viewModel.Inspector.TypeTimes[0].Editor.First = "7";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.Horizon = "400";
        _viewModel.ApplyProjectCommand.Execute(null);
        await _viewModel.RunForCaptureAsync();
        _viewModel.SelectNode("maquina");
        _viewModel.Mode = EditorMode.Analyze;
        Analysis.ResultTabs.SelectedItem = Analysis.ProductsTab;
    }
    /// <summary>A machine with random failures and repairs, run long enough to fail several times.</summary>
    internal async Task PrepareBreakdownsCaptureAsync()
    {
        _viewModel.SelectNode("entrada");
        _viewModel.Inspector.Count = "100";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.SelectNode("maquina");
        _viewModel.Inspector.HasBreakdowns = true;
        _viewModel.Inspector.Failures.First = "120";
        _viewModel.Inspector.Repair.First = "20";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.Horizon = "1000";
        _viewModel.ApplyProjectCommand.Execute(null);
        await _viewModel.RunForCaptureAsync();
        _viewModel.SelectNode("maquina");
    }
    /// <summary>Two entity types and a machine that prepares 1,5 s at every change of type.</summary>
    internal async Task PrepareSetupCaptureAsync()
    {
        _viewModel.SelectNode("entrada");
        _viewModel.Inspector.EntityTypes = "1:1; 2:1";
        _viewModel.Inspector.Count = "100";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.SelectNode("maquina");
        _viewModel.Inspector.HasSetup = true;
        _viewModel.Inspector.SetupTime.First = "1.5";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.Horizon = "1000";
        _viewModel.ApplyProjectCommand.Execute(null);
        await _viewModel.RunForCaptureAsync();
        _viewModel.SelectNode("maquina");
    }
    /// <summary>A machine that processes batches of three and stops mid-batch at the horizon.</summary>
    internal async Task PrepareBatchCaptureAsync()
    {
        _viewModel.SelectNode("entrada");
        _viewModel.Inspector.Count = "100";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.SelectNode("maquina");
        _viewModel.Inspector.HasBatch = true;
        _viewModel.Inspector.BatchSize = "3";
        _viewModel.Inspector.ProcessingTime = "12";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.Horizon = "205";
        _viewModel.ApplyProjectCommand.Execute(null);
        await _viewModel.RunForCaptureAsync();
        _viewModel.SelectNode("maquina");
    }
    /// <summary>A machine that assembles three type 1 parts into one type 2 product, stopped while collecting.</summary>
    internal async Task PrepareAssemblyCaptureAsync()
    {
        _viewModel.SelectNode("entrada");
        _viewModel.Inspector.Count = "100";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.SelectNode("maquina");
        _viewModel.Inspector.HasAssembly = true;
        _viewModel.Inspector.AssemblyRecipe = "1:3";
        _viewModel.Inspector.AssemblyOutput = "2";
        _viewModel.Inspector.ProcessingTime = "4";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.Horizon = "200";
        _viewModel.ApplyProjectCommand.Execute(null);
        await _viewModel.RunForCaptureAsync();
        _viewModel.SelectNode("maquina");
    }
    /// <summary>Random arrivals and service, ten replications measured after a 200 s warm-up.</summary>
    internal async Task PrepareReplicationsCaptureAsync()
    {
        _viewModel.SelectNode("entrada");
        _viewModel.Inspector.Count = "100000";
        _viewModel.Inspector.Arrival.Type = _viewModel.Inspector.Arrival.TypeOptions.Single(option => option.Label == "Exponencial");
        _viewModel.Inspector.Arrival.First = "10";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.SelectNode("maquina");
        _viewModel.Inspector.Service.Type = _viewModel.Inspector.Service.TypeOptions.Single(option => option.Label == "Exponencial");
        _viewModel.Inspector.Service.First = "8";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.Horizon = "20000";
        _viewModel.WarmUp = "2000";
        _viewModel.Replications = "10";
        _viewModel.ApplyProjectCommand.Execute(null);
        await _viewModel.RunForCaptureAsync();
        _viewModel.SelectNode("maquina");
        _viewModel.Mode = EditorMode.Analyze;
        Analysis.ResultTabs.SelectedItem = Analysis.ReplicationsTab;
    }
    /// <summary>Two machines fed by one queue share a single operator; random arrivals every 5 s on average.</summary>
    internal async Task PrepareOperatorsCaptureAsync()
    {
        var layout = _viewModel.Project.Layout!.Positions;
        var machine = layout["maquina"];
        _viewModel.SelectNode("entrada");
        _viewModel.Inspector.Count = "100000";
        _viewModel.Inspector.Arrival.Type = _viewModel.Inspector.Arrival.TypeOptions.Single(option => option.Label == "Exponencial");
        _viewModel.Inspector.Arrival.First = "5";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.AddNode(FlowNodeKind.Processor, new Simulador.Application.NodePosition(machine.X, machine.Y + 6));
        var second = _viewModel.SelectedNodeId!;
        _viewModel.Connect("cola", second);
        _viewModel.Connect(second, "salida");
        _viewModel.AddNode(FlowNodeKind.Operators, new Simulador.Application.NodePosition(machine.X - 10, machine.Y + 6));
        var pool = _viewModel.SelectedNodeId!;
        foreach (var id in new[] { second, "maquina" })
        {
            _viewModel.SelectNode(id);
            _viewModel.Inspector.HasOperators = true;
            _viewModel.Inspector.OperatorGroup = pool;
            _viewModel.ApplyCommand.Execute(null);
        }
        _viewModel.Horizon = "1003";
        _viewModel.ApplyProjectCommand.Execute(null);
        await _viewModel.RunForCaptureAsync();
        UpdateLayout();
        Surface.FitToContent();
        _viewModel.SelectNode("maquina");
    }
    /// <summary>The queue feeds the machine through an 8 m belt; the machine is slower than arrivals, so the belt fills.</summary>
    internal async Task PrepareConveyorCaptureAsync()
    {
        var layout = _viewModel.Project.Layout!.Positions;
        var queue = layout["cola"];
        var machine = layout["maquina"];
        _viewModel.SelectNode("entrada");
        _viewModel.Inspector.Count = "100000";
        _viewModel.Inspector.Arrival.Type = _viewModel.Inspector.Arrival.TypeOptions.Single(option => option.Label == "Exponencial");
        _viewModel.Inspector.Arrival.First = "5";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.SelectNode("cola");
        _viewModel.Inspector.SelectedRoute = _viewModel.Inspector.Routes.Single();
        _viewModel.Inspector.RemoveSelectedRoute();
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.SelectNode("maquina");
        _viewModel.Inspector.ProcessingTime = "6";
        _viewModel.ApplyCommand.Execute(null);
        var step = machine.X - queue.X;
        _viewModel.MoveNodes(new Dictionary<string, Simulador.Application.NodePosition>
        {
            ["maquina"] = new(machine.X + step, machine.Y),
            ["salida"] = new(layout["salida"].X + step, layout["salida"].Y)
        });
        _viewModel.AddNode(FlowNodeKind.Conveyor, new Simulador.Application.NodePosition(machine.X, machine.Y));
        var belt = _viewModel.SelectedNodeId!;
        _viewModel.Inspector.BeltLength = "8";
        _viewModel.Inspector.BeltSpeed = "0,5";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.Connect("cola", belt);
        _viewModel.Connect(belt, "maquina");
        _viewModel.Horizon = "1003";
        _viewModel.ApplyProjectCommand.Execute(null);
        await _viewModel.RunForCaptureAsync();
        UpdateLayout();
        Surface.FitToContent();
        _viewModel.SelectNode(belt);
    }
    /// <summary>The reference line with the machine moved away and two carts carrying from the queue.</summary>
    internal async Task PrepareTransportersCaptureAsync()
    {
        var layout = _viewModel.Project.Layout!.Positions;
        var queue = layout["cola"];
        var machine = layout["maquina"];
        _viewModel.SelectNode("entrada");
        _viewModel.Inspector.Count = "100000";
        _viewModel.Inspector.Arrival.Type = _viewModel.Inspector.Arrival.TypeOptions.Single(option => option.Label == "Exponencial");
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.SelectNode("maquina");
        _viewModel.Inspector.ProcessingTime = "6";
        _viewModel.ApplyCommand.Execute(null);
        var step = machine.X - queue.X;
        _viewModel.MoveNodes(new Dictionary<string, Simulador.Application.NodePosition>
        {
            ["maquina"] = new(machine.X + step, machine.Y + 6),
            ["salida"] = new(layout["salida"].X + step, layout["salida"].Y + 6)
        });
        _viewModel.AddNode(FlowNodeKind.Transporters, new Simulador.Application.NodePosition(queue.X + step / 2, queue.Y + 8));
        var fleet = _viewModel.SelectedNodeId!;
        _viewModel.Inspector.FleetCount = "2";
        _viewModel.Inspector.FleetSpeed = "1,5";
        _viewModel.Inspector.FleetLoad = "2";
        _viewModel.Inspector.FleetUnload = "2";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.SelectNode("cola");
        _viewModel.Inspector.UsesTransporter = true;
        _viewModel.Inspector.Transporter = fleet;
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.Horizon = "1003";
        _viewModel.ApplyProjectCommand.Execute(null);
        await _viewModel.RunForCaptureAsync();
        UpdateLayout();
        Surface.FitToContent();
        _viewModel.SelectNode(fleet);
    }
    /// <summary>
    /// The transporter line with an aisle under it: vehicles go down to it, along it and up to the
    /// machine, then back home. Paused at about a minute, with the group selected.
    /// </summary>
    internal async Task PreparePathsCaptureAsync()
    {
        var layout = _viewModel.Project.Layout!.Positions;
        var queue = layout["cola"];
        var machine = layout["maquina"];
        _viewModel.SelectNode("entrada");
        _viewModel.Inspector.Count = "100000";
        _viewModel.Inspector.Arrival.Type = _viewModel.Inspector.Arrival.TypeOptions.Single(option => option.Label == "Exponencial");
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.SelectNode("maquina");
        _viewModel.Inspector.ProcessingTime = "6";
        _viewModel.ApplyCommand.Execute(null);
        var step = machine.X - queue.X;
        _viewModel.MoveNodes(new Dictionary<string, Simulador.Application.NodePosition>
        {
            ["maquina"] = new(machine.X + step, machine.Y + 6),
            ["salida"] = new(layout["salida"].X + step, layout["salida"].Y + 6)
        });
        _viewModel.AddNode(FlowNodeKind.Transporters, new Simulador.Application.NodePosition(queue.X + step / 2, queue.Y + 8));
        var fleet = _viewModel.SelectedNodeId!;
        _viewModel.Inspector.FleetCount = "2";
        _viewModel.Inspector.FleetSpeed = "1,5";
        _viewModel.Inspector.FleetLoad = "2";
        _viewModel.Inspector.FleetUnload = "2";
        _viewModel.Inspector.FleetReturnHome = true;
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.SelectNode("cola");
        _viewModel.Inspector.UsesTransporter = true;
        _viewModel.Inspector.Transporter = fleet;
        _viewModel.ApplyCommand.Execute(null);
        var waypoints = new List<string>();
        foreach (var (x, y) in new[] { (queue.X, queue.Y + 12), (queue.X + step * 1.5, queue.Y + 15), (machine.X + step, queue.Y + 12) })
        {
            _viewModel.AddNode(FlowNodeKind.Waypoint, new Simulador.Application.NodePosition(x, y));
            waypoints.Add(_viewModel.SelectedNodeId!);
        }
        _viewModel.Connect(waypoints[0], waypoints[1]);
        _viewModel.Connect(waypoints[1], waypoints[2]);
        _viewModel.Horizon = "1003";
        _viewModel.ApplyProjectCommand.Execute(null);
        _viewModel.StopAt = "64";
        await _viewModel.RunForCaptureAsync();
        UpdateLayout();
        Surface.FitToContent();
        _viewModel.SelectNode(fleet);
    }
    /// <summary>
    /// The reference line with a rack before the machine: carts of three pieces bring the queue's parts,
    /// which stay at least half a minute; paused at two and a half minutes with ready and resting parts.
    /// </summary>
    internal async Task PrepareStorageCaptureAsync()
    {
        var layout = _viewModel.Project.Layout!.Positions;
        var queue = layout["cola"];
        var machine = layout["maquina"];
        _viewModel.SelectNode("entrada");
        _viewModel.Inspector.Count = "100000";
        _viewModel.Inspector.Arrival.Type = _viewModel.Inspector.Arrival.TypeOptions.Single(option => option.Label == "Exponencial");
        _viewModel.Inspector.Arrival.First = "4";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.SelectNode("maquina");
        _viewModel.Inspector.ProcessingTime = "6";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.SelectNode("cola");
        _viewModel.Inspector.SelectedRoute = _viewModel.Inspector.Routes.Single();
        _viewModel.Inspector.RemoveSelectedRoute();
        _viewModel.ApplyCommand.Execute(null);
        var step = machine.X - queue.X;
        _viewModel.MoveNodes(new Dictionary<string, Simulador.Application.NodePosition>
        {
            ["maquina"] = new(machine.X + step, machine.Y),
            ["salida"] = new(layout["salida"].X + step, layout["salida"].Y)
        });
        _viewModel.AddNode(FlowNodeKind.Transporters, new Simulador.Application.NodePosition(queue.X + step / 2, queue.Y + 7));
        var fleet = _viewModel.SelectedNodeId!;
        _viewModel.Inspector.FleetCount = "2";
        _viewModel.Inspector.FleetSpeed = "1,5";
        _viewModel.Inspector.FleetLoad = "1";
        _viewModel.Inspector.FleetUnload = "1";
        _viewModel.Inspector.FleetCapacity = "3";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.AddNode(FlowNodeKind.Storage, new Simulador.Application.NodePosition(machine.X, machine.Y));
        var rack = _viewModel.SelectedNodeId!;
        _viewModel.Inspector.StorageBays = "5";
        _viewModel.Inspector.HasMinimumStay = true;
        _viewModel.Inspector.MinimumStay.First = "30";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.Connect("cola", rack);
        _viewModel.Connect(rack, "maquina");
        _viewModel.SelectNode("cola");
        _viewModel.Inspector.UsesTransporter = true;
        _viewModel.Inspector.Transporter = fleet;
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.Horizon = "1003";
        _viewModel.ApplyProjectCommand.Execute(null);
        _viewModel.StopAt = "150";
        await _viewModel.RunForCaptureAsync();
        UpdateLayout();
        Surface.FitToContent();
        _viewModel.SelectNode(rack);
    }
    /// <summary>
    /// The reference line as a card loop (CONWIP): parts take one of three cards before the queue and give it back
    /// after the machine; paused at two and a half minutes with parts waiting for a card.
    /// </summary>
    internal async Task PrepareLogicCaptureAsync()
    {
        var layout = _viewModel.Project.Layout!.Positions;
        var queue = layout["cola"];
        var machine = layout["maquina"];
        var step = machine.X - queue.X;
        _viewModel.SelectNode("entrada");
        _viewModel.Inspector.Count = "100000";
        _viewModel.Inspector.Arrival.Type = _viewModel.Inspector.Arrival.TypeOptions.Single(option => option.Label == "Exponencial");
        _viewModel.Inspector.Arrival.First = "4";
        _viewModel.Inspector.SelectedRoute = _viewModel.Inspector.Routes.Single();
        _viewModel.Inspector.RemoveSelectedRoute();
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.SelectNode("maquina");
        _viewModel.Inspector.ProcessingTime = "6";
        _viewModel.Inspector.SelectedRoute = _viewModel.Inspector.Routes.Single();
        _viewModel.Inspector.RemoveSelectedRoute();
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.MoveNodes(new Dictionary<string, Simulador.Application.NodePosition>
        {
            ["cola"] = new(queue.X + step, queue.Y),
            ["maquina"] = new(machine.X + step, machine.Y),
            ["salida"] = new(machine.X + 3 * step, machine.Y)
        });
        _viewModel.AddNode(FlowNodeKind.Resource, new Simulador.Application.NodePosition(queue.X + 1.5 * step, queue.Y + 6));
        _viewModel.Inspector.ResourceUnits = "3";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.AddNode(FlowNodeKind.Acquire, new Simulador.Application.NodePosition(queue.X, queue.Y));
        var take = _viewModel.SelectedNodeId!;
        _viewModel.AddNode(FlowNodeKind.Release, new Simulador.Application.NodePosition(machine.X + 2 * step, machine.Y));
        var give = _viewModel.SelectedNodeId!;
        _viewModel.Connect("entrada", take);
        _viewModel.Connect(take, "cola");
        _viewModel.Connect("maquina", give);
        _viewModel.Connect(give, "salida");
        _viewModel.Horizon = "1003";
        _viewModel.ApplyProjectCommand.Execute(null);
        _viewModel.StopAt = "150";
        await _viewModel.RunForCaptureAsync();
        UpdateLayout();
        Surface.FitToContent();
        _viewModel.SelectNode(take);
    }
    /// <summary>
    /// The reference line from 6:00 with a machine of four places that works 6:00-14:00 and 14:30-22:00 and
    /// pauses at the end of a shift; stopped at 14:10, in the break, with its work frozen.
    /// </summary>
    internal async Task PrepareShiftsCaptureAsync()
    {
        _viewModel.SelectNode("entrada");
        _viewModel.Inspector.Count = "100000";
        _viewModel.Inspector.FirstArrival = "21600";
        _viewModel.Inspector.Arrival.Type = _viewModel.Inspector.Arrival.TypeOptions.Single(option => option.Label == "Exponencial");
        _viewModel.Inspector.Arrival.First = "30";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.SelectNode("maquina");
        _viewModel.Inspector.ProcessingTime = "100";
        _viewModel.Inspector.MachineCapacity = "4";
        _viewModel.Inspector.HasShifts = true;
        _viewModel.Inspector.ShiftPeriods = "6:00-14:00; 14:30-22:00";
        _viewModel.Inspector.ShiftEndChoice = _viewModel.Inspector.ShiftEndOptions.Single(option => option.Value == ShiftEnd.Pause);
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.Horizon = "86400";
        _viewModel.ApplyProjectCommand.Execute(null);
        _viewModel.StopAt = "51000";
        await _viewModel.RunForCaptureAsync();
        UpdateLayout();
        Surface.FitToContent();
        _viewModel.SelectNode("maquina");
    }
    /// <summary>
    /// The reference line fed by an arrival table that repeats daily, with a queue of five and a machine of
    /// five minutes; stopped at 6:10, when most of the 20 parts of 6:00 still wait in the source. Shown in
    /// Construir with the source selected, so the table shows.
    /// </summary>
    internal async Task PrepareArrivalsCaptureAsync()
    {
        _viewModel.SelectNode("entrada");
        _viewModel.Inspector.Count = "100000";
        _viewModel.Inspector.ArrivalModeChoice = _viewModel.Inspector.ArrivalModeOptions.Single(option => option.Value == ArrivalMode.Table);
        _viewModel.Inspector.ArrivalRows = $"6:00 20{Environment.NewLine}10:00 15 tipo 2{Environment.NewLine}14:00 20";
        _viewModel.Inspector.RepeatsTable = true;
        _viewModel.Inspector.TableCycle = "24";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.SelectNode("cola");
        _viewModel.Inspector.Unlimited = false;
        _viewModel.Inspector.Capacity = "5";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.SelectNode("maquina");
        _viewModel.Inspector.ProcessingTime = "300";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.Horizon = "86400";
        _viewModel.ApplyProjectCommand.Execute(null);
        _viewModel.StopAt = "22200";
        await _viewModel.RunForCaptureAsync();
        _viewModel.Mode = EditorMode.Build;
        ShowInspector = true;
        _viewModel.SelectNode("entrada");
        UpdateLayout();
        Surface.FitToContent();
    }
    /// <summary>
    /// Three coloured types with a weight: the heavy parts go to the machine, whose time is 0,5 s per kg, and
    /// the others to a belt. Stopped at 300 s with the queue selected, its conditions in view in the inspector.
    /// </summary>
    internal async Task PrepareAttributesCaptureAsync()
    {
        var machine = _viewModel.Project.Layout!.Positions["maquina"];
        _viewModel.ProductTypes = string.Join(Environment.NewLine, "1 Tornillo rojo", "2 Tuerca azul", "3 Arandela verde prioridad 0");
        _viewModel.Horizon = "1003";
        _viewModel.ApplyProjectCommand.Execute(null);
        _viewModel.SelectNode("entrada");
        _viewModel.Inspector.Count = "100000";
        _viewModel.Inspector.Arrival.Type = _viewModel.Inspector.Arrival.TypeOptions.Single(option => option.Value == DistributionType.Exponential);
        _viewModel.Inspector.Arrival.First = "3";
        _viewModel.Inspector.EntityTypes = "1:1; 2:1; 3:1";
        _viewModel.Inspector.NewAttributeName = "peso";
        _viewModel.Inspector.AddAttributeCommand.Execute(null);
        var weight = _viewModel.Inspector.Attributes.Single();
        weight.Editor.Type = weight.Editor.TypeOptions.Single(option => option.Value == DistributionType.Uniform);
        weight.Editor.First = "1";
        weight.Editor.Second = "12";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.SelectNode("maquina");
        _viewModel.Inspector.ProcessingTime = "0,5";
        _viewModel.Inspector.HasTimeAttribute = true;
        _viewModel.Inspector.TimeAttribute = "peso";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.AddNode(FlowNodeKind.Conveyor, new Simulador.Application.NodePosition(machine.X, machine.Y + 7));
        var belt = _viewModel.SelectedNodeId!;
        _viewModel.Inspector.BeltLength = "8";
        _viewModel.Inspector.BeltSpeed = "0,5";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.Connect("cola", belt);
        _viewModel.Connect(belt, "salida");
        _viewModel.SelectNode("cola");
        _viewModel.Inspector.RoutingChoice = _viewModel.Inspector.RoutingOptions.Single(option => option.Value == RoutingRule.ByAttribute);
        _viewModel.Inspector.Routes.Single(route => route.TargetId == "maquina").Condition = "peso > 6";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.StopAt = "300";
        await _viewModel.RunForCaptureAsync();
        _viewModel.Mode = EditorMode.Build;
        ShowInspector = true;
        _viewModel.SelectNode("cola");
        UpdateLayout();
        _viewModel.AdvancedInspector = true;
        _viewModel.InspectorPage = "Flujo";
        RoutingDetails.IsExpanded = true;
        RoutingDetails.BringIntoView();
        Surface.FitToContent();
    }
    /// <summary>The reference line with random arrivals, advanced by steps and paused at about one minute.</summary>
    internal async Task PreparePausedCaptureAsync()
    {
        _viewModel.SelectNode("entrada");
        _viewModel.Inspector.Count = "100000";
        _viewModel.Inspector.Arrival.Type = _viewModel.Inspector.Arrival.TypeOptions.Single(option => option.Label == "Exponencial");
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.SelectNode("maquina");
        _viewModel.Inspector.ProcessingTime = "9";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.Horizon = "1003";
        _viewModel.ApplyProjectCommand.Execute(null);
        while ((_viewModel.Results.Snapshot?.Time ?? 0) < 60) await _viewModel.StepForCaptureAsync();
        UpdateLayout();
        Surface.FitToContent();
    }
    /// <summary>Belt, machine and carts stopped at 300 s: parts on the belt, work bar and vehicles where they are.</summary>
    internal async Task PrepareMotionCaptureAsync()
    {
        var layout = _viewModel.Project.Layout!.Positions;
        var queue = layout["cola"];
        var machine = layout["maquina"];
        _viewModel.SelectNode("entrada");
        _viewModel.Inspector.Count = "100000";
        _viewModel.Inspector.Arrival.Type = _viewModel.Inspector.Arrival.TypeOptions.Single(option => option.Label == "Exponencial");
        _viewModel.Inspector.Arrival.First = "4";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.SelectNode("cola");
        _viewModel.Inspector.SelectedRoute = _viewModel.Inspector.Routes.Single();
        _viewModel.Inspector.RemoveSelectedRoute();
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.SelectNode("maquina");
        _viewModel.Inspector.ProcessingTime = "5";
        _viewModel.ApplyCommand.Execute(null);
        var step = machine.X - queue.X;
        _viewModel.MoveNodes(new Dictionary<string, Simulador.Application.NodePosition>
        {
            ["maquina"] = new(machine.X + step, machine.Y),
            ["salida"] = new(machine.X + step, machine.Y + 12)
        });
        _viewModel.AddNode(FlowNodeKind.Conveyor, new Simulador.Application.NodePosition(machine.X, machine.Y));
        var belt = _viewModel.SelectedNodeId!;
        _viewModel.Inspector.BeltLength = "8";
        _viewModel.Inspector.BeltSpeed = "0,5";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.Connect("cola", belt);
        _viewModel.Connect(belt, "maquina");
        _viewModel.AddNode(FlowNodeKind.Transporters, new Simulador.Application.NodePosition(machine.X + step + 10, machine.Y + 6));
        var fleet = _viewModel.SelectedNodeId!;
        _viewModel.Inspector.FleetCount = "2";
        _viewModel.Inspector.FleetSpeed = "1";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.SelectNode("maquina");
        _viewModel.Inspector.UsesTransporter = true;
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.Horizon = "1003";
        _viewModel.ApplyProjectCommand.Execute(null);
        _viewModel.StopAt = "301";
        await _viewModel.RunForCaptureAsync();
        UpdateLayout();
        Surface.FitToContent();
    }
    /// <summary>Two machines served by two walking operators, stopped while one walks.</summary>
    internal async Task PrepareWalkingCaptureAsync()
    {
        var layout = _viewModel.Project.Layout!.Positions;
        var machine = layout["maquina"];
        _viewModel.SelectNode("entrada");
        _viewModel.Inspector.Count = "100000";
        _viewModel.Inspector.Arrival.Type = _viewModel.Inspector.Arrival.TypeOptions.Single(option => option.Label == "Exponencial");
        _viewModel.Inspector.Arrival.First = "3";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.AddNode(FlowNodeKind.Operators, new Simulador.Application.NodePosition(machine.X - 12, machine.Y + 12));
        var pool = _viewModel.SelectedNodeId!;
        _viewModel.Inspector.OperatorCount = "2";
        _viewModel.Inspector.OperatorsWalk = true;
        _viewModel.Inspector.WalkSpeed = "1";
        _viewModel.ApplyCommand.Execute(null);
        _viewModel.AddNode(FlowNodeKind.Processor, new Simulador.Application.NodePosition(machine.X, machine.Y + 8));
        var second = _viewModel.SelectedNodeId!;
        _viewModel.Connect("cola", second);
        _viewModel.Connect(second, "salida");
        foreach (var id in new[] { "maquina", second })
        {
            _viewModel.SelectNode(id);
            _viewModel.Inspector.ProcessingTime = "5";
            _viewModel.Inspector.HasOperators = true;
            _viewModel.Inspector.OperatorGroup = pool;
            _viewModel.ApplyCommand.Execute(null);
        }
        _viewModel.Horizon = "1003";
        _viewModel.ApplyProjectCommand.Execute(null);
        _viewModel.StopAt = "41";
        await _viewModel.RunForCaptureAsync();
        UpdateLayout();
        Surface.FitToContent();
    }
    /// <summary>The reference line after a run, in Analizar.</summary>
    /// <summary>The replications line (random arrivals and service, 10 replications, warm-up 2.000 s) in the Series tab.</summary>
    internal async Task PrepareSeriesCaptureAsync()
    {
        await PrepareReplicationsCaptureAsync();
        Analysis.ResultTabs.SelectedItem = Analysis.SeriesTab;
        UpdateLayout();
        Analysis.Chart.Highlight(31);
    }
    /// <summary>The same line kept as three scenarios: the 8 s machine, a 7 s one and a 9 s one.</summary>
    internal async Task PrepareVariantBatchCaptureAsync()
    {
        _viewModel.Replications = "3";
        _viewModel.ApplyProjectCommand.Execute(null);
        _viewModel.EditProjectFromPanel(editor =>
        {
            editor.ExposeParameter("Ciclo", "maquina", Simulador.Application.ModelParameterField.ProcessingTime);
            editor.GenerateSweep("Ciclo", 6, 18, 6);
        }, "Barrido preparado.");
        await _viewModel.RunAllVariantsAsync();
    }

    /// <summary>The stochastic line with a milestone and two measures, in Construir · Medidas.</summary>
    internal async Task PrepareMeasuresCaptureAsync()
    {
        await PrepareReplicationsCaptureAsync();
        _viewModel.Mode = EditorMode.Build;
        ShowSettings = true;
        _viewModel.EditProjectFromPanel(editor =>
        {
            editor.SetMilestones([new Simulador.Model.MilestoneDefinition("proceso", "cola", "salida")]);
            editor.SetMeasures(
            [
                new Simulador.Application.ProjectMeasure("ciclo", "hito(proceso)", Simulador.Application.MeasureGoal.Minimize),
                new Simulador.Application.ProjectMeasure("ocupacion", "utilizacion(maquina) * 100", Simulador.Application.MeasureGoal.Maximize),
                new Simulador.Application.ProjectMeasure("piezas_por_turno", "salidas(salida) / tiempo * 28800")
            ]);
        }, "Medidas preparadas.");
        ProjectSettings.MeasuresTab.IsSelected = true;
    }

    /// <summary>The same measures after the replications, in Analizar · Medidas.</summary>
    internal async Task PrepareMeasureResultsCaptureAsync()
    {
        await PrepareMeasuresCaptureAsync();
        await _viewModel.RunForCaptureAsync();
        _viewModel.Mode = EditorMode.Analyze;
        Analysis.ResultTabs.SelectedItem = Analysis.MeasureResultsTab;
    }

    /// <summary>The optimizer after trying a 5 × 2 grid for the shortest milestone «proceso», in Construir · Variantes.</summary>
    internal async Task PrepareOptimizerCaptureAsync()
    {
        await PrepareMeasuresCaptureAsync();
        _viewModel.Replications = "5";
        _viewModel.ApplyProjectCommand.Execute(null);
        _viewModel.EditProjectFromPanel(editor =>
        {
            editor.ExposeParameter("llegadas", "entrada", Simulador.Application.ModelParameterField.ArrivalMean);
            editor.ExposeParameter("puestos", "maquina", Simulador.Application.ModelParameterField.MachineCapacity);
        }, "Parámetros preparados.");
        var table = _viewModel.ModelVariants;
        (table.SweepParameter, table.SweepFrom, table.SweepTo, table.SweepStep) = ("llegadas", "8", "12", "1");
        table.AddAxisCommand.Execute(null);
        (table.ExtraAxes[0].Parameter, table.ExtraAxes[0].From, table.ExtraAxes[0].To, table.ExtraAxes[0].Step) = ("puestos", "1", "2", "1");
        table.Objective = table.Objectives.First(measure => measure.Kind == Simulador.Application.Analysis.ScenarioMeasureKind.Measure);
        await table.OptimizeAsync();
        ProjectSettings.VariantsTab.IsSelected = true;
        UpdateLayout();
        ProjectSettings.VariantsPanel.Scroller.ScrollToEnd();
    }

    /// <summary>
    /// «Ajustar a datos» over the machine time with 200 Erlang-like times fitted, the best family selected and a
    /// bar pointed; returns the window's content to capture.
    /// </summary>
    internal async Task<FrameworkElement> PrepareFitCaptureAsync()
    {
        _viewModel.SelectNode("maquina");
        var random = new Random(42);
        var spanish = System.Globalization.CultureInfo.GetCultureInfo("es-ES");
        var fit = new DistributionFitViewModel(_viewModel.Inspector.Service)
        {
            Data = string.Join(Environment.NewLine, Enumerable.Range(0, 200).Select(_ =>
                Math.Round(-2 * (Math.Log(1 - random.NextDouble()) + Math.Log(1 - random.NextDouble())), 2).ToString("0.00", spanish)))
        };
        var dialog = new DistributionFitWindow(fit) { Owner = this, ShowActivated = false, ShowInTaskbar = false };
        dialog.Show();
        await fit.FitAsync();
        dialog.UpdateLayout();
        dialog.Chart.Highlight(4);
        dialog.UpdateLayout();
        return (FrameworkElement)dialog.Content;
    }

    internal async Task PrepareScenariosCaptureAsync()
    {
        await PrepareReplicationsCaptureAsync();
        _viewModel.Scenarios.NewName = "Base · máquina 8 s";
        _viewModel.SaveScenarioCommand.Execute(null);
        foreach (var (time, name) in new[] { ("7", "Máquina 7 s"), ("9", "Máquina 9 s") })
        {
            _viewModel.Mode = EditorMode.Build;
            _viewModel.SelectNode("maquina");
            _viewModel.Inspector.Service.First = time;
            _viewModel.ApplyCommand.Execute(null);
            await _viewModel.RunForCaptureAsync();
            _viewModel.Scenarios.NewName = name;
            _viewModel.SaveScenarioCommand.Execute(null);
        }
        _viewModel.Mode = EditorMode.Analyze;
        Analysis.ResultTabs.SelectedItem = Analysis.ScenariosTab;
    }
    internal async Task PrepareAnalyzeCaptureAsync()
    {
        await _viewModel.RunForCaptureAsync();
        _viewModel.Mode = EditorMode.Analyze;
    }
    /// <summary>The conveyor line in Construir with the belt selected, so its dimensions show.</summary>
    /// <summary>The card loop while building: the logic group open and the take block in the inspector.</summary>
    internal async Task PrepareLogicBuildCaptureAsync()
    {
        await PrepareLogicCaptureAsync();
        _viewModel.Mode = EditorMode.Build;
        ShowObjects = ShowInspector = true;
        ElementLibrary.ShowLogic();
        _viewModel.SelectNode(_viewModel.Project.Network.Nodes.OfType<AcquireNodeDefinition>().Single().Id);
        UpdateLayout();
        Surface.FitToContent();
    }
    /// <summary>The reference line beside the equipment gallery and properties.</summary>
    internal void PrepareLibraryCapture(bool connections = false)
    {
        _viewModel.Is3D = true;
        ShowObjects = ShowInspector = true;
        ExplorerPinned = InspectorPinned = true;
        _viewModel.SelectNode("maquina");
        UpdateLayout();
        View3D.RebuildNow();
        View3D.FitToContent();
        if (connections) _viewModel.ConnectCommand.Execute(null);
    }

    internal async Task Prepare3DCaptureAsync()
    {
        await PrepareStorageCaptureAsync();
        _viewModel.Is3D = true;
        UpdateLayout();
        View3D.RebuildNow();
        View3D.FitToContent();
        _viewModel.SelectNode("maquina");
    }
    /// <summary>
    /// A large, crowded plant in 3D: twenty lines of entrance, queue, belt, rack, slow machine and exit, run
    /// for ten minutes so queues, belts and racks fill up. Writes the times to artifacts/desktop-3d-large.txt.
    /// </summary>
    internal async Task PrepareLarge3DCaptureAsync()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var nodes = new List<FlowNodeDefinition>();
        var positions = new Dictionary<string, Simulador.Application.NodePosition>();
        for (var line = 1; line <= 20; line++)
        {
            var y = line * 6.0;
            void Add(FlowNodeDefinition node, double x) { nodes.Add(node); positions[node.Id] = new(x, y); }
            Add(new SourceNodeDefinition($"entrada_{line}", new SourceDefinition(0, 2, 100_000), RoutingDefinition.To($"cola_{line}")), 3);
            Add(new QueueNodeDefinition($"cola_{line}", new QueueDefinition(), RoutingDefinition.To($"cinta_{line}")), 8);
            Add(new ConveyorNodeDefinition($"cinta_{line}", new ConveyorDefinition(10, 1, 0.5), RoutingDefinition.To($"almacen_{line}")), 16);
            Add(new StorageNodeDefinition($"almacen_{line}", new StorageDefinition(10, 4), RoutingDefinition.To($"maquina_{line}")), 28);
            Add(new ProcessorNodeDefinition($"maquina_{line}", new ProcessorDefinition(30), RoutingDefinition.To($"salida_{line}")), 37);
            Add(new SinkNodeDefinition($"salida_{line}"), 43);
        }
        _viewModel.AdoptForCapture(new Simulador.Application.SimulationProject("Planta grande", new NetworkDefinition(nodes.ToArray()),
            new Simulador.Application.RunSettings(3600), new Simulador.Application.ProjectLayout(positions)));
        var building = clock.Elapsed;
        _viewModel.Mode = EditorMode.Run;
        _viewModel.StopAt = "600";
        await _viewModel.RunForCaptureAsync();
        _viewModel.Is3D = true;
        UpdateLayout();
        clock.Restart();
        View3D.RebuildNow();
        var rebuild = clock.Elapsed;
        View3D.FitToContent();
        UpdateLayout();
        clock.Restart();
        Snapshot(View3D);
        var render = clock.Elapsed;
        // Close up on the first two lines, to see belts, racks and machines.
        View3D.FitTo(new Simulador.Application.SceneBounds(1, 5, 45, 13));
        var close = Snapshot(View3D);
        var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(close));
        System.IO.Directory.CreateDirectory("artifacts");
        using (var stream = System.IO.File.Create("artifacts/desktop-3d-large-close.png")) encoder.Save(stream);
        View3D.FitToContent();
        var (fixtures, contents, things) = View3D.LastBuild;
        System.IO.Directory.CreateDirectory("artifacts");
        System.IO.File.WriteAllText("artifacts/desktop-3d-large.txt", string.Join(Environment.NewLine,
            $"Elementos: {_viewModel.Project.Network.Nodes.Count}", $"Cosas de la corrida dibujadas: {things}",
            $"Armar el proyecto: {building.TotalMilliseconds:0} ms", $"Escena fija: {fixtures.TotalMilliseconds:0} ms",
            $"Contenido (un refresco): {contents.TotalMilliseconds:0} ms", $"Todo de nuevo: {rebuild.TotalMilliseconds:0} ms",
            $"Dibujar un cuadro (software): {render.TotalMilliseconds:0} ms") + Environment.NewLine);
    }
    /// <summary>An element drawn on its own, wherever it is in the window.</summary>
    private static System.Windows.Media.Imaging.RenderTargetBitmap Snapshot(FrameworkElement element)
    {
        var area = new Rect(0, 0, Math.Max(1, element.ActualWidth), Math.Max(1, element.ActualHeight));
        var drawing = new System.Windows.Media.DrawingVisual();
        using (var dc = drawing.RenderOpen()) dc.DrawRectangle(new System.Windows.Media.VisualBrush(element), null, area);
        var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap((int)area.Width, (int)area.Height, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        bitmap.Render(drawing);
        return bitmap;
    }
    internal async Task PrepareBuildCaptureAsync()
    {
        await PrepareConveyorCaptureAsync();
        _viewModel.Mode = EditorMode.Build;
        _viewModel.SelectNode(_viewModel.Project.Network.Nodes.OfType<ConveyorNodeDefinition>().Single().Id);
        UpdateLayout();
        Surface.FitToContent();
    }
    internal async Task PrepareGroupCaptureAsync()
    {
        _viewModel.SelectAllCommand.Execute(null);
        _viewModel.CopyCommand.Execute(null);
        _viewModel.PasteCommand.Execute(null);
        _viewModel.MoveNodes(_viewModel.SelectedNodeIds.ToDictionary(id => id, id =>
            new Simulador.Application.NodePosition(_viewModel.Project.Layout!.Positions[id].X, _viewModel.Project.Layout.Positions[id].Y + 8)));
        await _viewModel.RunForCaptureAsync();
        UpdateLayout();
        Surface.FitToContent();
    }
    public MainWindow(Simulador.Application.ProjectService projects) : this(projects, null) { }

    internal MainWindow(Simulador.Application.ProjectService projects, IWindowDialogs? dialogs)
    {
        Tag = this;
        InitializeComponent();
        _viewModel = new MainViewModel(dialogs ?? new WindowDialogs(this), projects);
        DataContext = _viewModel;
        _viewModel.PropertyChanged += ResetInspectorScrollOnSelection;
        _viewModel.PropertyChanged += RefreshPlantNavigation;
        ApplyPlantEditability();
        ConnectionsPanel.LinkRequested += InspectLink;
        Surface.InspectRequested += InspectDoubleClick;
        View3D.InspectRequested += InspectDoubleClick;
        Surface.SelectionRequest = SelectPlantElement;
        Surface.AddRequested += AddPlantObject;
        ElementLibrary.AddRequested += AddPaletteObject;
        Surface.SelectionSetRequest = _viewModel.SetSelectedNodes;
        Surface.MoveRequested += _viewModel.MoveNodes;
        Surface.RoutePicked += EditRoute;
        Surface.ConnectionRequested += _viewModel.Connect;
        Surface.InstructionChanged += message => _viewModel.Inform(message);
        Surface.ZoomChanged += zoom => ZoomText.Text = zoom.ToString("P0");
        Surface.PointerMoved += _viewModel.ShowPointer;
        View3D.SelectionRequest = SelectPlantElement;
        View3D.MoveRequested += _viewModel.MoveNode;
        View3D.AddRequested += AddPlantObject;
        View3D.EndpointRequested += Surface.ChooseConnectionEndpoint;
        Surface.ConnectionOriginChanged += View3D.SetRouteOrigin;
        _viewModel.ScenariosRequested += () => Analysis.ResultTabs.SelectedItem = Analysis.ScenariosTab;
        _viewModel.FitRequested += () => Dispatcher.BeginInvoke(() => { if (_viewModel.Is3D) View3D.FitToContent(); else Surface.FitToContent(); }, DispatcherPriority.Loaded);
        _viewModel.ParameterFocusRequested += CenterPlantElement;
        Loaded += async (_, _) =>
        {
            if (!CaptureMode)
            {
                RestorePreferences();
                if (StartupProject is { } project) await _viewModel.OpenStartupAsync(project);
                else
                {
                    _viewModel.ShowWelcome();
                    _viewModel.CheckRecovery();
                }
                _backupTimer.Start();
            }
            Surface.FitToContent();
        };
        _backupTimer.Tick += async (_, _) =>
        {
            if (!_closing) await _viewModel.AutosaveAsync(MainViewModel.RecoveryFolder);
        };
        Closed += (_, _) => { _backupTimer.Stop(); if (!CaptureMode && _personal.RememberLayout) SaveWorkspace(); };
    }
    private void OpenIndicatorGantt(object sender, RoutedEventArgs e)
    {
        if (_viewModel.SelectedNodeId is not { } id || !_viewModel.CourseCharts.HasRecording) return;
        _viewModel.CourseCharts.FocusMachine(id);
        _viewModel.Mode = EditorMode.Analyze;
        Analysis.ResultTabs.SelectedItem = Analysis.CourseTab;
    }

    private void ShowAnalysis(object sender, RoutedEventArgs e) => _viewModel.Mode = EditorMode.Analyze;

    /// <summary>Opens «Ajustar a datos» for the distribution editor the button belongs to.</summary>
    private void FitToData(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not DistributionEditorViewModel editor) return;
        new DistributionFitWindow(new DistributionFitViewModel(editor)) { Owner = this }.ShowDialog();
    }
    /// <summary>Enter in a position box applies it at once instead of waiting for the focus to leave.</summary>
    private void CommitOnEnter(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || sender is not TextBox box) return;
        box.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        box.SelectAll();
        e.Handled = true;
    }
    private void WindowKeyDown(object sender, KeyEventArgs e)
    {
        if (HandleWorkspaceKey(e))
        {
            e.Handled = true;
            return;
        }
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control) && e.Key is Key.Z or Key.Y or Key.C or Key.V or Key.A && Keyboard.FocusedElement is TextBoxBase textBox)
        {
            // Editing text must not undo an unrelated graph operation, even with an empty text history.
            var command = e.Key switch
            {
                Key.C => ApplicationCommands.Copy,
                Key.V => ApplicationCommands.Paste,
                Key.A => ApplicationCommands.SelectAll,
                Key.Y => ApplicationCommands.Redo,
                _ => Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? ApplicationCommands.Redo : ApplicationCommands.Undo
            };
            if (command.CanExecute(null, textBox)) command.Execute(null, textBox);
            e.Handled = true;
            return;
        }
        if (e.Key == Key.Escape) _viewModel.IsConnecting = false;
        if (e.Key == Key.Delete && Keyboard.FocusedElement is not (TextBox or ComboBox or DataGridCell) && _viewModel.DeleteCommand.CanExecute(null))
        {
            _viewModel.DeleteCommand.Execute(null);
            e.Handled = true;
        }
    }
    private async void WindowClosing(object? sender, CancelEventArgs e)
    {
        if (_allowClose || CaptureMode) return;
        e.Cancel = true;
        if (_closing) return;
        _closing = true;
        try
        {
            if (await _viewModel.ConfirmAbandonAsync())
            {
                await _viewModel.EndRecoveryAsync();
                _allowClose = true;
                Close();
            }
        }
        finally { _closing = false; }
    }
}
