namespace Simulador.Engine.Recording;

/// <summary>Exact, bounded observations owned by one simulation run.</summary>
public sealed class RunRecording
{
    private sealed class Timeline(double start, MachineActivity activity)
    {
        internal List<ActivitySpan> Closed { get; } = [];
        internal double Start = start;
        internal MachineActivity Current = activity;
    }

    private readonly Func<double> _clock;
    private readonly RecordingLimits _limits;
    private readonly Dictionary<string, Timeline> _machines = new(StringComparer.Ordinal);
    private int _spanCount;

    internal RunRecording(Func<double> clock, RecordingLimits limits)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(limits.MaxSpans);
        ArgumentOutOfRangeException.ThrowIfNegative(limits.MaxPassages);
        ArgumentOutOfRangeException.ThrowIfNegative(limits.MaxCompletions);
        _clock = clock;
        _limits = limits;
    }

    public double? SpansCutAt { get; private set; }
    public double? PassagesCutAt { get; private set; }
    public double? CompletionsCutAt { get; private set; }

    public IReadOnlyList<ActivitySpan> Activity(string machineId)
    {
        if (!_machines.TryGetValue(machineId, out var timeline)) return [];
        var spans = new ActivitySpan[timeline.Closed.Count + 1];
        timeline.Closed.CopyTo(spans);
        spans[^1] = new(timeline.Start, SpansCutAt ?? _clock(), timeline.Current);
        return Array.AsReadOnly(spans);
    }

    internal void SetActivity(string machineId, MachineActivity activity)
    {
        if (SpansCutAt is not null) return;
        var now = _clock();
        if (!_machines.TryGetValue(machineId, out var timeline))
        {
            if (ReserveSpan(now)) _machines.Add(machineId, new(now, activity));
            return;
        }
        if (timeline.Current == activity) return;
        if (now > timeline.Start)
        {
            if (!ReserveSpan(now)) return;
            timeline.Closed.Add(new(timeline.Start, now, timeline.Current));
            timeline.Start = now;
        }
        else if (timeline.Closed.Count > 0 && timeline.Closed[^1].Activity == activity)
        {
            timeline.Start = timeline.Closed[^1].Start;
            timeline.Closed.RemoveAt(timeline.Closed.Count - 1);
            _spanCount--;
        }
        timeline.Current = activity;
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
