using System.Collections.ObjectModel;

namespace Simulador.Application.Execution;

public sealed record SavedReplication(int Number, int Seed, long Completed, bool Stalled,
    double? MeanWorkInProcess, double? MeanWaitingTime, double? MeanTimeInSystem, double? Cost, double? CostPerPart)
{
    private readonly IReadOnlyDictionary<string, double?> _measures =
        new ReadOnlyDictionary<string, double?>(new Dictionary<string, double?>());

    public IReadOnlyDictionary<string, double?> Measures
    {
        get => _measures;
        init => _measures = new ReadOnlyDictionary<string, double?>(new Dictionary<string, double?>(value, StringComparer.Ordinal));
    }

    internal static SavedReplication From(ReplicationResult replication)
    {
        var window = replication.Window;
        return new(replication.Number, replication.Seed, window.Completed, replication.Stalled,
            Finite(window.MeanWorkInProcess), Finite(window.MeanWaitingTime), Finite(window.MeanTimeInSystem),
            Finite(replication.Costs?.Total), Finite(replication.Costs?.PerCompletedPart))
        {
            Measures = window.Measures.ToDictionary(measure => measure.Name, measure => Finite(measure.Value), StringComparer.Ordinal)
        };
    }

    private static double? Finite(double? value) => value is { } scalar && double.IsFinite(scalar) ? scalar : null;
}

/// <summary>A frozen, named run design and the rows of its last complete run.</summary>
public sealed class SavedExperiment
{
    public SavedExperiment(string name, SimulationProject design, IEnumerable<SavedReplication>? results = null)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Escribe un nombre para el experimento.", nameof(name));
        ArgumentNullException.ThrowIfNull(design);
        Name = name.Trim();
        Design = design.Experiments.Count == 0 && design.Variants.Count == 0
            ? design : design with { Experiments = [], Variants = [] };
        Design.Validate();
        Results = ValidateRows(Design, results?.ToArray() ?? []);
    }

    private SavedExperiment(SavedExperiment original, SavedReplication[] results)
    {
        Name = original.Name;
        Design = original.Design;
        Results = ValidateRows(Design, results);
    }

    public string Name { get; }
    public SimulationProject Design { get; }
    public IReadOnlyList<SavedReplication> Results { get; }

    public SavedExperiment WithResult(ExperimentResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        var settings = Design.Run;
        if (result.WarmUp != settings.WarmUp || result.Horizon != settings.Horizon
            || result.RequestedReplications != settings.Replications || result.Replications.Count != settings.Replications)
            throw new ArgumentException("La corrida completa debe corresponder al diseño guardado.", nameof(result));
        return new(this, result.Replications.Select(SavedReplication.From).ToArray());
    }

    private static IReadOnlyList<SavedReplication> ValidateRows(SimulationProject design, SavedReplication[] rows)
    {
        if (rows.Length != 0 && rows.Length != design.Run.Replications)
            throw new ArgumentException("El experimento debe contener todas las réplicas o estar pendiente.");
        for (var i = 0; i < rows.Length; i++)
        {
            var row = rows[i];
            if (row is null || row.Number != i + 1 || row.Seed != unchecked(design.Run.Seed + i) || row.Completed < 0)
                throw new ArgumentException($"La réplica {i + 1} no corresponde al diseño guardado.");
            if (row.Measures.Count != design.Measures.Count || design.Measures.Any(measure => !row.Measures.ContainsKey(measure.Name)))
                throw new ArgumentException($"Las medidas de la réplica {i + 1} no corresponden al diseño guardado.");
            if (!row.Measures.Values.All(IsFiniteOrMissing) ||
                !IsFiniteOrMissing(row.MeanWorkInProcess) || !IsFiniteOrMissing(row.MeanWaitingTime) ||
                !IsFiniteOrMissing(row.MeanTimeInSystem) || !IsFiniteOrMissing(row.Cost) || !IsFiniteOrMissing(row.CostPerPart))
                throw new ArgumentException($"Los indicadores de la réplica {i + 1} deben ser finitos.");
        }
        return Array.AsReadOnly(rows);
    }

    private static bool IsFiniteOrMissing(double? value) => value is null || double.IsFinite(value.Value);
}
