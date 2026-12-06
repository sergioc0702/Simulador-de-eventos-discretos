using Simulador.Application.Analysis;
using Simulador.Engine;

namespace Simulador.Application.Execution;

public enum ExecutionStatus { Completed, Cancelled, Stalled, Faulted }

/// <summary>
/// <see cref="Snapshot"/> is replication 1 at the end (or the faulted replication); <see cref="Experiment"/>
/// holds what each finished replication measured after the warm-up.
/// </summary>
public sealed record ExecutionResult(NetworkSnapshot Snapshot, ExecutionStatus Status, string? Error = null)
{
    public ExperimentResult? Experiment { get; init; }
}

public sealed class ProjectRunner
{
    public Task<ExecutionResult> RunAsync(SimulationProject project, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(project);
        return Task.Run(() => Run(project, cancellationToken), cancellationToken);
    }

    /// <summary>Replication 1 already ran (in a <see cref="RunSession"/>): runs the others and combines them.</summary>
    internal static Task<ExecutionResult> CompleteAsync(SimulationProject project, ReplicationResult first, NetworkSnapshot end,
        SeriesRecorder series, CancellationToken cancellationToken) =>
        Task.Run(() => Run(project, cancellationToken, (first, end, series)), CancellationToken.None);

    private static ExecutionResult Run(SimulationProject project, CancellationToken cancellationToken,
        (ReplicationResult Result, NetworkSnapshot End, SeriesRecorder Series)? known = null)
    {
        project.Validate();
        var settings = project.Run;
        var count = settings.Replications;
        var measures = MeasureSet.For(project);
        var finished = new ReplicationResult?[count];
        NetworkSnapshot? first = known?.End;
        var series = new SeriesSum(settings.Horizon);
        if (known is { } done)
        {
            finished[0] = done.Result;
            series.Add(0, done.Series.Measures, done.Series.Values);
        }
        (int Number, NetworkSnapshot Snapshot, string Message)? fault = null;
        var cancelled = false;
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var next = known is null ? 0 : 1;

        // Workers take replications in order; each replication is independent, so the results do
        // not depend on how many run at once.
        void Work()
        {
            while (!stop.IsCancellationRequested)
            {
                var index = Interlocked.Increment(ref next) - 1;
                if (index >= count) return;
                var seed = unchecked(settings.Seed + index);
                var run = ProjectRunFactory.Create(project, seed);
                var recorder = new SeriesRecorder(run, settings.Horizon, measures);
                try
                {
                    recorder.MoveTo(settings.WarmUp, stop.Token);
                    var start = run.GetSnapshot();
                    recorder.MoveTo(settings.Horizon, stop.Token);
                    var end = run.GetSnapshot();
                    if (index == 0) first = end;
                    finished[index] = Replication(project, measures, index, seed, start, end);
                    series.Add(index, recorder.Measures, recorder.Values);
                }
                catch (OperationCanceledException) when (stop.IsCancellationRequested)
                {
                    series.Add(index, recorder.Measures, null);
                    if (index == 0) first = run.GetSnapshot();
                    if (cancellationToken.IsCancellationRequested) cancelled = true;
                    return;
                }
                catch (InvalidOperationException error)
                {
                    series.Add(index, recorder.Measures, null);
                    lock (finished)
                        if (fault is null || index + 1 < fault.Value.Number) fault = (index + 1, run.GetSnapshot(), error.Message);
                    stop.Cancel();
                    return;
                }
            }
        }

        var workers = Math.Min(count - next, Environment.ProcessorCount);
        if (workers <= 1) Work();
        else Task.WaitAll(Enumerable.Range(0, workers).Select(_ => Task.Run(Work, CancellationToken.None)).ToArray());

        var experiment = new ExperimentResult(settings.WarmUp, settings.Horizon, count,
            Array.AsReadOnly(finished.OfType<ReplicationResult>().ToArray()))
        { Series = series.Result() };
        if (fault is { } failed)
        {
            var message = count > 1 ? $"Réplica {failed.Number}: {failed.Message}" : failed.Message;
            return new ExecutionResult(failed.Snapshot, ExecutionStatus.Faulted, message) { Experiment = experiment };
        }
        first ??= ProjectRunFactory.Create(project).GetSnapshot();
        if (cancelled || cancellationToken.IsCancellationRequested)
            return new ExecutionResult(first, ExecutionStatus.Cancelled) { Experiment = experiment };
        var stalled = experiment.Replications.Any(replication => replication.Stalled);
        return new ExecutionResult(first, stalled ? ExecutionStatus.Stalled : ExecutionStatus.Completed) { Experiment = experiment };
    }

    internal static ReplicationResult Replication(SimulationProject project, MeasureSet? measures, int index, int seed, NetworkSnapshot start, NetworkSnapshot end)
    {
        var window = WindowStatistics.Between(start, end);
        if (measures is not null) window = window with { Measures = measures.Evaluate(window, end) };
        return new(index + 1, seed, window, end.IsStalled)
        {
            Costs = project.Network.Nodes.Any(node => node.Cost is not null) ? CostSheet.Between(project, start, end) : null
        };
    }
}
