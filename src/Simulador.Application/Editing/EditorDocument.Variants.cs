namespace Simulador.Application.Editing;

public sealed partial class EditorDocument
{
    public void SaveVariant(string? previousName, ModelScenario variant)
    {
        ArgumentNullException.ThrowIfNull(variant);
        variant.ValidateValues(Current);
        var before = Current.Variants;
        var previous = previousName is null ? null : FindVariant(previousName);
        if (before.Any(item => !ReferenceEquals(item, previous) &&
            string.Equals(item.Name, variant.Name, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException($"Ya existe una variante llamada «{variant.Name}».");
        if (previous is not null && previous.Name == variant.Name && previous.Values.Count == variant.Values.Count
            && previous.Values.All(pair => variant.Values.TryGetValue(pair.Key, out var value) && pair.Value == value))
            return;
        var after = previous is null ? [.. before, variant] : before.Select(item => item == previous ? variant : item).ToArray();
        Current = _history.Execute(Current, new VariantsChange(before, after));
    }

    public void RemoveVariant(string name)
    {
        var variant = FindVariant(name);
        Current = _history.Execute(Current, new VariantsChange(Current.Variants,
            Current.Variants.Where(item => item != variant).ToArray()));
    }

    private ModelScenario FindVariant(string name) => Current.Variants.FirstOrDefault(item =>
        string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase))
        ?? throw new ArgumentException($"No se encontró la variante «{name}».");
}

internal sealed record VariantsChange(IReadOnlyList<ModelScenario> Before, IReadOnlyList<ModelScenario> After) : EditorChange
{
    public override SimulationProject Apply(SimulationProject project, bool forward) =>
        project with { Variants = forward ? After : Before };
}
