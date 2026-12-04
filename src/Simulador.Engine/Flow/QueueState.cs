using Simulador.Model;

namespace Simulador.Engine.Flow;

internal sealed class QueueState : NodeState, IWaitingLine
{
    private readonly int? _capacity;
    private readonly Queue<WaitingEntity>? _fifo;
    private readonly PriorityQueue<WaitingEntity, (int Priority, long Sequence)>? _priority;
    private long _sequence;
    private double _meanWaitingTime;

    internal QueueState(NetworkRun run, QueueNodeDefinition definition) : base(run, definition, FlowNodeKind.Queue)
    {
        _capacity = definition.Queue.Capacity;
        if (definition.Queue.Discipline == QueueDiscipline.Fifo) _fifo = new();
        else _priority = new();
    }

    internal override int Content => _fifo?.Count ?? _priority!.Count;
    internal override bool CanReceive => _capacity is null || Content + Reserved < _capacity;
    protected override bool IsFull => _capacity.HasValue && Content == _capacity.Value;
    internal override FlowEntity? Peek() => Content == 0 ? null : (_fifo?.Peek() ?? _priority!.Peek()).Entity;

    protected override void Store(FlowEntity entity)
    {
        var entry = new WaitingEntity(entity, Run.Now);
        if (_fifo is not null) _fifo.Enqueue(entry);
        else _priority!.Enqueue(entry, (entity.Priority, _sequence++));
        Run.RequestTransfer(this);
    }

    protected override FlowEntity Remove() => Leave(_fifo?.Dequeue() ?? _priority!.Dequeue());

    /// <summary>
    /// The types of up to <paramref name="max"/> waiting entities, for drawing: in order of arrival, or in
    /// the priority queue's storage order (not the order they will leave in).
    /// </summary>
    public IReadOnlyList<int> WaitingTypes(int max) =>
        (_fifo?.Select(entry => entry.Entity.Type) ?? _priority!.UnorderedItems.Select(item => item.Element.Entity.Type)).Take(max).ToArray();

    // A priority queue can get a more urgent entity at its front while the reserved one waits for a vehicle.
    internal override bool CanRelease(in FlowEntity entity)
    {
        if (_priority is null || Content == 0) return base.CanRelease(entity);
        var id = entity.Id;
        return _priority.UnorderedItems.Any(item => item.Element.Entity.Id == id);
    }

    protected override FlowEntity RemoveSpecific(in FlowEntity entity)
    {
        var id = entity.Id;
        var (entry, _) = _priority!.UnorderedItems.First(item => item.Element.Entity.Id == id);
        _priority.Remove(entry, out var removed, out _);
        return Leave(removed);
    }

    private FlowEntity Leave(WaitingEntity entry)
    {
        var wait = Run.Now - entry.EnteredAt;
        _meanWaitingTime += (wait - _meanWaitingTime) / (DepartedCount + 1);
        return entry.Entity with { WaitingTime = entry.Entity.WaitingTime + wait };
    }

    internal override NodeSnapshot Snapshot() => base.Snapshot() with { MeanWaitingTime = _meanWaitingTime };

    private readonly record struct WaitingEntity(FlowEntity Entity, double EnteredAt);
}
