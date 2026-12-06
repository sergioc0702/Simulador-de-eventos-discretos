using Simulador.Model;

namespace Simulador.Application.Editing;

public sealed partial class EditorDocument
{
    public void ExposeParameter(string name, string nodeId, ModelParameterField field)
    {
        if (field == ModelParameterField.Value) throw new ArgumentException("Un valor libre no se vincula a un elemento: usa «Agregar valor libre».");
        var parameter = new ModelParameter(name?.Trim() ?? "", nodeId, field);
        parameter.ValidateName();
        _ = parameter.Read(GetNode(nodeId));
        if (Current.Parameters.Any(item => string.Equals(item.Name, parameter.Name, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException($"Ya existe un parámetro llamado «{parameter.Name}».");
        if (Current.Parameters.Any(item => item.NodeId == nodeId && item.Field == field))
            throw new ArgumentException("Esa propiedad ya tiene un parámetro.");
        Current = _history.Execute(Current, new ParametersChange(Current.Parameters, [.. Current.Parameters, parameter]));
    }

    /// <summary>A number of the model that expressions read as <c>parametro.nombre</c>, created with its parameter.</summary>
    public void AddFreeParameter(string name, double value)
    {
        var parameter = ModelParameter.Free(name?.Trim() ?? "");
        parameter.ValidateName();
        if (!double.IsFinite(value)) throw new ArgumentException($"«{parameter.Name}»: escribe un número finito.");
        if (Current.Parameters.Any(item => string.Equals(item.Name, parameter.Name, StringComparison.OrdinalIgnoreCase)) ||
            Current.Network.Globals.Any(global => string.Equals(global.Name, parameter.Name, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException($"Ya existe un parámetro llamado «{parameter.Name}».");
        var globals = Current.Network.Globals;
        Current = _history.Execute(Current, new ParametersChange(Current.Parameters, [.. Current.Parameters, parameter],
            Globals: new GlobalsChange([.. globals], [.. globals, new GlobalValue(parameter.Name, value)])));
    }

    public void SetParameterValue(string name, double value)
    {
        var parameter = Current.FindParameter(name);
        if (parameter.IsFree)
        {
            var network = parameter.WithValue(Current.Network, value);
            if (!network.Globals.SequenceEqual(Current.Network.Globals))
                Current = _history.Execute(Current, new GlobalsChange([.. Current.Network.Globals], [.. network.Globals]));
            return;
        }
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
        var change = WithoutParameters(Current.Parameters.Where(item => item != parameter).ToArray());
        if (parameter.IsFree)
        {
            var globals = Current.Network.Globals;
            var remaining = globals.Where(global => !string.Equals(global.Name, parameter.NodeId, StringComparison.OrdinalIgnoreCase)).ToArray();
            RequireUnused(parameter.Name, remaining);
            change = change with { Globals = new GlobalsChange([.. globals], remaining) };
        }
        Current = _history.Execute(Current, change);
    }

    /// <summary>Expressions still validate without the free value; otherwise says where it is used.</summary>
    private void RequireUnused(string name, IReadOnlyList<GlobalValue> globals)
    {
        try { Current.Network.WithGlobals(globals).Validate(); }
        catch (ArgumentException error)
        {
            throw new ArgumentException($"«{name}» se usa en una expresión. Cámbiala antes de quitarlo o renombrarlo. {error.Message}", error);
        }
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
        if (original.IsFree) replacement = replacement with { NodeId = replacement.Name };
        replacement.ValidateName();
        if (replacement == original) return;
        var parameters = Current.Parameters;
        if (parameters.Any(item => item != original && string.Equals(item.Name, replacement.Name, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException($"Ya existe un parámetro llamado «{replacement.Name}».");
        GlobalsChange? globals = null;
        if (original.IsFree && original.NodeId != replacement.NodeId)
        {
            var before = Current.Network.Globals;
            var after = before.Select(global => string.Equals(global.Name, original.NodeId, StringComparison.OrdinalIgnoreCase)
                ? global with { Name = replacement.NodeId } : global).ToArray();
            if (!string.Equals(original.NodeId, replacement.NodeId, StringComparison.OrdinalIgnoreCase)) RequireUnused(original.Name, after);
            globals = new GlobalsChange([.. before], after);
        }

        VariantsChange? variants = null;
        if (original.Name != replacement.Name)
        {
            var before = Current.Variants;
            var after = before.Select(variant => RenameOverride(variant, original.Name, replacement.Name)).ToArray();
            if (!before.SequenceEqual(after)) variants = new VariantsChange(before, after);
        }

        Current = _history.Execute(Current, new ParametersChange(parameters,
            parameters.Select(item => item == original ? replacement : item).ToArray(), Variants: variants, Globals: globals));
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
    IReadOnlyList<ModelParameter> Before, IReadOnlyList<ModelParameter> After, NodeChange? Nodes = null, VariantsChange? Variants = null,
    GlobalsChange? Globals = null) : EditorChange
{
    public override SimulationProject Apply(SimulationProject project, bool forward)
    {
        var updated = (Nodes?.Apply(project, forward) ?? project) with { Parameters = forward ? After : Before };
        updated = Globals?.Apply(updated, forward) ?? updated;
        return Variants?.Apply(updated, forward) ?? updated;
    }
}

internal sealed record GlobalsChange(GlobalValue[] Before, GlobalValue[] After) : EditorChange
{
    public override SimulationProject Apply(SimulationProject project, bool forward) => project with
    {
        Network = project.Network.WithGlobals(forward ? After : Before)
    };
}
