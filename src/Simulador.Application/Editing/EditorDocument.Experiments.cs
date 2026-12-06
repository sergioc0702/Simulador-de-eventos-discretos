using Simulador.Application.Execution;

namespace Simulador.Application.Editing;

public sealed partial class EditorDocument
{
    public void SaveExperiment(string? previousName, SavedExperiment experiment)
    {
        ArgumentNullException.ThrowIfNull(experiment);
        var before = Current.Experiments;
        var previous = previousName is null ? null : FindExperiment(previousName);
        if (before.Any(item => !ReferenceEquals(item, previous)
            && string.Equals(item.Name, experiment.Name, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException($"Ya existe un experimento llamado «{experiment.Name}».");
        if (ReferenceEquals(previous, experiment)) return;
        var after = previous is null ? [.. before, experiment]
            : before.Select(item => ReferenceEquals(item, previous) ? experiment : item).ToArray();
        Current = _history.Execute(Current, new ExperimentsChange(before, after));
    }

    public void DeleteExperiment(string name)
    {
        var previous = FindExperiment(name);
        var before = Current.Experiments;
        Current = _history.Execute(Current, new ExperimentsChange(before,
            before.Where(item => !ReferenceEquals(item, previous)).ToArray()));
    }

    private SavedExperiment FindExperiment(string name) => Current.Experiments.FirstOrDefault(item =>
        string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase))
        ?? throw new ArgumentException($"No se encontró el experimento «{name}».");
}

internal sealed record ExperimentsChange(IReadOnlyList<SavedExperiment> Before, IReadOnlyList<SavedExperiment> After) : EditorChange
{
    public override SimulationProject Apply(SimulationProject project, bool forward) =>
        project with { Experiments = forward ? After : Before };
}
