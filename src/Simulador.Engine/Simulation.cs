using Simulador.Engine.Recording;

namespace Simulador.Engine;

/// <summary>
/// Single-owner discrete-event calendar. All access must be on the owning thread;
/// cancellation may be requested from another thread through a CancellationToken.
/// </summary>
public sealed class Simulation
{
    private readonly PriorityQueue<Action<Simulation>, (double Time, int Priority, long Sequence)> _events = new();
    private readonly int _maxEventsAtSameTime;
    private readonly Dictionary<long, CalendarEntry>? _inspection;
    private long _nextSequence;
    private double _lastEventTime = double.NegativeInfinity;
    private int _eventsAtSameTime;
    private bool _executing;

    public Simulation(SimulationOptions? options = null, bool inspectEvents = false)
    {
        options ??= new SimulationOptions();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.MaxEventsAtSameTime);
        _maxEventsAtSameTime = options.MaxEventsAtSameTime;
        if (inspectEvents) _inspection = [];
    }

    public double Now { get; private set; }
    public int PendingCount => _events.Count;
    /// <summary>Number of callbacks that completed successfully.</summary>
    public long ProcessedCount { get; private set; }
    public bool IsFaulted { get; private set; }
    /// <summary>Time of the next pending event, or +∞ when the calendar is empty.</summary>
    public double NextEventTime => _events.TryPeek(out _, out var next) ? next.Time : double.PositiveInfinity;

    public CalendarEntry? LastEvent { get; private set; }
    internal Action<CalendarEntry>? EventCompleted { get; set; }
    internal bool InspectsEvents => _inspection is not null;
    private string? _eventDetail;
    internal void DescribeCurrentEvent(string detail) => _eventDetail = detail;

    public IReadOnlyList<CalendarEntry> NextEvents(int limit = 100)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(limit);
        return _inspection is null || limit == 0 ? [] : Array.AsReadOnly(_inspection.Values
            .OrderBy(entry => (entry.Time, entry.Priority, entry.Sequence)).Take(limit).ToArray());
    }

    /// <summary>Schedules an absolute time in seconds. Lower priority values run first.</summary>
    public void Schedule(double time, Action<Simulation> action, int priority = 0,
        CalendarEventKind kind = CalendarEventKind.Custom, string? elementId = null)
    {
        ThrowIfFaulted();
        ValidateTime(time, nameof(time));
        ArgumentNullException.ThrowIfNull(action);
        var sequence = _nextSequence;
        _nextSequence = checked(sequence + 1);
        _events.Enqueue(action, (time, priority, sequence));
        _inspection?.Add(sequence, new(time, priority, sequence, kind, elementId));
    }

    /// <summary>Executes one event, or returns false if the calendar is empty.</summary>
    public bool Step(CancellationToken cancellationToken = default)
    {
        BeginExecution();
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!_events.TryPeek(out _, out var next)) return false;
            ExecuteNext(next.Time);
            return true;
        }
        finally
        {
            _executing = false;
        }
    }

    /// <summary>
    /// Executes events strictly before horizon, then advances the clock to horizon.
    /// Cancellation is observed between callbacks and preserves pending events for resumption.
    /// Returns the number of successfully executed events in this invocation.
    /// </summary>
    public long RunUntil(double horizon, CancellationToken cancellationToken = default)
    {
        ValidateTime(horizon, nameof(horizon));
        BeginExecution();
        try
        {
            var initialCount = ProcessedCount;
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!_events.TryPeek(out _, out var next) || next.Time >= horizon) break;
                ExecuteNext(next.Time);
            }
            Now = horizon;
            return ProcessedCount - initialCount;
        }
        finally
        {
            _executing = false;
        }
    }

    /// <summary>
    /// Executes at most <paramref name="maxEvents"/> events strictly before horizon and leaves the clock
    /// at the last one executed, so successive calls run exactly as one <see cref="RunUntil"/>. Use it to
    /// run in slices (to observe or pause between them); RunUntil moves the clock to the horizon at the end.
    /// </summary>
    public long Advance(double horizon, long maxEvents, CancellationToken cancellationToken = default)
    {
        ValidateTime(horizon, nameof(horizon));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxEvents);
        BeginExecution();
        try
        {
            var executed = 0L;
            while (executed < maxEvents)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!_events.TryPeek(out _, out var next) || next.Time >= horizon) break;
                ExecuteNext(next.Time);
                executed++;
            }
            return executed;
        }
        finally
        {
            _executing = false;
        }
    }

    private void ExecuteNext(double time)
    {
        if (time != _lastEventTime)
        {
            _lastEventTime = time;
            _eventsAtSameTime = 0;
        }
        if (_eventsAtSameTime >= _maxEventsAtSameTime)
        {
            IsFaulted = true;
            throw new SimulationLimitExceededException(time, _maxEventsAtSameTime);
        }

        Now = time;
        _eventsAtSameTime++;
        try
        {
            if (_inspection is null) _events.Dequeue()(this);
            else ExecuteObservedEvent();
            ProcessedCount++;
        }
        catch
        {
            // A callback may have partially mutated the model; resuming would hide corruption.
            IsFaulted = true;
            throw;
        }
    }

    private void ExecuteObservedEvent()
    {
        _events.TryDequeue(out var action, out var schedule);
        _inspection!.Remove(schedule.Sequence, out var entry);
        _eventDetail = null;
        action!(this);
        if (_eventDetail is not null) entry = entry with { Detail = _eventDetail };
        LastEvent = entry;
        EventCompleted?.Invoke(entry);
    }

    private void BeginExecution()
    {
        ThrowIfFaulted();
        if (_executing) throw new InvalidOperationException("Recursive execution is not supported.");
        _executing = true;
    }

    private void ThrowIfFaulted()
    {
        if (IsFaulted) throw new InvalidOperationException("This simulation is faulted. Create a new run.");
    }

    private void ValidateTime(double time, string parameterName)
    {
        if (!double.IsFinite(time) || time < Now)
            throw new ArgumentOutOfRangeException(parameterName, time,
                "Time must be finite and must not precede the simulation clock.");
    }
}
