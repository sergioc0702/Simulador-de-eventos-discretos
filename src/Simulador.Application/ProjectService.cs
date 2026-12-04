namespace Simulador.Application;

/// <summary>
/// Opens and saves projects through a store supplied by the host, without depending on its format.
/// Running a project is ProjectRunner's job; this service never hands out a mutable engine run.
/// </summary>
public sealed class ProjectService(IProjectStore store)
{
    private readonly IProjectStore _store = store ?? throw new ArgumentNullException(nameof(store));
    public Task<SimulationProject> OpenAsync(string path, CancellationToken cancellationToken = default) =>
        _store.LoadAsync(path, cancellationToken);
    public Task SaveAsync(string path, SimulationProject project, CancellationToken cancellationToken = default) =>
        _store.SaveAsync(path, project, cancellationToken);
}
