using Simulador.Model;

namespace Simulador.Application;

/// <summary>What each kind of element measures in the results, and its name in Spanish.</summary>
public static class NodeKinds
{
    public static string PullName(PullRule rule) => rule switch
    {
        PullRule.InputOrder => "En orden de las entradas",
        PullRule.LongestWaiting => "La que más esperó",
        PullRule.HighestPriority => "La más urgente",
        PullRule.ByExpression => "Mayor valor de una expresión",
        _ => throw new ArgumentOutOfRangeException(nameof(rule))
    };

    /// <summary>Machines, operator and transporter groups and resources: busy time over observed time.</summary>
    public static bool MeasuresUtilization(FlowNodeKind kind) =>
        kind is FlowNodeKind.Processor or FlowNodeKind.Operators or FlowNodeKind.Transporters or FlowNodeKind.Resource;

    /// <summary>Elements whose content is worth following: those where parts stay (zero-time blocks only hold a blocked part).</summary>
    public static bool HoldsParts(FlowNodeKind kind) => kind is FlowNodeKind.Source or FlowNodeKind.Queue or FlowNodeKind.Processor
        or FlowNodeKind.Conveyor or FlowNodeKind.Storage or FlowNodeKind.Wait or FlowNodeKind.Acquire or FlowNodeKind.Synchronize;

    /// <summary>Groups and resources serve the parts without passing them on: they have no outputs.</summary>
    public static bool PassesParts(FlowNodeKind kind) => kind is not (FlowNodeKind.Operators or FlowNodeKind.Transporters or FlowNodeKind.Resource);

    public static string Name(FlowNodeKind kind) => kind switch
    {
        FlowNodeKind.Source => "Entrada", FlowNodeKind.Queue => "Cola", FlowNodeKind.Processor => "Máquina",
        FlowNodeKind.Operators => "Operarios", FlowNodeKind.Conveyor => "Cinta", FlowNodeKind.Transporters => "Transportadores",
        FlowNodeKind.Waypoint => "Punto de paso", FlowNodeKind.Storage => "Almacén", FlowNodeKind.Assign => "Asignar",
        FlowNodeKind.Wait => "Esperar", FlowNodeKind.Acquire => "Tomar recurso", FlowNodeKind.Release => "Soltar recurso",
        FlowNodeKind.Synchronize => "Sincronizar", FlowNodeKind.Resource => "Recurso", _ => "Salida"
    };

    /// <summary>The kind of a definition, as the engine reports it.</summary>
    public static FlowNodeKind Of(FlowNodeDefinition node) => node switch
    {
        SourceNodeDefinition => FlowNodeKind.Source, QueueNodeDefinition => FlowNodeKind.Queue, ProcessorNodeDefinition => FlowNodeKind.Processor,
        OperatorPoolNodeDefinition => FlowNodeKind.Operators, ConveyorNodeDefinition => FlowNodeKind.Conveyor,
        TransporterPoolNodeDefinition => FlowNodeKind.Transporters, WaypointNodeDefinition => FlowNodeKind.Waypoint,
        StorageNodeDefinition => FlowNodeKind.Storage, AssignNodeDefinition => FlowNodeKind.Assign, WaitNodeDefinition => FlowNodeKind.Wait,
        AcquireNodeDefinition => FlowNodeKind.Acquire, ReleaseNodeDefinition => FlowNodeKind.Release,
        SynchronizeNodeDefinition => FlowNodeKind.Synchronize, ResourceNodeDefinition => FlowNodeKind.Resource, _ => FlowNodeKind.Sink
    };
}
