using System.Globalization;
using Simulador.Model;

namespace Simulador.Application.Editing;

public sealed partial class EditorDocument
{
    public const int MaxSweepValues = 20;

    public void SaveVariant(string? previousName, ModelScenario variant)
    {
        ArgumentNullException.ThrowIfNull(variant);
        ValidateVariantValues(variant);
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

    public IReadOnlyList<string> GenerateSweep(string parameterName, double from, double to, double step)
    {
        if (!double.IsFinite(from) || !double.IsFinite(to) || !double.IsFinite(step))
            throw new ArgumentException("Escribe valores finitos para «Desde», «Hasta» y «Paso».");
        if (step <= 0) throw new ArgumentException("El paso debe ser mayor que cero.");
        if (from > to) throw new ArgumentException("«Desde» debe ser menor o igual que «Hasta».");
        var parameter = Current.FindParameter(parameterName);
        var before = Current.Variants;
        var names = before.Select(variant => variant.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var generated = new List<ModelScenario>();
        var tolerance = 1e-9 * Math.Max(1, Math.Abs(to));
        for (var index = 0; ; index++)
        {
            var value = from + index * step;
            if (!double.IsFinite(value) || value - to > tolerance) break;
            if (index > 0 && Math.Abs(value - to) <= tolerance) value = to;
            if (generated.Count == MaxSweepValues)
            {
                var count = Math.Max(MaxSweepValues + 1, Math.Floor((to - from) / step) + 1);
                var quantity = double.IsFinite(count) ? $"{count:G} variantes" : $"más de {MaxSweepValues} variantes";
                throw new ArgumentException($"El barrido daría {quantity}; el máximo es {MaxSweepValues}. Aumenta el paso o acorta el rango.");
            }
            var name = $"{parameter.Name} = {value.ToString("G", CultureInfo.InvariantCulture)}";
            if (!names.Add(name)) throw new ArgumentException($"Ya existe una variante llamada «{name}».");
            var variant = new ModelScenario(name, new Dictionary<string, double> { [parameter.Name] = value });
            ValidateVariantValues(variant);
            generated.Add(variant);
            if (value == to) break;
        }
        Current = _history.Execute(Current, new VariantsChange(before, [.. before, .. generated]));
        return Array.AsReadOnly(generated.Select(variant => variant.Name).ToArray());
    }

    private void ValidateVariantValues(ModelScenario variant)
    {
        variant.ValidateValues(Current);
        foreach (var (name, value) in variant.Values)
        {
            var parameter = Current.FindParameter(name);
            if (parameter.Field == ModelParameterField.OperatorCount &&
                MachineNeedingMore(Current.Network, parameter.NodeId, (int)value) is { } machine)
                throw new ArgumentException($"«{variant.Name}»: «{machine.Id}» necesita {machine.Processor.Operators!.Count} operarios de «{parameter.NodeId}» y la variante deja {value}.");
        }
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

    private void ValidateVariantOperatorRequests(FlowNodeDefinition replacement)
    {
        if (Current.Variants.Count == 0 || replacement is not ProcessorNodeDefinition { Processor.Operators: { } request }) return;
        var parameter = Current.Parameters.FirstOrDefault(item =>
            item.NodeId == request.PoolId && item.Field == ModelParameterField.OperatorCount);
        if (parameter is null) return;
        foreach (var variant in Current.Variants)
            if (variant.Values.TryGetValue(parameter.Name, out var value) && value < request.Count)
                throw new ArgumentException($"La variante «{variant.Name}» deja {value} operarios en «{request.PoolId}» y «{replacement.Id}» pediría {request.Count}. Cambia primero la variante.");
    }
}

internal sealed record VariantsChange(IReadOnlyList<ModelScenario> Before, IReadOnlyList<ModelScenario> After) : EditorChange
{
    public override SimulationProject Apply(SimulationProject project, bool forward) =>
        project with { Variants = forward ? After : Before };
}
