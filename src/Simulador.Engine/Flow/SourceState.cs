using Simulador.Engine.Randomness;
using Simulador.Engine.Recording;
using Simulador.Model;

namespace Simulador.Engine.Flow;

/// <summary>
/// Creates entities by interval (counted from when the previous one leaves, only inside the schedule if
/// there is one) or by an arrival table, whose parts wait here in order until they can leave.
/// </summary>
internal sealed class SourceState : NodeState
{
    private readonly SourceDefinition _source;
    private readonly Action<Simulation> _arrival;
    private readonly Queue<FlowEntity> _held = new();
    private readonly double? _constantInterval;
    private RandomStream _arrivals;
    private RandomStream _typeDraws;
    private readonly int _fixedType;
    private readonly TypeShare[]? _shares;
    private readonly double _totalShare;
    private readonly WorkClock? _clock;
    private readonly IReadOnlyList<ArrivalRow>? _rows;
    private int _row;
    private long _pass;
    // Attributes to give: slot, distribution and the only type that gets it (0 for every type).
    private readonly (int Slot, Distribution Value, int Type)[] _attributes;
    private RandomStream _attributeDraws;

    internal SourceState(NetworkRun run, SourceNodeDefinition definition) : base(run, definition, FlowNodeKind.Source)
    {
        _source = definition.Source.TableName is { } name
            ? definition.Source with { Table = run.Definition.FindTable(name).AsArrivals(), TableName = null }
            : definition.Source;
        _rows = _source.Table?.Rows;
        _arrival = _rows is null ? OnArrival : OnTableArrival;
        _clock = _source.Schedule is { } schedule ? new WorkClock(schedule) : null;
        _constantInterval = (_source.ArrivalInterval as ConstantDistribution)?.Value;
        _arrivals = new RandomStream(StreamSeed.Derive(run.Seed, definition.Id, StreamPurpose.Arrival));
        _typeDraws = new RandomStream(StreamSeed.Derive(run.Seed, definition.Id, StreamPurpose.EntityType));
        _attributes = (_source.Attributes ?? []).Select(attribute => (run.AttributeSlot(attribute.Name), attribute.Value, attribute.Type ?? 0)).ToArray();
        _attributeDraws = new RandomStream(StreamSeed.Derive(run.Seed, definition.Id, StreamPurpose.Attribute));
        var shares = _source.Types?.Where(share => share.Weight > 0).ToArray();
        _fixedType = shares is { Length: > 0 } ? shares[0].Type : 1;
        if (shares is { Length: > 1 })
        {
            _shares = shares;
            _totalShare = shares.Sum(share => share.Weight);
        }
    }

    internal void Start()
    {
        if (_source.Count <= 0) return;
        if (_rows is not null) ScheduleEvent(_rows[0].Time, _arrival, CalendarEventKind.Arrival);
        else ScheduleEvent(_clock?.Next(_source.FirstArrivalTime) ?? _source.FirstArrivalTime, _arrival, CalendarEventKind.Arrival);
    }

    internal override int Content => _held.Count;
    internal override bool CanReceive => false;
    internal override FlowEntity? Peek() => _held.TryPeek(out var entity) ? entity : null;
    protected override void Store(FlowEntity entity) => _held.Enqueue(entity);
    protected override FlowEntity Remove() => _held.Dequeue();

    private void OnArrival(Simulation _)
    {
        var quantity = Math.Min(_source.Quantity, _source.Count - ReceivedCount);
        for (var i = 0; i < quantity; i++) Accept(Create(NextType()));
        if (_source.IndependentArrivals && ReceivedCount < _source.Count)
            ScheduleEvent(NextArrivalTime(), _arrival, CalendarEventKind.Arrival);
        Run.RequestTransfer(this);
        Run.DrainTransfers();
    }

    /// <summary>Creates the parts of every row due now, then schedules the next row.</summary>
    private void OnTableArrival(Simulation _)
    {
        var rows = _rows!;
        var time = rows[_row].Time;
        while (_row < rows.Count && rows[_row].Time == time && ReceivedCount < _source.Count)
        {
            var row = rows[_row++];
            for (var made = 0; made < row.Quantity && ReceivedCount < _source.Count; made++)
                Accept(Create(row.Type ?? NextType()));
        }
        if (ReceivedCount < _source.Count && NextRowTime() is { } next) ScheduleEvent(next, _arrival, CalendarEventKind.Arrival);
        Run.RequestTransfer(this);
        Run.DrainTransfers();
    }

    /// <summary>When the next row is due, wrapping to the next pass of a repeating table; null at the end.</summary>
    private double? NextRowTime()
    {
        if (_row == _rows!.Count)
        {
            if (_source.Table!.Cycle is null) return null;
            _row = 0;
            _pass++;
        }
        var time = _pass * (_source.Table!.Cycle ?? 0) + _rows[_row].Time;
        if (!double.IsFinite(time)) throw new InvalidOperationException($"The arrival table of '{Id}' cannot go on past {Run.Now:R} seconds.");
        return time;
    }

    /// <summary>A new entity of <paramref name="type"/> with the attributes this source gives that type, drawn in order.</summary>
    private FlowEntity Create(int type)
    {
        double[]? values = null;
        foreach (var (slot, value, only) in _attributes)
        {
            if (only != 0 && only != type) continue;
            values ??= new double[Run.AttributeCount];
            values[slot] = DistributionSampler.Sample(value, ref _attributeDraws);
        }
        return Run.CreateEntity(_source.Priority, type, values);
    }

    private int NextType()
    {
        if (_shares is null) return _fixedType;
        var value = _typeDraws.NextDouble() * _totalShare;
        var cumulative = 0d;
        foreach (var share in _shares)
        {
            cumulative += share.Weight;
            if (value < cumulative) return share.Type;
        }
        return _shares[^1].Type;
    }

    internal override void AfterTransfer()
    {
        if (_held.Count > 0) Run.RequestTransfer(this);
        if (_rows is null && !_source.IndependentArrivals && _held.Count == 0 && ReceivedCount < _source.Count) ScheduleEvent(NextArrivalTime(), _arrival, CalendarEventKind.Arrival);
    }

    private double NextArrivalTime()
    {
        if (_clock is null)
            return _constantInterval is { } constant ? Run.AfterDelay(constant) : Run.AfterSampledDelay(_source.ArrivalInterval, ref _arrivals);
        var interval = _constantInterval ?? DistributionSampler.Sample(_source.ArrivalInterval, ref _arrivals);
        var time = _clock.Add(Run.Now, interval);
        if (!double.IsFinite(time)) throw new InvalidOperationException($"The next arrival of '{Id}' cannot be placed after {Run.Now:R} seconds.");
        return time;
    }

    internal override NodeSnapshot Snapshot()
    {
        var snapshot = base.Snapshot();
        if (_clock is null) return snapshot;
        return snapshot with
        {
            IsOffShift = !_clock.IsWorking(Run.Now),
            OffShiftTime = Math.Max(0, Run.Now - _clock.WorkBefore(Run.Now))
        };
    }
}
