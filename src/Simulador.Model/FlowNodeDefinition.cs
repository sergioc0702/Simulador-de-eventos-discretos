namespace Simulador.Model;

public enum FlowNodeKind { Source, Queue, Processor, Sink }
public abstract record FlowNodeDefinition(string Id, RoutingDefinition Routing);
public sealed record SourceNodeDefinition(string Id, SourceDefinition Source, RoutingDefinition Routing)
    : FlowNodeDefinition(Id, Routing);
public sealed record QueueNodeDefinition(string Id, QueueDefinition Queue, RoutingDefinition Routing)
    : FlowNodeDefinition(Id, Routing);
public sealed record ProcessorNodeDefinition(string Id, ProcessorDefinition Processor, RoutingDefinition Routing)
    : FlowNodeDefinition(Id, Routing);
public sealed record SinkNodeDefinition(string Id) : FlowNodeDefinition(Id, RoutingDefinition.None);
