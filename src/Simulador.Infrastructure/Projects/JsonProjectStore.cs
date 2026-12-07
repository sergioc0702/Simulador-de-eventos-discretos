using Simulador.Application;

namespace Simulador.Infrastructure.Projects;

public sealed class JsonProjectStore : IProjectStore
{
    private readonly JsonProjectCodec _codec = new();

    public async Task<SimulationProject> LoadAsync(string path, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        cancellationToken.ThrowIfCancellationRequested();
        await using var stream = new FileStream(Path.GetFullPath(path), FileMode.Open, FileAccess.Read,
            FileShare.Read | FileShare.Delete, 65536, FileOptions.Asynchronous | FileOptions.SequentialScan);
        return await _codec.ReadAsync(stream, cancellationToken).ConfigureAwait(false);
    }

    public async Task SaveAsync(string path, SimulationProject project, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(project);
        cancellationToken.ThrowIfCancellationRequested();
        await AtomicFile.WriteAsync(path, (stream, token) => _codec.WriteAsync(stream, project, token), cancellationToken).ConfigureAwait(false);
    }
}
