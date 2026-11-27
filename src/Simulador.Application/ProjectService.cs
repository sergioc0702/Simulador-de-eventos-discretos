using Simulador.Engine;

namespace Simulador.Application;

/// <summary>Application entry point; the desktop will supply a store without depending on its format.</summary>
public sealed class ProjectService(IProjectStore store)
{
    private readonly IProjectStore _store = store ?? throw new ArgumentNullException(nameof(store));
    public Task<SimulationProject> OpenAsync(string path, CancellationToken cancellationToken = default) =>
        _store.LoadAsync(path, cancellationToken);
    public Task SaveAsync(string path, SimulationProject project, CancellationToken cancellationToken = default) =>
        _store.SaveAsync(path, project, cancellationToken);

    public NetworkRun CreateRun(SimulationProject project)
    {
        ArgumentNullException.ThrowIfNull(project);
        project.Validate();
        return new NetworkRun(project.Network, project.Run.Seed, new SimulationOptions
        {
            MaxEventsAtSameTime = project.Run.MaxEventsAtSameTime,
            MaxTransfersAtSameTime = project.Run.MaxTransfersAtSameTime
        });
    }
}
