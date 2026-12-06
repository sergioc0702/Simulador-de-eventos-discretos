using Simulador.Application;
using Simulador.Application.Execution;

namespace Simulador.Infrastructure.Projects;

internal sealed class SavedExperimentDocument
{
    public required string Name { get; init; }
    public required ProjectDocument Design { get; init; }
    public SavedReplicationDocument[]? Results { get; init; }
}

internal sealed class SavedReplicationDocument
{
    public required int Number { get; init; }
    public required int Seed { get; init; }
    public required long Completed { get; init; }
    public bool Stalled { get; init; }
    public double? MeanWorkInProcess { get; init; }
    public double? MeanWaitingTime { get; init; }
    public double? MeanTimeInSystem { get; init; }
    public double? Cost { get; init; }
    public double? CostPerPart { get; init; }
    public Dictionary<string, double?>? Measures { get; init; }
}

internal static partial class ProjectDocumentMapper
{
    private const int ExperimentVersion = 14;

    private static SavedExperimentDocument WriteExperiment(SavedExperiment experiment, CancellationToken cancellationToken) => new()
    {
        Name = experiment.Name,
        Design = ToDocument(experiment.Design, cancellationToken),
        Results = experiment.Results.Count == 0 ? null : experiment.Results.Select(row => new SavedReplicationDocument
        {
            Number = row.Number, Seed = row.Seed, Completed = row.Completed, Stalled = row.Stalled,
            MeanWorkInProcess = row.MeanWorkInProcess, MeanWaitingTime = row.MeanWaitingTime,
            MeanTimeInSystem = row.MeanTimeInSystem, Cost = row.Cost, CostPerPart = row.CostPerPart,
            Measures = row.Measures.Count == 0 ? null : new Dictionary<string, double?>(row.Measures)
        }).ToArray()
    };

    private static SavedExperiment ReadExperiment(SavedExperimentDocument? experiment, int index, CancellationToken cancellationToken)
    {
        var path = $"$.experiments[{index}]";
        if (experiment?.Design is null)
            throw new ProjectFormatException("Se esperaba un experimento con diseño.", ProjectFormatError.InvalidProject, path);
        if (experiment.Design.Experiments is not null)
            throw new ProjectFormatException("Un diseño guardado no admite otros experimentos.",
                ProjectFormatError.InvalidProject, path + ".design.experiments");
        if (experiment.Design.Variants is not null)
            throw new ProjectFormatException("Un diseño guardado solo admite un modelo activo.",
                ProjectFormatError.InvalidProject, path + ".design.variants");
        try
        {
            var design = FromDocument(experiment.Design, cancellationToken);
            var rows = (experiment.Results ?? []).Select((row, i) => row is null
                ? throw new ProjectFormatException("Se esperaba una réplica.", ProjectFormatError.InvalidProject, $"{path}.results[{i}]")
                : new SavedReplication(row.Number, row.Seed, row.Completed, row.Stalled, row.MeanWorkInProcess,
                    row.MeanWaitingTime, row.MeanTimeInSystem, row.Cost, row.CostPerPart) { Measures = row.Measures ?? [] });
            return new SavedExperiment(experiment.Name, design, rows);
        }
        catch (ProjectFormatException error) when (error.JsonPath is { } errorPath && !errorPath.StartsWith(path, StringComparison.Ordinal))
        {
            throw new ProjectFormatException(error.Message, error.Error, path + ".design" + errorPath[1..], error);
        }
        catch (ArgumentException error)
        {
            throw new ProjectFormatException(error.Message, ProjectFormatError.InvalidProject, path, error);
        }
    }
}
