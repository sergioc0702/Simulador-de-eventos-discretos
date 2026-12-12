using Simulador.Model;
using Simulador.Engine.Randomness;
using Simulador.Engine.Recording;

namespace Simulador.Engine.Flow;

internal sealed class QueueState : NodeState, IWaitingLine
{
    private readonly int? _capacity;
    private readonly Queue<WaitingEntity>? _fifo;
    private readonly PriorityQueue<WaitingEntity, (double Priority, long Sequence)>? _priority;
    private readonly QueueDefinition _settings;
    private readonly int _slot;
    private RandomStream _random;
    private int _ready;
    private double _deadline = double.PositiveInfinity;
    private long _sequence;
    private double _meanWaitingTime;

    internal QueueState(NetworkRun run, QueueNodeDefinition definition) : base(run, definition, FlowNodeKind.Queue)
    {
        _settings = definition.Queue;
        _capacity = _settings.Capacity;
        if (_settings.Discipline == QueueDiscipline.Attribute) _slot = run.AttributeSlot(_settings.SortAttribute!);
        if (_settings.Discipline == QueueDiscipline.Random)
            _random = new RandomStream(StreamSeed.Derive(run.Seed, definition.Id, StreamPurpose.QueueOrder));
        if (definition.Queue.Discipline == QueueDiscipline.Fifo) _fifo = new();
        else
        {
            _priority = new();
            if (_settings.ReleaseSize > 1) _fifo = new(); // frozen dispatch order of completed groups
        }
    }

    internal override int Content => (_fifo?.Count ?? 0) + (_priority?.Count ?? 0);
    internal override bool CanReceive => _capacity is null || Content + Reserved < _capacity;
    protected override bool IsFull => _capacity.HasValue && Content == _capacity.Value;
    internal override FlowEntity? Peek() => Content == 0 || (_settings.ReleaseSize > 1 && _ready == 0) ? null : (_fifo?.Peek() ?? _priority!.Peek()).Entity;

    protected override void Store(FlowEntity entity)
    {
        var entry = new WaitingEntity(entity, Run.Now);
        if (_priority is null) _fifo!.Enqueue(entry);
        else
        {
            var rank = _settings.Discipline switch
            {
                QueueDiscipline.Lifo => -_sequence,
                QueueDiscipline.Random => _random.NextDouble(),
                QueueDiscipline.Attribute => entity.Attribute(_slot),
                _ => entity.Priority
            };
            _priority!.Enqueue(entry, (rank, _sequence++));
        }
        if (_settings.ReleaseSize > 1 && Content - _ready >= _settings.ReleaseSize)
        {
            Release(_settings.ReleaseSize);
            _deadline = double.PositiveInfinity;
        }
        else if (Content - _ready == 1 && _settings.ReleaseWait is { } wait)
        {
            _deadline = Run.AfterDelay(wait);
            ScheduleEvent(_deadline, ReleasePartial, CalendarEventKind.BatchDeadline);
        }
        Run.RequestTransfer(this);
    }

    private void Release(int count)
    {
        if (_priority is not null)
            for (var i = 0; i < count; i++) _fifo!.Enqueue(_priority.Dequeue());
        _ready += count;
    }

    private void ReleasePartial(Simulation _)
    {
        if (Run.Now < _deadline) return;
        _deadline = double.PositiveInfinity;
        Release(Content - _ready);
        Run.RequestTransfer(this);
        Run.DrainTransfers();
    }

    protected override FlowEntity Remove() => Leave(_fifo?.Dequeue() ?? _priority!.Dequeue());

    /// <summary>
    /// The types of up to <paramref name="max"/> waiting entities, for drawing: in order of arrival, or in
    /// the priority queue's storage order (not the order they will leave in).
    /// </summary>
    public IReadOnlyList<int> WaitingTypes(int max) =>
        (_fifo?.Select(entry => entry.Entity.Type) ?? Enumerable.Empty<int>())
            .Concat(_priority?.UnorderedItems.Select(item => item.Element.Entity.Type) ?? Enumerable.Empty<int>()).Take(max).ToArray();

    // A priority queue can get a more urgent entity at its front while the reserved one waits for a vehicle.
    internal override bool CanRelease(in FlowEntity entity)
    {
        if (_fifo is not null || Content == 0) return base.CanRelease(entity);
        var id = entity.Id;
        return _priority!.UnorderedItems.Any(item => item.Element.Entity.Id == id);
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
        if (_settings.ReleaseSize > 1) _ready--;
        var wait = Run.Now - entry.EnteredAt;
        _meanWaitingTime += (wait - _meanWaitingTime) / (DepartedCount + 1);
        return entry.Entity with { WaitingTime = entry.Entity.WaitingTime + wait };
    }

    internal override NodeSnapshot Snapshot() => base.Snapshot() with
    {
        MeanWaitingTime = _meanWaitingTime,
        ReadyToLeave = _ready,
        BatchDeadline = double.IsFinite(_deadline) ? _deadline : null
    };

    private readonly record struct WaitingEntity(FlowEntity Entity, double EnteredAt);
}
