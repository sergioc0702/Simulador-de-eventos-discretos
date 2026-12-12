using Simulador.Engine.Randomness;
using Simulador.Model;

namespace Simulador.Engine.Flow;

/// <summary>Elements whose waiting parts are drawn on the plant.</summary>
internal interface IWaitingLine
{
    /// <summary>The types of up to <paramref name="max"/> waiting parts, in the order they are kept.</summary>
    IReadOnlyList<int> WaitingTypes(int max);
}

/// <summary>A zero-time block: it holds one part only while what lies ahead has no room for it.</summary>
internal abstract class PassState : NodeState, IWaitingLine
{
    private FlowEntity? _held;

    private protected PassState(NetworkRun run, FlowNodeDefinition definition, FlowNodeKind kind) : base(run, definition, kind) { }

    internal override int Content => _held.HasValue ? 1 : 0;
    internal override bool CanReceive => !_held.HasValue && Reserved == 0;
    protected override bool IsFull => _held.HasValue;
    internal override FlowEntity? Peek() => _held;

    protected override void Store(FlowEntity entity)
    {
        _held = Change(entity);
        Run.RequestTransfer(this);
    }

    /// <summary>What the block does to a part as it enters.</summary>
    protected abstract FlowEntity Change(FlowEntity entity);

    protected override FlowEntity Remove()
    {
        var entity = _held!.Value;
        _held = null;
        return entity;
    }

    public IReadOnlyList<int> WaitingTypes(int max) => _held is { } entity && max > 0 ? [entity.Type] : [];
}

/// <summary>Sets or adds to attributes by the type the part arrives with, then changes its type; routes by the result.</summary>
internal sealed class AssignState : PassState
{
    private readonly (int Slot, bool Add, Distribution Value, int Type)[] _changes;
    private readonly int _newType;
    private RandomStream _draws;

    internal AssignState(NetworkRun run, AssignNodeDefinition definition) : base(run, definition, FlowNodeKind.Assign)
    {
        _changes = (definition.Assign.Changes ?? [])
            .Select(change => (run.AttributeSlot(change.Name), change.Operation == ChangeOperation.Add, change.Value, change.Type ?? 0)).ToArray();
        _newType = definition.Assign.NewType ?? 0;
        _draws = new RandomStream(StreamSeed.Derive(run.Seed, definition.Id, StreamPurpose.Attribute));
        ChoosesRouteOnRelease = true;
    }

    protected override FlowEntity Change(FlowEntity entity)
    {
        if (_changes.Length > 0)
        {
            double[]? values = null;
            foreach (var (slot, add, value, type) in _changes)
            {
                if (type != 0 && type != entity.Type) continue;
                values ??= entity.Attributes is { } current ? (double[])current.Clone() : new double[Run.AttributeCount];
                var drawn = DistributionSampler.Sample(value, ref _draws);
                values[slot] = add ? values[slot] + drawn : drawn;
            }
            if (values is not null) entity = entity with { Attributes = values };
        }
        if (_newType != 0 && _newType != entity.Type) entity = Run.Retype(entity, _newType);
        return entity with { PreferredDestination = PreselectOnEntry(entity) };
    }
}

/// <summary>Each part that enters gives back every unit of the resource it holds.</summary>
internal sealed class ReleaseState(NetworkRun run, ReleaseNodeDefinition definition) : PassState(run, definition, FlowNodeKind.Release)
{
    internal string ResourceId { get; } = definition.Release.ResourceId;
    internal ResourceState Resource { get; set; } = null!;

    protected override FlowEntity Change(FlowEntity entity) => Run.GiveBack(entity, Resource);
}

/// <summary>A first-in first-out line with an optional capacity; the time in it counts as waiting.</summary>
internal abstract class LineState : NodeState, IWaitingLine
{
    private readonly int? _capacity;
    private readonly Queue<(FlowEntity Entity, double EnteredAt)> _line = new();
    private double _meanWaitingTime;

    private protected LineState(NetworkRun run, FlowNodeDefinition definition, FlowNodeKind kind, int? capacity) : base(run, definition, kind) =>
        _capacity = capacity;

    internal override int Content => _line.Count;
    internal override bool CanReceive => _capacity is null || Content + Reserved < _capacity;
    protected override bool IsFull => _capacity.HasValue && Content == _capacity.Value;
    internal override FlowEntity? Peek() => _line.Count == 0 ? null : _line.Peek().Entity;
    /// <summary>When the front part entered.</summary>
    protected double FrontSince => _line.Peek().EnteredAt;

    protected override void Store(FlowEntity entity)
    {
        _line.Enqueue((entity, Run.Now));
        Run.RequestTransfer(this);
    }

    protected override FlowEntity Remove()
    {
        var (entity, enteredAt) = _line.Dequeue();
        var wait = Run.Now - enteredAt;
        _meanWaitingTime += (wait - _meanWaitingTime) / (DepartedCount + 1);
        return Leaving(entity with { WaitingTime = entity.WaitingTime + wait });
    }

    /// <summary>What the part takes along as it leaves.</summary>
    protected virtual FlowEntity Leaving(FlowEntity entity) => entity;

    public IReadOnlyList<int> WaitingTypes(int max) => _line.Take(max).Select(entry => entry.Entity.Type).ToArray();

    internal override NodeSnapshot Snapshot() => base.Snapshot() with { MeanWaitingTime = _meanWaitingTime };
}

/// <summary>
/// Lets parts out while the watched element holds fewer than the count (with the parts on their way to it
/// by vehicle), or in groups of the count: once a group is complete its parts leave one after another,
/// even if more arrive meanwhile.
/// </summary>
internal sealed class WaitState(NetworkRun run, WaitNodeDefinition definition)
    : LineState(run, definition, FlowNodeKind.Wait, definition.Wait.Capacity)
{
    private readonly WaitDefinition _wait = definition.Wait;
    private int _groupLeft;
    internal NodeState? Watched { get; set; }

    internal override bool MayRelease(in FlowEntity entity)
    {
        if (_wait.Rule == WaitRule.UntilBelow) return Watched!.Content + Watched.Reserved < _wait.Count;
        if (_groupLeft == 0 && Content >= _wait.Count) _groupLeft = _wait.Count;
        if (_groupLeft == 0) return false;
        _groupLeft--;
        return true;
    }

    protected override bool WaitsCondition => Content > 0 && (_wait.Rule == WaitRule.UntilBelow
        ? Watched!.Content + Watched.Reserved >= _wait.Count
        : _groupLeft == 0 && Content < _wait.Count);
}

/// <summary>Parts wait in line until the resource lends them their units, and take them along.</summary>
internal sealed class AcquireState(NetworkRun run, AcquireNodeDefinition definition)
    : LineState(run, definition, FlowNodeKind.Acquire, definition.Acquire.Capacity), IResourceRequester
{
    private readonly int _units = definition.Acquire.Units;
    private bool _granted;
    internal string ResourceId { get; } = definition.Acquire.ResourceId;
    internal ResourceState Resource { get; set; } = null!;

    public string RequesterName => Id;
    public void NotifyAvailable() => Run.RequestTransfer(this);

    // The units are taken here, right before the part moves on.
    internal override bool MayRelease(in FlowEntity entity) => _granted = Resource.TryLend(this, FrontSince, _units, entity.Priority);

    // Waiting for room ahead is not waiting for units: others may use them meanwhile.
    internal override void OnBlocked() => Resource.Withdraw(this);

    protected override FlowEntity Leaving(FlowEntity entity)
    {
        if (!_granted) throw new InvalidOperationException($"'{Id}' let a part out without its units.");
        _granted = false;
        return Run.Hold(entity, Resource, _units);
    }

    protected override bool WaitsCondition => Resource.IsWaiting(this);
}

/// <summary>
/// Units lent to parts and tokens. FIFO is the default. Priority orders waiting requests by rank,
/// and first-fit can skip requests that need more units than are currently free.
/// </summary>
internal sealed class ResourceState(NetworkRun run, ResourceNodeDefinition definition) : NodeState(run, definition, FlowNodeKind.Resource)
{
    private readonly int _size = definition.Resource.Count;
    private readonly record struct Request(double Since, long Order, IResourceRequester Block, int Units, int Priority);
    private readonly ResourceDispatch _dispatch = definition.Resource.Dispatch;
    private readonly SortedSet<Request> _waiting = new(Comparer<Request>.Create((a, b) =>
    {
        var rank = definition.Resource.Dispatch == ResourceDispatch.Priority ? a.Priority.CompareTo(b.Priority) : 0;
        if (rank != 0) return rank;
        return a.Since != b.Since ? a.Since.CompareTo(b.Since) : a.Order.CompareTo(b.Order);
    }));
    private readonly Dictionary<IResourceRequester, Request> _entries = new();
    private long _order;
    private int _inUse;

    internal int Index { get; set; }
    internal override int Content => _inUse;
    internal override bool CanReceive => false;
    internal override FlowEntity? Peek() => null;
    protected override void Store(FlowEntity entity) => throw new InvalidOperationException("Resources do not hold entities.");
    protected override FlowEntity Remove() => throw new InvalidOperationException("Resources do not hold entities.");

    internal bool IsWaiting(AcquireState block) => _entries.ContainsKey(block);

    private Request? Next()
    {
        if (_waiting.Count == 0) return null;
        if (_dispatch != ResourceDispatch.FirstFit) return _waiting.Min;
        foreach (var request in _waiting)
            if (request.Units <= _size - _inUse) return request;
        return null;
    }

    internal bool TryLend(IResourceRequester block, double since, int units, int priority = 0)
    {
        if (_waiting.Count == 0 && units <= _size - _inUse)
        {
            Change(units);
            return true;
        }
        if (!_entries.TryGetValue(block, out var entry))
        {
            entry = new(since, ++_order, block, units, priority);
            _waiting.Add(entry);
            _entries.Add(block, entry);
        }
        if (units > _size - _inUse || !ReferenceEquals(Next()?.Block, block)) return false;
        Forget(entry);
        Change(units);
        NotifyFirst();
        return true;
    }

    internal PoolReport Inspect() => new(Id, _size, _inUse, _waiting.Count,
        Array.AsReadOnly(_waiting.Select(r => new PoolTask(r.Block.RequesterName, "Reserva", r.Units,
            r.Priority, r.Since, "En espera")).ToArray()));

    /// <summary>The block stops waiting (its part cannot move on anyway); the next one may go.</summary>
    internal void Withdraw(AcquireState block)
    {
        if (!_entries.TryGetValue(block, out var entry)) return;
        Forget(entry);
        NotifyFirst();
    }

    internal void Give(int units)
    {
        if (units > _inUse) throw new InvalidOperationException($"'{Id}' got back more units than it lent.");
        Change(-units);
        NotifyFirst();
    }

    private void Forget(Request entry)
    {
        _waiting.Remove(entry);
        _entries.Remove(entry.Block);
    }

    private void NotifyFirst()
    {
        if (_inUse < _size) Next()?.Block.NotifyAvailable();
    }

    private void Change(int delta)
    {
        _inUse += delta;
        ObserveContent();
    }

    internal override NodeSnapshot Snapshot()
    {
        var snapshot = base.Snapshot();
        var now = Run.Now;
        return snapshot with
        {
            // Unit-seconds per unit, so utilization = busy time / observed time as in machines.
            BusyTime = snapshot.MeanContent * now / _size,
            Utilization = snapshot.MeanContent / _size,
            WaitingRequests = _waiting.Count
        };
    }
}

/// <summary>
/// Keeps the parts of each input apart and lets one of each out together, in the order of the inputs;
/// with an attribute to match, a set forms as soon as every input has a part with the value of the one
/// that just arrived (the earliest such part of each).
/// </summary>
internal sealed class SynchronizeState : NodeState, IWaitingLine
{
    private readonly string? _match;
    private int _slot = -1;
    private List<(FlowEntity Entity, double EnteredAt)>[] _inputs = [];
    private readonly Queue<(FlowEntity Entity, double EnteredAt)> _released = new();
    private double _meanWaitingTime;
    private int _content;

    internal SynchronizeState(NetworkRun run, SynchronizeNodeDefinition definition) : base(run, definition, FlowNodeKind.Synchronize) =>
        _match = definition.Synchronize.MatchAttribute;

    /// <summary>Called once the inputs are known.</summary>
    internal void Start()
    {
        _inputs = Incoming.Select(_ => new List<(FlowEntity, double)>()).ToArray();
        if (_match is not null) _slot = Run.AttributeSlot(_match);
    }

    internal override int Content => _content;
    internal override bool CanReceive => true;
    internal override FlowEntity? Peek() => _released.Count == 0 ? null : _released.Peek().Entity;
    protected override bool WaitsCondition => _content > 0 && _released.Count == 0;

    protected override void Store(FlowEntity entity) => throw new InvalidOperationException($"'{Id}' needs to know which input a part comes from.");

    protected override void Store(FlowEntity entity, NodeState? from)
    {
        var input = from is null ? -1 : Incoming.IndexOf(from);
        if (input < 0) throw new InvalidOperationException($"A part reached '{Id}' from an element that is not one of its inputs.");
        _content++;
        _inputs[input].Add((entity, Run.Now));
        var picks = new int[_inputs.Length];
        for (var i = 0; i < _inputs.Length; i++)
            if ((picks[i] = Find(_inputs[i], entity)) < 0) return;
        for (var i = 0; i < _inputs.Length; i++)
        {
            _released.Enqueue(_inputs[i][picks[i]]);
            _inputs[i].RemoveAt(picks[i]);
        }
        Run.RequestTransfer(this);
    }

    /// <summary>The earliest part that goes with <paramref name="arrived"/>: any one without an attribute to match.</summary>
    private int Find(List<(FlowEntity Entity, double EnteredAt)> parts, in FlowEntity arrived)
    {
        if (_slot < 0) return parts.Count > 0 ? 0 : -1;
        var value = arrived.Attribute(_slot);
        for (var i = 0; i < parts.Count; i++)
            if (parts[i].Entity.Attribute(_slot) == value) return i;
        return -1;
    }

    protected override FlowEntity Remove()
    {
        var (entity, enteredAt) = _released.Dequeue();
        _content--;
        var wait = Run.Now - enteredAt;
        _meanWaitingTime += (wait - _meanWaitingTime) / (DepartedCount + 1);
        return entity with { WaitingTime = entity.WaitingTime + wait };
    }

    public IReadOnlyList<int> WaitingTypes(int max) =>
        _released.Select(entry => entry.Entity.Type).Concat(_inputs.SelectMany(parts => parts.Select(entry => entry.Entity.Type))).Take(max).ToArray();

    internal override NodeSnapshot Snapshot() => base.Snapshot() with { MeanWaitingTime = _meanWaitingTime };
}
