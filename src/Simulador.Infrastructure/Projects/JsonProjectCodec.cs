using Simulador.Application;
using Simulador.Model;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Simulador.Infrastructure.Projects;

public sealed class JsonProjectCodec
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        MaxDepth = 32,
        Converters =
        {
            new LiteralEnumConverter<FlowNodeKind>(("source", FlowNodeKind.Source), ("queue", FlowNodeKind.Queue),
                ("processor", FlowNodeKind.Processor), ("sink", FlowNodeKind.Sink)),
            new LiteralEnumConverter<RoutingRule>(("fixed", RoutingRule.Fixed), ("roundRobin", RoutingRule.RoundRobin),
                ("shortestQueue", RoutingRule.ShortestQueue), ("weighted", RoutingRule.Weighted)),
            new LiteralEnumConverter<QueueDiscipline>(("fifo", QueueDiscipline.Fifo), ("priority", QueueDiscipline.Priority))
        }
    };

    /// <summary>Writes UTF-8 to a caller-owned stream. Does not close or flush that stream.</summary>
    public async Task WriteAsync(Stream stream, SimulationProject project, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(project);
        cancellationToken.ThrowIfCancellationRequested();
        project.Validate();
        var document = ProjectDocumentMapper.ToDocument(project, cancellationToken);
        await JsonSerializer.SerializeAsync(stream, document, Options, cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
    }

    /// <summary>Reads strict JSON from a caller-owned stream and returns a complete validated project.</summary>
    public async Task<SimulationProject> ReadAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        cancellationToken.ThrowIfCancellationRequested();
        if (!stream.CanRead) throw new ArgumentException("Expected a readable stream.", nameof(stream));
        try
        {
            var document = await JsonSerializer.DeserializeAsync<ProjectDocument>(stream, Options, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            if (document is null)
                throw new ProjectFormatException("Se esperaba un objeto de proyecto JSON.", ProjectFormatError.InvalidJson, "$");
            var project = ProjectDocumentMapper.FromDocument(document, cancellationToken);
            project.Validate();
            cancellationToken.ThrowIfCancellationRequested();
            return project;
        }
        catch (JsonException error)
        {
            throw new ProjectFormatException($"JSON de proyecto inválido en {error.Path ?? "$"}: {error.Message}",
                ProjectFormatError.InvalidJson, error.Path, error);
        }
        catch (ArgumentException error)
        {
            throw new ProjectFormatException($"El proyecto no es válido: {error.Message}",
                ProjectFormatError.InvalidProject, innerException: error);
        }
    }
}
