namespace Simulador.Application.Execution;

public sealed record BatchItem(string Name, ExecutionResult Result);
public sealed record BatchProgress(int Index, int Count, string Name);
public enum BatchStatus { Completed, Cancelled, Faulted }
public sealed record BatchResult(BatchStatus Status, IReadOnlyList<BatchItem> Items, string? Error = null);

public static class VariantBatch
{
    public static Task<BatchResult> RunAsync(SimulationProject project, IProgress<BatchProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(project);
        return Task.Run(() => Run(project, progress, cancellationToken));
    }

    private static async Task<BatchResult> Run(SimulationProject project, IProgress<BatchProgress>? progress, CancellationToken token)
    {
        var snapshots = new List<(string Name, SimulationProject Project)>();
        foreach (var variant in project.Variants.Prepend(null))
        {
            if (token.IsCancellationRequested) return new(BatchStatus.Cancelled, []);
            var name = variant?.Name ?? ModelScenario.BaseName;
            try
            {
                var snapshot = variant?.Materialize(project) ?? project with { Variants = [] };
                snapshot.Validate();
                snapshots.Add((name, snapshot));
            }
            catch (ArgumentException error)
            {
                return new(BatchStatus.Faulted, [], $"«{name}»: {error.Message}");
            }
        }

        var results = new List<BatchItem>();
        var runner = new ProjectRunner();
        foreach (var (name, snapshot) in snapshots)
        {
            if (token.IsCancellationRequested) return new(BatchStatus.Cancelled, results.AsReadOnly());
            progress?.Report(new(results.Count + 1, snapshots.Count, name));
            try
            {
                var result = await runner.RunAsync(snapshot, token).ConfigureAwait(false);
                if (result.Status != ExecutionStatus.Cancelled || result.Experiment is { Replications.Count: > 0 })
                    results.Add(new(name, result));
                if (result.Status == ExecutionStatus.Cancelled) return new(BatchStatus.Cancelled, results.AsReadOnly());
                if (result.Status == ExecutionStatus.Faulted)
                    return new(BatchStatus.Faulted, results.AsReadOnly(), $"«{name}»: {result.Error}");
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                return new(BatchStatus.Cancelled, results.AsReadOnly());
            }
            catch (InvalidOperationException error)
            {
                return new(BatchStatus.Faulted, results.AsReadOnly(), $"«{name}»: {error.Message}");
            }
        }
        return new(BatchStatus.Completed, results.AsReadOnly());
    }
}
