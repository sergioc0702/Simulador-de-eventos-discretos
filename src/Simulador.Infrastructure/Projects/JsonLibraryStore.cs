using System.Text.Json;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Model;

namespace Simulador.Infrastructure.Projects;

/// <summary>One portable group per file, sharing node and layout representations with the project format.</summary>
public sealed class JsonLibraryStore
{
    private const string Format = "simulador-celda";
    private const int Version = 1;

    private sealed record CellDocument(string Format, int Version, int NodeVersion, NodeDocument[] Nodes, LayoutDocument[] Layout);

    public Task SaveAsync(string path, EditorFragment fragment, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var network = new NetworkDefinition([.. fragment.Nodes]);
        var layout = new ProjectLayout(fragment.Positions);
        _ = EditorFragment.FromCell(network, layout);
        var document = ProjectDocumentMapper.ToDocument(new("Celda", network, new(), layout), cancellationToken);
        var cell = new CellDocument(Format, Version, document.Version, document.Nodes, document.Layout!);
        return AtomicFile.WriteAsync(path, (stream, token) =>
            JsonSerializer.SerializeAsync(stream, cell, JsonProjectCodec.Options, token), cancellationToken);
    }

    public async Task<EditorFragment> LoadAsync(string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read,
            FileShare.Read | FileShare.Delete, 65536, FileOptions.Asynchronous | FileOptions.SequentialScan);
        try
        {
            var cell = await JsonSerializer.DeserializeAsync<CellDocument>(stream, JsonProjectCodec.Options, cancellationToken).ConfigureAwait(false);
            if (cell?.Format != Format)
                throw new ProjectFormatException("Selecciona un archivo de celda de Simulador.", ProjectFormatError.InvalidProject);
            if (cell.Version != Version || cell.NodeVersion < 5)
                throw new ProjectFormatException("La versión de esta celda es incompatible. Abre un archivo compatible.", ProjectFormatError.UnsupportedVersion);
            var project = ProjectDocumentMapper.FromDocument(new ProjectDocument
            {
                Name = "Celda", Format = ProjectDocumentMapper.Format, Version = cell.NodeVersion, Nodes = cell.Nodes, Layout = cell.Layout,
                Run = new RunDocument { Horizon = 0, Seed = 0, MaxEventsAtSameTime = 1, MaxTransfersAtSameTime = 1 }
            }, cancellationToken);
            return EditorFragment.FromCell(project.Network, project.Layout!);
        }
        catch (JsonException error)
        {
            throw new ProjectFormatException($"El archivo de celda contiene JSON inválido en {error.Path ?? "$"}. Vuelve a exportar la selección.",
                ProjectFormatError.InvalidJson, error.Path, error);
        }
        catch (ArgumentException error)
        {
            throw new ProjectFormatException(error.Message, ProjectFormatError.InvalidProject, innerException: error);
        }
    }
}
