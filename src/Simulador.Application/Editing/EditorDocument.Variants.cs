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

    public IReadOnlyList<string> GenerateSweep(string parameterName, double from, double to, double step) =>
        GenerateSweep([new SweepRange(parameterName, from, to, step)]);

    /// <summary>
    /// Adds one variant per combination of the values of up to <see cref="SweepRange.MaxParameters"/> parameters
    /// (the first parameter changes slowest), named «a = 1; b = 2», as one undoable step. At most
    /// <see cref="MaxSweepValues"/> variants.
    /// </summary>
    public IReadOnlyList<string> GenerateSweep(IReadOnlyList<SweepRange> ranges)
    {
        ArgumentNullException.ThrowIfNull(ranges);
        if (ranges.Count is 0 or > SweepRange.MaxParameters)
            throw new ArgumentException($"Elige entre 1 y {SweepRange.MaxParameters} parámetros para el barrido.");
        var axes = new List<(ModelParameter Parameter, IReadOnlyList<double> Values)>();
        var total = 1d;
        foreach (var range in ranges)
        {
            ArgumentNullException.ThrowIfNull(range);
            var parameter = Current.FindParameter(range.Parameter);
            if (axes.Any(axis => ReferenceEquals(axis.Parameter, parameter)))
                throw new ArgumentException($"«{parameter.Name}» aparece dos veces en el barrido.");
            var (values, count) = range.Values(MaxSweepValues);
            axes.Add((parameter, values));
            total *= count;
        }
        if (total > MaxSweepValues)
        {
            var quantity = double.IsFinite(total) ? $"{total:G} variantes" : $"más de {MaxSweepValues} variantes";
            throw new ArgumentException($"El barrido daría {quantity}; el máximo es {MaxSweepValues}. Aumenta el paso o acorta el rango.");
        }

        var before = Current.Variants;
        var names = before.Select(variant => variant.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var generated = new List<ModelScenario>();
        foreach (var combination in Combinations(axes.Select(axis => axis.Values).ToArray()))
        {
            var values = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < axes.Count; i++) values[axes[i].Parameter.Name] = combination[i];
            var name = string.Join("; ", axes.Select((axis, i) => $"{axis.Parameter.Name} = {combination[i].ToString("G", CultureInfo.InvariantCulture)}"));
            if (!names.Add(name)) throw new ArgumentException($"Ya existe una variante llamada «{name}».");
            var variant = new ModelScenario(name, values);
            ValidateVariantValues(variant);
            generated.Add(variant);
        }
        Current = _history.Execute(Current, new VariantsChange(before, [.. before, .. generated]));
        return Array.AsReadOnly(generated.Select(variant => variant.Name).ToArray());
    }

    /// <summary>Every combination, the first list changing slowest.</summary>
    internal static IEnumerable<double[]> Combinations(IReadOnlyList<IReadOnlyList<double>> axes)
    {
        var index = new int[axes.Count];
        if (axes.Any(axis => axis.Count == 0)) yield break;
        while (true)
        {
            yield return index.Select((position, axis) => axes[axis][position]).ToArray();
            var digit = axes.Count - 1;
            while (digit >= 0 && ++index[digit] == axes[digit].Count) index[digit--] = 0;
            if (digit < 0) yield break;
        }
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

/// <summary>The values of one parameter in a sweep: from <see cref="From"/> to <see cref="To"/> every <see cref="Step"/>.</summary>
public sealed record SweepRange(string Parameter, double From, double To, double Step)
{
    public const int MaxParameters = 3;

    /// <summary>
    /// The values, the last one exactly <see cref="To"/> when the steps reach it (within rounding); at most
    /// <paramref name="limit"/> of them, with how many there would be in all.
    /// </summary>
    internal (IReadOnlyList<double> Values, double Count) Values(int limit)
    {
        if (!double.IsFinite(From) || !double.IsFinite(To) || !double.IsFinite(Step))
            throw new ArgumentException("Escribe valores finitos para «Desde», «Hasta» y «Paso».");
        if (Step <= 0) throw new ArgumentException("El paso debe ser mayor que cero.");
        if (From > To) throw new ArgumentException("«Desde» debe ser menor o igual que «Hasta».");
        var values = new List<double>();
        var tolerance = 1e-9 * Math.Max(1, Math.Abs(To));
        for (var index = 0; ; index++)
        {
            var value = From + index * Step;
            if (!double.IsFinite(value) || value - To > tolerance) break;
            if (index > 0 && Math.Abs(value - To) <= tolerance) value = To;
            if (values.Count == limit)
            {
                var count = Math.Max(limit + 1, Math.Floor((To - From) / Step) + 1);
                return (values, count);
            }
            values.Add(value);
            if (value == To) break;
        }
        return (values, values.Count);
    }
}

internal sealed record VariantsChange(IReadOnlyList<ModelScenario> Before, IReadOnlyList<ModelScenario> After) : EditorChange
{
    public override SimulationProject Apply(SimulationProject project, bool forward) =>
        project with { Variants = forward ? After : Before };
}
