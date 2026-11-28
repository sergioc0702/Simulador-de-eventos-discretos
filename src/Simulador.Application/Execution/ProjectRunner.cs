using Simulador.Engine;

namespace Simulador.Application.Execution;

public enum ExecutionStatus { Completed, Cancelled, Stalled, Faulted }
public sealed record ExecutionResult(NetworkSnapshot Snapshot, ExecutionStatus Status, string? Error = null);

public sealed class ProjectRunner
{
    public Task<ExecutionResult> RunAsync(SimulationProject project, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(project);
        return Task.Run(() =>
        {
            var run = ProjectRunFactory.Create(project);
            try
            {
                run.RunUntil(project.Run.Horizon, cancellationToken);
                return new ExecutionResult(run.GetSnapshot(), run.IsStalled ? ExecutionStatus.Stalled : ExecutionStatus.Completed);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return new ExecutionResult(run.GetSnapshot(), ExecutionStatus.Cancelled);
            }
            catch (InvalidOperationException error)
            {
                return new ExecutionResult(run.GetSnapshot(), ExecutionStatus.Faulted, error.Message);
            }
        }, cancellationToken);
    }
}
