using Simulador.Engine.Randomness;
using Simulador.Engine.Recording;
using Simulador.Model;

namespace Simulador.Engine.Flow;

/// <summary>Parts keep their address until actual removal. A picking plan gates release after the minimum stay.</summary>
internal sealed partial class StorageState : NodeState
{
    private readonly int _capacity;
    private readonly int _levels;
    private readonly Distribution? _stay;
    private readonly OrderBook? _orders;
    private RandomStream _random;
    private readonly Queue<Stored> _ready = new();
    private readonly SortedDictionary<int, Stored> _occupied = new();
    private readonly PriorityQueue<int, int> _freedSlots = new();
    private int _staying, _nextSlot;
    private double _meanStay, _meanWait;

    internal StorageState(NetworkRun run, StorageNodeDefinition definition) : base(run, definition, FlowNodeKind.Storage)
    {
        _capacity = definition.Storage.Capacity;
        _levels = definition.Storage.Levels;
        _stay = definition.Storage.MinimumStay;
        _random = new RandomStream(StreamSeed.Derive(run.Seed, definition.Id, StreamPurpose.Stay));
        if (definition.Storage.Picking is { } plan) _orders = new(this, plan);
    }

    internal void Start() => _orders?.Schedule();
    internal override int Content => _occupied.Count;
    internal override bool CanReceive => Content + Reserved < _capacity;
    protected override bool IsFull => Content == _capacity;
    internal override FlowEntity? Peek() => _ready.TryPeek(out var front) ? front.Entity : null;

    protected override void Store(FlowEntity entity)
    {
        var entered = Run.Now;
        var readyAt = _stay is null ? entered : Run.AfterSampledDelay(_stay, ref _random);
        var slot = _freedSlots.TryDequeue(out var released, out _) ? released : _nextSlot++;
        var stored = new Stored(entity, slot, entered, readyAt);
        _occupied.Add(slot, stored);
        if (_stay is null)
        {
            Ready(stored);
            return;
        }
        _staying++;
        ScheduleEvent(readyAt, _ =>
        {
            _staying--;
            Ready(stored);
            Run.DrainTransfers();
        }, CalendarEventKind.StorageReady);
    }

    private void Ready(Stored stored)
    {
        stored.IsReady = true;
        if (_orders is { } orders) orders.Ready(stored);
        else QueueForRelease(stored);
    }

    private void QueueForRelease(Stored stored)
    {
        _ready.Enqueue(stored);
        Run.RequestTransfer(this);
    }

    protected override FlowEntity Remove()
    {
        var stored = _ready.Dequeue();
        _occupied.Remove(stored.Slot);
        _freedSlots.Enqueue(stored.Slot, stored.Slot);
        if (stored.Order is { } order) order.Picked++;
        var now = Run.Now;
        var wait = now - stored.ReadyAt;
        _meanStay += (now - stored.EnteredAt - _meanStay) / (DepartedCount + 1);
        _meanWait += (wait - _meanWait) / (DepartedCount + 1);
        return stored.Entity with { WaitingTime = stored.Entity.WaitingTime + wait };
    }

    internal override NodeSnapshot Snapshot() => base.Snapshot() with
    {
        MeanWaitingTime = _meanWait,
        MeanStayTime = _meanStay,
        ReadyCount = Content - _staying
    };

    private IReadOnlyList<StorageSlot> Occupied(int limit) => Array.AsReadOnly(_occupied.Values.Take(limit).Select(item =>
        new StorageSlot(item.Slot / _levels + 1, item.Slot % _levels + 1, item.Entity.Id, item.Entity.Type, item.IsReady,
            item.Order?.Definition.Name)).ToArray());

    internal StorageMotion Motion() => new(Id, Occupied(StorageMotion.MaxShown));
    internal StorageInventory Inventory() => new(Id, Run.Now, _capacity, Reserved, Occupied(Content), _orders?.Snapshot() ?? []);

    private sealed class Stored(FlowEntity entity, int slot, double enteredAt, double readyAt)
    {
        internal FlowEntity Entity { get; } = entity;
        internal int Slot { get; } = slot;
        internal double EnteredAt { get; } = enteredAt;
        internal double ReadyAt { get; } = readyAt;
        internal bool IsReady { get; set; }
        internal Order? Order { get; set; }
    }
}
