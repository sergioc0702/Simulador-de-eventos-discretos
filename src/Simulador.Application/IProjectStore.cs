namespace Simulador.Application;

public interface IProjectStore
{
    /// <summary>Returns a complete validated project, never a partially restored runtime.</summary>
    Task<SimulationProject> LoadAsync(string path, CancellationToken cancellationToken = default);
    /// <summary>Validates before committing; propagates cancellation and I/O errors to the caller.</summary>
    Task SaveAsync(string path, SimulationProject project, CancellationToken cancellationToken = default);
}
