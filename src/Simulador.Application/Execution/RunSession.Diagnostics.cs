using Simulador.Engine.Recording;

namespace Simulador.Application.Execution;

public sealed partial class RunSession
{
    private sealed class ActiveBreakpoint(RunBreakpoint rule, Func<bool>? condition)
    {
        internal RunBreakpoint Rule { get; } = rule;
        internal bool Failed { get; private set; }
        private bool _wasTrue;

        internal BreakpointHit? Check(CalendarEntry entry)
        {
            if (Failed || Rule.ElementId is { } element && entry.ElementId != element) return null;
            try
            {
                var meets = condition?.Invoke() ?? true;
                var stop = meets && (Rule.ElementId is not null || !_wasTrue);
                _wasTrue = meets;
                return stop ? new(Rule, entry) : null;
            }
            catch (InvalidOperationException error)
            {
                Failed = true;
                return new(Rule, entry, error.Message);
            }
        }
    }

    private ActiveBreakpoint[] _breakpoints = [];
    private BreakpointHit? _breakpointHit;
    private readonly List<BreakpointHit> _evaluationErrors = [];
    private RunDiagnosticsSnapshot? _diagnostics;

    public RunDiagnosticsSnapshot? Diagnostics => State == RunSessionState.Running ? null : _diagnostics;

    public void ConfigureDiagnostics(bool recordEvents, IReadOnlyList<RunBreakpoint> breakpoints)
    {
        ArgumentNullException.ThrowIfNull(breakpoints);
        lock (_gate)
        {
            if (!CanAdvance) throw new InvalidOperationException("Pausa o reinicia la corrida para cambiar el diagnóstico.");
            if (!_breakpoints.Select(point => point.Rule).SequenceEqual(breakpoints))
            {
                var existing = _breakpoints.ToLookup(point => point.Rule);
                _breakpoints = breakpoints.Select(rule =>
                {
                    if (existing[rule].FirstOrDefault() is { } active) return active;
                    var condition = rule.Parse(Project.Network);
                    return new ActiveBreakpoint(rule, condition is null ? null : _run.BindDiagnosticCondition(condition, rule.ElementId));
                }).ToArray();
            }
            _run.RecordEvents(recordEvents);
        }
    }

    private long AdvanceObserved(double target, CancellationToken pause)
    {
        if (_breakpoints.All(point => point.Failed)) return _run.Advance(target, Slice);
        long count = 0;
        while (count < Slice && !pause.IsCancellationRequested && _run.NextEventTime < target && _run.Step())
        {
            count++;
            CheckBreakpoints();
            if (_breakpointHit is not null) break;
        }
        return count;
    }

    private void CheckBreakpoints()
    {
        if (_run.LastEvent is not { } entry) return;
        foreach (var point in _breakpoints)
        {
            var hit = point.Check(entry);
            _breakpointHit ??= hit;
            if (hit?.Error is not null) _evaluationErrors.Add(hit);
        }
    }

    private void PublishDiagnostics()
    {
        _connections = _run.InspectConnections();
        var recording = _run.Recording!;
        _diagnostics = new(_run.Now, _run.PendingEventCount, _run.NextEvents(), recording.Events,
            recording.DiscardedEventCount, _breakpointHit)
        {
            EvaluationErrors = _evaluationErrors.Count == 0 ? [] : Array.AsReadOnly(_evaluationErrors.ToArray())
        };
    }
}
