using Simulador.Engine.Flow;

namespace Simulador.Engine.Recording;

public readonly record struct Passage(long EntityId, int Type, string NodeId, double Entered, double Left);
public readonly record struct Completion(long EntityId, int Type, double Created, double Completed, double Waiting);
public readonly record struct FlowCount(string From, string To, long Count);

/// <summary>Exact, bounded observations owned by one simulation run.</summary>
public sealed class RunRecording
{
    private sealed class Timeline(double start, MachineActivity activity)
    {
        internal List<ActivitySpan> Closed { get; } = [];
        internal double Start = start;
        internal MachineActivity Current = activity;
        internal string? Stage;
    }

    private readonly Func<double> _clock;
    private readonly RecordingLimits _limits;
    private readonly Dictionary<string, Timeline> _machines = new(StringComparer.Ordinal);
    private int _spanCount;
    private readonly List<Passage> _passages = [];
    private readonly Dictionary<long, int> _openPassages = [];
    private readonly List<Completion> _completions = [];
    private Queue<CalendarEntry>? _calendarEvents;
    private readonly Dictionary<(string From, string To), long> _flows = [];

    internal RunRecording(Func<double> clock, RecordingLimits limits)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(limits.MaxSpans);
        ArgumentOutOfRangeException.ThrowIfNegative(limits.MaxPassages);
        ArgumentOutOfRangeException.ThrowIfNegative(limits.MaxCompletions);
        ArgumentOutOfRangeException.ThrowIfNegative(limits.MaxEvents);
        _clock = clock;
        _limits = limits;
    }

    public double Time => _clock();
    public double? SpansCutAt { get; private set; }
    public double? PassagesCutAt { get; private set; }
    public double? CompletionsCutAt { get; private set; }

    public long DiscardedEventCount { get; private set; }
    public IReadOnlyList<CalendarEntry> Events => _calendarEvents is null ? [] : Array.AsReadOnly(_calendarEvents.ToArray());

    internal void AddEvent(CalendarEntry entry)
    {
        if (_limits.MaxEvents == 0)
        {
            DiscardedEventCount++;
            return;
        }
        var events = _calendarEvents ??= new();
        if (events.Count == _limits.MaxEvents)
        {
            events.Dequeue();
            DiscardedEventCount++;
        }
        events.Enqueue(entry);
    }

    public IReadOnlyList<Passage> Passages => _passages.AsReadOnly();
    public IReadOnlyList<Completion> Completions => _completions.AsReadOnly();
    public IReadOnlyList<FlowCount> Flows => Array.AsReadOnly(_flows.Select(edge =>
        new FlowCount(edge.Key.From, edge.Key.To, edge.Value)).ToArray());

    internal void Enter(in FlowEntity entity, string nodeId, string? from = null)
    {
        if (from is not null)
        {
            var edge = (from, nodeId);
            _flows[edge] = _flows.GetValueOrDefault(edge) + 1;
        }
        if (PassagesCutAt is not null) return;
        if (_passages.Count == _limits.MaxPassages)
        {
            PassagesCutAt = _clock();
            _openPassages.Clear();
            return;
        }
        _openPassages.Add(entity.Id, _passages.Count);
        _passages.Add(new(entity.Id, entity.Type, nodeId, _clock(), double.NaN));
    }

    internal void Leave(long entityId)
    {
        if (_openPassages.Remove(entityId, out var index))
            _passages[index] = _passages[index] with { Left = _clock() };
    }

    internal void Retype(long previousId, in FlowEntity entity)
    {
        if (!_openPassages.TryGetValue(previousId, out var index)) return;
        Leave(previousId);
        Enter(entity, _passages[index].NodeId);
    }

    internal void Complete(in FlowEntity entity)
    {
        Leave(entity.Id);
        if (CompletionsCutAt is not null) return;
        var now = _clock();
        if (_completions.Count == _limits.MaxCompletions) CompletionsCutAt = now;
        else _completions.Add(new(entity.Id, entity.Type, entity.CreatedAt, now, entity.WaitingTime));
    }

    public IReadOnlyList<ActivitySpan> Activity(string machineId)
    {
        if (!_machines.TryGetValue(machineId, out var timeline)) return [];
        var spans = new ActivitySpan[timeline.Closed.Count + 1];
        timeline.Closed.CopyTo(spans);
        spans[^1] = new(timeline.Start, SpansCutAt ?? _clock(), timeline.Current, timeline.Stage);
        return Array.AsReadOnly(spans);
    }

    internal void SetActivity(string machineId, MachineActivity activity, string? stage = null)
    {
        if (SpansCutAt is not null) return;
        var now = _clock();
        if (!_machines.TryGetValue(machineId, out var timeline))
        {
            if (ReserveSpan(now)) _machines.Add(machineId, new(now, activity) { Stage = stage });
            return;
        }
        if (timeline.Current == activity && timeline.Stage == stage) return;
        if (now > timeline.Start)
        {
            if (!ReserveSpan(now)) return;
            timeline.Closed.Add(new(timeline.Start, now, timeline.Current, timeline.Stage));
            timeline.Start = now;
        }
        else if (timeline.Closed.Count > 0 && timeline.Closed[^1].Activity == activity && timeline.Closed[^1].Stage == stage)
        {
            timeline.Start = timeline.Closed[^1].Start;
            timeline.Closed.RemoveAt(timeline.Closed.Count - 1);
            _spanCount--;
        }
        timeline.Current = activity;
        timeline.Stage = stage;
    }

    /// <summary>A copy for readers that can outlive the current instant of the owning run.</summary>
    public RunRecording Snapshot()
    {
        var time = _clock();
        var copy = new RunRecording(() => time, _limits)
        {
            SpansCutAt = SpansCutAt, PassagesCutAt = PassagesCutAt, CompletionsCutAt = CompletionsCutAt,
            DiscardedEventCount = DiscardedEventCount,
            _calendarEvents = _calendarEvents is not null ? new Queue<CalendarEntry>(_calendarEvents) : null
        };
        foreach (var (id, timeline) in _machines)
        {
            var closed = new Timeline(timeline.Start, timeline.Current) { Stage = timeline.Stage };
            closed.Closed.AddRange(timeline.Closed);
            copy._machines.Add(id, closed);
        }
        copy._passages.AddRange(_passages);
        copy._completions.AddRange(_completions);
        foreach (var (edge, count) in _flows) copy._flows.Add(edge, count);
        return copy;
    }

    private bool ReserveSpan(double now)
    {
        if (_spanCount == _limits.MaxSpans)
        {
            SpansCutAt = now;
            return false;
        }
        _spanCount++;
        return true;
    }
}
