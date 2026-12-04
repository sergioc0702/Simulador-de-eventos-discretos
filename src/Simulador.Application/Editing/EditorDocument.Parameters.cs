using Simulador.Model;

namespace Simulador.Application.Editing;

public sealed partial class EditorDocument
{
    public void ExposeParameter(string name, string nodeId, ModelParameterField field)
    {
        var parameter = new ModelParameter(name?.Trim() ?? "", nodeId, field);
        parameter.ValidateName();
        _ = parameter.Read(GetNode(nodeId));
        if (Current.Parameters.Any(item => string.Equals(item.Name, parameter.Name, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException($"Ya existe un parámetro llamado «{parameter.Name}».");
        if (Current.Parameters.Any(item => item.NodeId == nodeId && item.Field == field))
            throw new ArgumentException("Esa propiedad ya tiene un parámetro.");
        Current = _history.Execute(Current, new ParametersChange(Current.Parameters, [.. Current.Parameters, parameter]));
    }

    public void SetParameterValue(string name, double value)
    {
        var parameter = Current.FindParameter(name);
        var replacement = parameter.WithValue(GetNode(parameter.NodeId), value);
        if (replacement is OperatorPoolNodeDefinition group &&
            MachineNeedingMore(Current.Network, group.Id, group.Pool.Count) is { } affectedMachine)
            throw new ArgumentException($"«{affectedMachine.Id}» necesita {affectedMachine.Processor.Operators!.Count} operarios de «{group.Id}».");
        ReplaceNode(replacement);
    }

    private static ProcessorNodeDefinition? MachineNeedingMore(NetworkDefinition network, string poolId, int count) =>
        network.Nodes.OfType<ProcessorNodeDefinition>().FirstOrDefault(machine =>
            machine.Processor.Operators is { } request && request.PoolId == poolId && request.Count > count);

    public void RemoveParameter(string name)
    {
        var parameter = Current.FindParameter(name);
        Current = _history.Execute(Current, WithoutParameters(Current.Parameters.Where(item => item != parameter).ToArray()));
    }

    public void UpdateParameter(string name, string newName, string? description, string? group)
    {
        var original = Current.FindParameter(name);
        var replacement = original with
        {
            Name = newName?.Trim() ?? "",
            Description = OptionalText(description),
            Group = OptionalText(group)
        };
        replacement.ValidateName();
        if (replacement == original) return;
        var parameters = Current.Parameters;
        if (parameters.Any(item => item != original && string.Equals(item.Name, replacement.Name, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException($"Ya existe un parámetro llamado «{replacement.Name}».");

        VariantsChange? variants = null;
        if (original.Name != replacement.Name)
        {
            var before = Current.Variants;
            var after = before.Select(variant => RenameOverride(variant, original.Name, replacement.Name)).ToArray();
            if (!before.SequenceEqual(after)) variants = new VariantsChange(before, after);
        }

        Current = _history.Execute(Current, new ParametersChange(parameters,
            parameters.Select(item => item == original ? replacement : item).ToArray(), Variants: variants));
    }

    private static string? OptionalText(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static ModelScenario RenameOverride(ModelScenario variant, string oldName, string newName)
    {
        if (!variant.Values.TryGetValue(oldName, out var value)) return variant;
        var values = new Dictionary<string, double>(variant.Values, StringComparer.OrdinalIgnoreCase);
        values.Remove(oldName);
        values.Add(newName, value);
        return new ModelScenario(variant.Name, values);
    }

    private ParametersChange WithoutParameters(IReadOnlyList<ModelParameter> remaining, NodeChange? nodes = null)
    {
        var names = remaining.Select(parameter => parameter.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var before = Current.Variants;
        var after = before.Select(variant => variant.Values.Keys.All(names.Contains) ? variant :
            new ModelScenario(variant.Name, variant.Values.Where(pair => names.Contains(pair.Key))
                .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase))).ToArray();
        return new ParametersChange(Current.Parameters, remaining, nodes,
            before.SequenceEqual(after) ? null : new VariantsChange(before, after));
    }
}

internal sealed record ParametersChange(
    IReadOnlyList<ModelParameter> Before, IReadOnlyList<ModelParameter> After, NodeChange? Nodes = null, VariantsChange? Variants = null) : EditorChange
{
    public override SimulationProject Apply(SimulationProject project, bool forward)
    {
        var updated = (Nodes?.Apply(project, forward) ?? project) with { Parameters = forward ? After : Before };
        return Variants?.Apply(updated, forward) ?? updated;
    }
}
