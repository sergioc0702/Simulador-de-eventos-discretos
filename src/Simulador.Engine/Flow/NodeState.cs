using Simulador.Model;

namespace Simulador.Engine.Flow;

internal abstract class NodeState(NetworkRun run, FlowNodeDefinition definition, FlowNodeKind kind)
{
    private int _nextUpstream;
    protected NetworkRun Run { get; } = run;
    internal string Id => definition.Id;
    internal RoutingState Routing { get; set; } = null!;
    internal List<NodeState> Incoming { get; } = new();
    internal bool QueuedForTransfer { get; set; }
    internal bool IsBlocked { get; set; }
    protected long ReceivedCount { get; private set; }
    protected long DepartedCount { get; private set; }
    protected long? LastReceivedEntityId { get; private set; }
    protected long? LastDepartedEntityId { get; private set; }
    internal abstract int Content { get; }
    internal abstract bool CanReceive { get; }
    internal abstract FlowEntity? Peek();
    protected abstract void Store(FlowEntity entity);
    protected abstract FlowEntity Remove();

    internal void Accept(FlowEntity entity)
    {
        ReceivedCount++;
        LastReceivedEntityId = entity.Id;
        Store(entity with { PreferredDestination = Routing.Preselect() });
    }

    internal FlowEntity Take()
    {
        var entity = Remove();
        DepartedCount++;
        LastDepartedEntityId = entity.Id;
        IsBlocked = false;
        return entity;
    }

    internal virtual void AfterTransfer()
    {
        if (Peek().HasValue) Run.RequestTransfer(this);
        // Rotate notifications at a shared destination rather than always privileging declaration order.
        for (var offset = 0; offset < Incoming.Count; offset++)
            Run.RequestTransfer(Incoming[(_nextUpstream + offset) % Incoming.Count]);
        if (Incoming.Count > 1) _nextUpstream = (_nextUpstream + 1) % Incoming.Count;
    }

    internal virtual NodeSnapshot Snapshot() => new(Id, kind, Content, false, IsBlocked,
        ReceivedCount, DepartedCount, Peek()?.Id, LastDepartedEntityId, LastReceivedEntityId);
}
