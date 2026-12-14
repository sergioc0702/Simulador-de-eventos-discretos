using System.Diagnostics;
using Simulador.Application.Analysis;
using Simulador.Engine;
using Simulador.Engine.Recording;

namespace Simulador.Application.Execution;

/// <summary>Where a <see cref="RunSession"/> stands: at t = 0 untouched, paused, running, at the horizon or failed.</summary>
public enum RunSessionState { Ready, Paused, Running, Finished, Faulted }

/// <summary>Why a run or a step returned.</summary>
public enum RunStop { Paused, Finished, Faulted }

/// <summary>
/// Replication 1 of a project, run under the user's control: continuously (in slices, publishing a
/// snapshot at most every <c>publishInterval</c> and pausing between events) or one calendar event at a
/// time. Slices never move the clock, so pauses and steps leave the results exactly as an uninterrupted
/// run. At the horizon <see cref="FinishAsync"/> runs the other replications and returns what
/// <see cref="ProjectRunner"/> would. One operation at a time; it runs on a background thread.
/// </summary>
public sealed partial class RunSession
{
    internal TimeProvider Clock { get; init; } = TimeProvider.System;
    private const long Slice = 4096;
    /// <summary>Target one picture per 60 Hz display refresh at a chosen speed.</summary>
    private static readonly TimeSpan Frame = TimeSpan.FromSeconds(1d / 60);
    private readonly NetworkRun _run;
    private readonly SeriesRecorder _series;
    private readonly MeasureSet? _measures;
    private readonly TimeSpan _publishInterval;
    private readonly object _gate = new();
    private NetworkSnapshot? _start, _end;
    private volatile Published _picture;
    private volatile ConnectionReport _connections = new(0, false, "", []);
    private readonly Stopwatch _monitorClock = Stopwatch.StartNew();
    public volatile bool MonitorConnections;
    public ConnectionReport Connections => _connections;
    private RunRecording? _recording;
    private CostSheet? _observedCosts;
    private long _speedBits = BitConverter.DoubleToInt64Bits(double.NaN);
    private volatile bool _publishes = true;
    private volatile RunSessionState _state = RunSessionState.Ready;
    private long _eventCount;

    public RunSession(SimulationProject project, TimeSpan? publishInterval = null)
    {
        ArgumentNullException.ThrowIfNull(project);
        Project = project;
        _publishInterval = publishInterval ?? TimeSpan.FromMilliseconds(200);
        _run = ProjectRunFactory.Create(project, project.Run.Seed, inspectEvents: true);
        _run.StartRecording();
        _measures = MeasureSet.For(project);
        _series = new SeriesRecorder(_run, project.Run.Horizon, _measures, dashboard: true);
        if (project.Run.WarmUp == 0) TakeStart();
        _picture = new Published(_run.GetSnapshot(), _run.GetMotion(), _start, _series.LastWindow);
        PublishDiagnostics();
    }

    /// <summary>A snapshot and the motion of the same instant, published together.</summary>
    private sealed record Published(NetworkSnapshot Snapshot, PlantMotion Motion, NetworkSnapshot? Start, WindowStatistics? Interval);

    public SimulationProject Project { get; }
    public double Horizon => Project.Run.Horizon;
    public RunSessionState State => _state;
    /// <summary>The last published state of the plant: refreshed while running, exact whenever it stops.</summary>
    public NetworkSnapshot Latest => _picture.Snapshot;
    /// <summary>What moves on the plant at the time of <see cref="Latest"/>.</summary>
    public PlantMotion Motion => _picture.Motion;
    /// <summary><see cref="Latest"/> and <see cref="Motion"/> read together, so both describe the same instant.</summary>
    public (NetworkSnapshot Snapshot, PlantMotion Motion) Picture { get { var published = _picture; return (published.Snapshot, published.Motion); } }
    public double Now => Latest.Time;

    public StorageInventory ReadStorage(string id)
    {
        lock (_gate)
        {
            if (State is not (RunSessionState.Paused or RunSessionState.Finished))
                throw new InvalidOperationException("Pausa la corrida para consultar el inventario y los pedidos.");
            return _run.GetStorageInventory(id);
        }
    }
    /// <summary>The intervals of this replication that ended so far (all of them at the horizon).</summary>
    public double[] DashboardSamples(string id, string metric) =>
        _series.ReadDashboard(id, metric, Project.Run.WarmUp, Now);

    public RunSeries Series => _series.Snapshot();

    /// <summary>Read-only observation copied by the run thread when paused or done.</summary>
    public RunRecording? Recording => State is RunSessionState.Paused or RunSessionState.Finished ? _recording : null;
    public CostSheet? ObservedCosts => State is RunSessionState.Paused or RunSessionState.Finished ? _observedCosts : null;

    /// <summary>
    /// Simulated seconds per real second while running, or null for as fast as possible. At a chosen
    /// speed the clock is moved to each drawn instant (up to 60 a second); that changes no result.
    /// It can change while running: the run continues from where it is, without jumping.
    /// </summary>
    public double? Speed
    {
        get
        {
            var value = BitConverter.Int64BitsToDouble(Interlocked.Read(ref _speedBits));
            return double.IsNaN(value) ? null : value;
        }
        set
        {
            if (value is { } speed && (!double.IsFinite(speed) || speed <= 0))
                throw new ArgumentOutOfRangeException(nameof(value), value, "The speed must be finite and positive.");
            Interlocked.Exchange(ref _speedBits, BitConverter.DoubleToInt64Bits(value ?? double.NaN));
        }
    }

    /// <summary>Whether pictures are published while running; when false only pauses and the end are (fastest).</summary>
    public bool Publishes { get => _publishes; set => _publishes = value; }
    public long EventCount => Interlocked.Read(ref _eventCount);
    public double Progress => Horizon > 0 ? Math.Clamp(Now / Horizon, 0, 1) : 1;
    public string? Error { get; private set; }
    public bool CanAdvance => _state is RunSessionState.Ready or RunSessionState.Paused;

    /// <summary>
    /// Runs to the horizon, or until <paramref name="pause"/> is requested (observed between events), or
    /// pauses exactly at <paramref name="stopAt"/> when it lies after the current time and before the horizon.
    /// </summary>
    public Task<RunStop> RunAsync(CancellationToken pause = default, double? stopAt = null) => Execute(() =>
    {
        var limit = stopAt is { } stop && stop > _run.Now && stop < Horizon ? stop : Horizon;
        var start = Clock.GetTimestamp();
        TimeSpan Elapsed() => Clock.GetElapsedTime(start);
        var published = Stopwatch.StartNew();
        var anchorSpeed = Speed;
        var anchorTime = _run.Now;
        var anchorReal = 0.0;
        while (true)
        {
            if (pause.IsCancellationRequested) return Paused();
            var frameStarted = Elapsed();
            var speed = Speed;
            if (speed != anchorSpeed)
                (anchorSpeed, anchorTime, anchorReal) = (speed, _run.Now, frameStarted.TotalSeconds);

            var target = limit;
            if (speed is { } pace)
            {
                // A suspended worker must not replay a backlog at the old speed.
                // Drop excess wall time only; all simulation events are still processed.
                var desired = anchorTime + pace * (frameStarted.TotalSeconds - anchorReal);
                var ceiling = _run.Now + 2 * Frame.TotalSeconds * pace;
                if (Publishes && desired > ceiling)
                {
                    desired = ceiling;
                    (anchorTime, anchorReal) = (desired, frameStarted.TotalSeconds);
                }
                target = Math.Min(desired, limit);
            }
            if (_start is null) target = Math.Min(target, Project.Run.WarmUp);
            // The clock also stops at each interval limit of the series.
            target = Math.Min(target, _series.NextTime);
            target = Math.Max(target, _run.Now);
            var advanced = AdvanceObserved(target, pause);
            if (_breakpointHit is not null || pause.IsCancellationRequested) return Paused();
            if (advanced == Slice)
            {
                if (Publishes && published.Elapsed >= (speed is null ? _publishInterval : Frame)) { Publish(); published.Restart(); }
                continue;
            }
            if (_series.NextTime <= target) { _series.MoveTo(target); continue; }
            if (_start is null && target >= Project.Run.WarmUp) { TakeStart(); continue; }
            if (target >= limit)
            {
                if (limit >= Horizon) return Finish();
                _run.RunUntil(limit);
                return Paused();
            }
            // At a chosen speed and caught up with the real clock: show this instant until the next frame.
            _run.RunUntil(target);
            if (Publishes) { Publish(); published.Restart(); }
            // Subtract work already spent on this picture. Never queue catch-up frames.
            var remaining = Frame - (Elapsed() - frameStarted);
            if (remaining > TimeSpan.Zero) pause.WaitHandle.WaitOne(remaining);
        }
    });

    /// <summary>Executes the next event of the calendar; when it falls at or after the horizon, finishes instead.</summary>
    public Task<RunStop> StepAsync() => Execute(() =>
    {
        if (_start is null && _run.NextEventTime >= Project.Run.WarmUp) TakeStart();
        if (_run.NextEventTime >= Horizon) return Finish();
        _series.RecordThrough(_run.NextEventTime);
        _run.Step();
        CheckBreakpoints();
        return Paused();
    });

    /// <summary>
    /// After the horizon: the other replications, combined with this one, as <see cref="ProjectRunner"/>
    /// returns them; after a failure, the failure. Cancelling keeps the finished replications.
    /// </summary>
    public Task<ExecutionResult> FinishAsync(CancellationToken cancellationToken = default)
    {
        var settings = Project.Run;
        if (_state == RunSessionState.Faulted)
            return Task.FromResult(new ExecutionResult(Latest, ExecutionStatus.Faulted,
                settings.Replications > 1 ? $"Réplica 1: {Error}" : Error)
            { Experiment = new ExperimentResult(settings.WarmUp, settings.Horizon, settings.Replications, []) });
        if (_state != RunSessionState.Finished) throw new InvalidOperationException("The run has not reached the horizon.");
        return ProjectRunner.CompleteAsync(Project, ProjectRunner.Replication(Project, _measures, 0, settings.Seed, _start!, _end!), _end!, _series, cancellationToken);
    }

    private Task<RunStop> Execute(Func<RunStop> operation)
    {
        lock (_gate)
        {
            if (!CanAdvance) throw new InvalidOperationException($"The run cannot advance while {_state}.");
            _breakpointHit = null;
            _evaluationErrors.Clear();
            _state = RunSessionState.Running;
        }
        return Task.Run(() =>
        {
            try { return operation(); }
            catch (Exception error)
            {
                // The model failed (e.g. too many events at the same time); it cannot resume.
                Error = error.Message;
                Publish();
                PublishDiagnostics();
                _state = RunSessionState.Faulted;
                if (error is InvalidOperationException) return RunStop.Faulted;
                throw;
            }
        });
    }

    private void TakeStart()
    {
        _series.MoveTo(Project.Run.WarmUp);
        _start = _run.GetSnapshot();
    }

    private RunStop Paused()
    {
        Publish();
        PublishRecording(Latest);
        _state = RunSessionState.Paused;
        return RunStop.Paused;
    }

    private RunStop Finish()
    {
        _series.MoveTo(Horizon);
        _end = _run.GetSnapshot();
        _picture = new Published(_end, _run.GetMotion(), _start, _series.LastWindow);
        Interlocked.Exchange(ref _eventCount, _run.EventCount);
        PublishRecording(_end);
        _state = RunSessionState.Finished;
        return RunStop.Finished;
    }

    private void PublishRecording(NetworkSnapshot end)
    {
        _recording = _run.Recording!.Snapshot();
        PublishDiagnostics();
        _observedCosts = _start is not null && Project.Network.Nodes.Any(node => node.Cost is not null)
            ? CostSheet.Between(Project, _start, end) : null;
    }

    private void Publish()
    {
        if (MonitorConnections && _monitorClock.ElapsedMilliseconds >= 200)
        {
            _connections = _run.InspectConnections();
            _monitorClock.Restart();
        }
        _picture = new Published(_run.GetSnapshot(), _run.GetMotion(), _start, _series.LastWindow);
        Interlocked.Exchange(ref _eventCount, _run.EventCount);
    }
}
