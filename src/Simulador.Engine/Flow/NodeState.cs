using Simulador.Model;
using Simulador.Engine.Statistics;

namespace Simulador.Engine.Flow;

internal abstract class NodeState(NetworkRun run, FlowNodeDefinition definition, FlowNodeKind kind)
{
    private int _nextUpstream;
    private TimeWeightedCount _content;
    private StateDuration _empty = new(initiallyActive: true);
    private StateDuration _full;
    private StateDuration _blocked;
    protected NetworkRun Run { get; } = run;
    internal string Id => definition.Id;
    internal RoutingState Routing { get; set; } = null!;
    internal List<NodeState> Incoming { get; } = new();
    internal bool QueuedForTransfer { get; set; }
    internal bool IsBlocked
    {
        get => _blocked.IsActive;
        set => _blocked.Set(Run.Now, value);
    }
    protected long ReceivedCount { get; private set; }
    protected long DepartedCount { get; private set; }
    protected long? LastReceivedEntityId { get; private set; }
    protected long? LastDepartedEntityId { get; private set; }
    internal abstract int Content { get; }
    internal abstract bool CanReceive { get; }
    protected virtual bool IsFull => false;
    internal abstract FlowEntity? Peek();
    protected abstract void Store(FlowEntity entity);
    protected abstract FlowEntity Remove();

    internal void Accept(FlowEntity entity)
    {
        ReceivedCount++;
        LastReceivedEntityId = entity.Id;
        Store(entity with { PreferredDestination = Routing.Preselect() });
        ObserveContent();
    }

    internal FlowEntity Take()
    {
        var entity = Remove();
        ObserveContent();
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

    private void ObserveContent()
    {
        _content.Set(Run.Now, Content);
        _empty.Set(Run.Now, Content == 0);
        _full.Set(Run.Now, IsFull);
    }

    internal virtual NodeSnapshot Snapshot() => new(Id, kind, Content, false, IsBlocked,
        ReceivedCount, DepartedCount, Peek()?.Id, LastDepartedEntityId, LastReceivedEntityId)
    {
        MeanContent = _content.MeanAt(Run.Now),
        MaxContent = (int)_content.Maximum,
        EmptyTime = _empty.TimeAt(Run.Now),
        FullTime = _full.TimeAt(Run.Now),
        BlockedTime = _blocked.TimeAt(Run.Now)
    };
}
