using Simulador.Model;
using Simulador.Engine.Expressions;
using Simulador.Engine.Recording;
using Simulador.Engine.Statistics;

namespace Simulador.Engine.Flow;

internal abstract class NodeState(NetworkRun run, FlowNodeDefinition definition, FlowNodeKind kind)
{
    private int _nextUpstream;
    private ExpressionRuntime? _expressions;
    internal ExpressionRuntime Expressions => _expressions ??= new ExpressionRuntime(Run, this);
    internal TriggerRuntime? Triggers { get; private set; }
    internal PullState? Pull { get; private set; }

    internal void ConfigurePull()
    {
        if (definition.Pull is { } pull) Pull = new PullState(pull, Expressions);
    }

    /// <param name="milestones">The milestones that start or end here; they take the custom-logic path too.</param>
    internal void ConfigureTriggers(bool hasRouteExpressions, MilestoneMarks? milestones = null)
    {
        if (definition.Triggers is not null || hasRouteExpressions || milestones is not null)
            Triggers = new TriggerRuntime(definition.Triggers, Expressions, Run, this, hasRouteExpressions, milestones);
    }

    protected int PreselectOnEntry(FlowEntity entity) =>
        Triggers is { DefersRouting: true } ? -1 : Routing.Preselect(entity);

    private readonly double[]? _labels = definition.Labels.IsDefaultOrEmpty
        ? null : definition.Labels.Select(label => label.InitialValue).ToArray();
    internal int LabelIndex(string name)
    {
        for (var index = 0; index < definition.Labels.Length; index++)
            if (definition.Labels[index].Name == name) return index;
        throw new ArgumentException($"«{Id}» no tiene la etiqueta «{name}».");
    }
    internal double Label(int index) => _labels![index];
    internal void SetLabel(int index, double value) => _labels![index] = value;
    internal long OutputCount => DepartedCount;
    internal long DiagnosticOutputCount => kind == FlowNodeKind.Sink ? ReceivedCount : DepartedCount;

    private IReadOnlyDictionary<string, double>? SnapshotLabels()
    {
        if (_labels is null) return null;
        var values = new Dictionary<string, double>(_labels.Length, StringComparer.Ordinal);
        for (var index = 0; index < _labels.Length; index++)
            values.Add(definition.Labels[index].Name, _labels[index]);
        return new System.Collections.ObjectModel.ReadOnlyDictionary<string, double>(values);
    }

    private TimeWeightedCount _content;
    private StateDuration _empty = new(initiallyActive: true);
    private StateDuration _full;
    private StateDuration _blocked;
    private StateDuration _transportWait;
    private IEntityTransfer? _pendingTrip;
    protected NetworkRun Run { get; } = run;
    protected void ScheduleEvent(double time, Action<Simulation> action, CalendarEventKind kind, int priority = 0) =>
        Run.Calendar.Schedule(time, action, priority, kind, Id);
    /// <summary>Assembly and retyping split machines choose the route of what they make, not of what arrives.</summary>
    private protected bool ChoosesRouteOnRelease { get; init; }
    internal string Id => definition.Id;
    internal RoutingState Routing { get; set; } = null!;
    internal List<NodeState> Incoming { get; } = new();
    internal bool QueuedForTransfer { get; set; }
    /// <summary>Places promised to entities on their way here with a transporter; they count as occupied.</summary>
    internal int Reserved { get; private set; }
    /// <summary>The transport requested for this element's front entity, until a vehicle loads it.</summary>
    internal IEntityTransfer? PendingTrip
    {
        get => _pendingTrip;
        set { _pendingTrip = value; _transportWait.Set(Run.Now, value is not null); }
    }
    /// <summary>The group that carries what this element sends, or null.</summary>
    internal IEntityTransport? Transporter { get; set; }
    internal virtual void Reserve(in FlowEntity entity, string? origin = null) => Reserved++;
    internal virtual void Unreserve(in FlowEntity entity, string? origin = null) => Reserved--;
    internal bool IsBlocked
    {
        get => _blocked.IsActive;
        set
        {
            _blocked.Set(Run.Now, value);
            if (!value) RefusedPort = null;
        }
    }

    internal bool IsClosedValve => definition.ValveClosed;
    internal int? RefusedPort { get; private set; }
    internal double RefusedSince { get; private set; }
    internal void Refused(int port)
    {
        if (RefusedPort != port) RefusedSince = Run.Now;
        RefusedPort = port;
        IsBlocked = true;
    }
    internal double BlockedSince => _blocked.StartedAt;
    protected long ReceivedCount { get; private set; }
    protected long DepartedCount { get; private set; }
    protected long? LastReceivedEntityId { get; private set; }
    protected long? LastDepartedEntityId { get; private set; }
    internal abstract int Content { get; }
    internal abstract bool CanReceive { get; }
    /// <summary>Whether this node takes <paramref name="entity"/> now; assembly machines also check the recipe.</summary>
    internal virtual bool Accepts(in FlowEntity entity, bool hasReservation = false, string? origin = null) =>
        CanReceive && (hasReservation || Pull is null || Pull.Accepts(entity));
    protected virtual bool IsFull => false;
    internal abstract FlowEntity? Peek();
    protected abstract void Store(FlowEntity entity);
    protected abstract FlowEntity Remove();

    /// <param name="from">The element that sends it (the origin of a vehicle's trip); synchronize blocks need it.</param>
    internal void Accept(FlowEntity entity, NodeState? from = null)
    {
        if (Triggers is not { } triggers)
        {
            Run.Recording?.Enter(entity, Id, from?.Id);
            AcceptWithoutTriggers(entity, from);
            return;
        }
        ReceivedCount++;
        LastReceivedEntityId = entity.Id;
        entity = triggers.Enter(entity);
        Run.Recording?.Enter(entity, Id, from?.Id);
        Store(ChoosesRouteOnRelease || triggers.DefersRouting
            ? entity : entity with { PreferredDestination = Routing.Preselect(entity) }, from);
        ObserveContent();
    }

    internal void AcceptWithoutTriggers(FlowEntity entity, NodeState? from)
    {
        ReceivedCount++;
        LastReceivedEntityId = entity.Id;
        Store(ChoosesRouteOnRelease ? entity : entity with { PreferredDestination = Routing.Preselect(entity) }, from);
        ObserveContent();
    }

    protected virtual void Store(FlowEntity entity, NodeState? from) => Store(entity);

    /// <summary>
    /// Whether the front entity, whose destination has room, may leave now. Logic blocks check their
    /// condition here and commit to it: a true answer is always followed by the transfer (or the transport request).
    /// </summary>
    internal virtual bool MayRelease(in FlowEntity entity) => true;

    /// <summary>The front entity has no room ahead.</summary>
    internal virtual void OnBlocked() { }

    /// <summary>Logic blocks: the front entity waits for its condition, free units or its partners.</summary>
    protected virtual bool WaitsCondition => false;

    /// <summary>Wait blocks that watch this element's content.</summary>
    internal List<NodeState>? Watchers { get; set; }

    internal FlowEntity Take() => Departed(Remove());

    /// <summary>Whether <paramref name="entity"/> can leave now; elements that may reorder override this.</summary>
    internal virtual bool CanRelease(in FlowEntity entity) => Peek()?.Id == entity.Id;

    /// <summary>Removes the entity a transporter was called for, even if another one is now at the front.</summary>
    internal FlowEntity TakeReserved(in FlowEntity entity) => Peek()?.Id == entity.Id ? Take() : Departed(RemoveSpecific(entity));

    protected virtual FlowEntity RemoveSpecific(in FlowEntity entity) =>
        throw new InvalidOperationException($"'{Id}' cannot release entity {entity.Id} out of order.");

    private FlowEntity Departed(FlowEntity entity)
    {
        ObserveContent();
        DepartedCount++;
        LastDepartedEntityId = entity.Id;
        IsBlocked = false;
        return entity;
    }

    internal virtual void AfterTransfer()
    {
        if (Peek().HasValue) Run.RequestTransfer(this);
        NotifyUpstream();
    }

    /// <summary>Asks the nodes that feed this one to try a transfer, e.g. after space frees up.</summary>
    protected void NotifyUpstream()
    {
        if (Pull is not null)
        {
            Run.RequestPull(this);
            Run.NotifyDeliveries();
            return;
        }
        // Rotate notifications at a shared destination rather than always privileging declaration order.
        for (var offset = 0; offset < Incoming.Count; offset++)
            Run.RequestTransfer(Incoming[(_nextUpstream + offset) % Incoming.Count]);
        if (Incoming.Count > 1) _nextUpstream = (_nextUpstream + 1) % Incoming.Count;
        Run.NotifyDeliveries();
    }

    protected void ObserveContent()
    {
        _content.Set(Run.Now, Content);
        _empty.Set(Run.Now, Content == 0);
        _full.Set(Run.Now, IsFull);
        if (Watchers is not null)
            foreach (var watcher in Watchers) Run.RequestTransfer(watcher);
    }

    internal virtual NodeSnapshot Snapshot() => new(Id, kind, Content, false, IsBlocked,
        ReceivedCount, DepartedCount, Peek()?.Id, LastDepartedEntityId, LastReceivedEntityId)
    {
        Labels = SnapshotLabels(),
        MeanContent = _content.MeanAt(Run.Now),
        MaxContent = (int)_content.Maximum,
        EmptyTime = _empty.TimeAt(Run.Now),
        FullTime = _full.TimeAt(Run.Now),
        IsFull = IsFull,
        BlockedTime = _blocked.TimeAt(Run.Now),
        IsWaitingTransport = _pendingTrip is not null,
        IsWaitingCondition = WaitsCondition,
        TransportWaitTime = _transportWait.TimeAt(Run.Now)
    };
}
