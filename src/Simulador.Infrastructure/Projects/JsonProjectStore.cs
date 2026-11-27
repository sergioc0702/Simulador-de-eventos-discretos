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
        var destination = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(destination)!;
        var temporary = Path.Combine(directory, $".{Path.GetFileName(destination)}.{Guid.NewGuid():N}.tmp");
        var created = false;
        try
        {
            await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write,
                FileShare.None, 65536, FileOptions.Asynchronous))
            {
                created = true;
                await _codec.WriteAsync(stream, project, cancellationToken).ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
                stream.Flush(flushToDisk: true);
            }
            cancellationToken.ThrowIfCancellationRequested();
            // Same-directory rename is the commit point. Never truncate the previous project in place.
            File.Move(temporary, destination, overwrite: true);
        }
        finally
        {
            if (created)
            {
                try { File.Delete(temporary); }
                catch (IOException) { /* Cleanup must not hide the original write/commit failure. */ }
                catch (UnauthorizedAccessException) { /* The OS can leave an orphan if cleanup is denied. */ }
            }
        }
    }
}
