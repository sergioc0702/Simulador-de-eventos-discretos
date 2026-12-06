using System.Collections.ObjectModel;
using Simulador.Model;

namespace Simulador.Application;

/// <summary>Named overrides. A parameter absent from the variant inherits its base value.</summary>
public sealed class ModelScenario
{
    public const string BaseName = "Modelo base";

    public ModelScenario(string name, IReadOnlyDictionary<string, double> values)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Any(char.IsControl))
            throw new ArgumentException("Escribe un nombre para la variante, sin caracteres de control.");
        ArgumentNullException.ThrowIfNull(values);
        Name = name.Trim();
        if (string.Equals(Name, BaseName, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"«{BaseName}» está reservado para la corrida sin variantes.");
        Values = new ReadOnlyDictionary<string, double>(new Dictionary<string, double>(values, StringComparer.OrdinalIgnoreCase));
    }

    public string Name { get; }
    public IReadOnlyDictionary<string, double> Values { get; }

    /// <summary>Creates an independent project snapshot for one run.</summary>
    public SimulationProject Materialize(SimulationProject project)
    {
        var network = project.Network;
        foreach (var (name, value) in Values) network = project.FindParameter(name).WithValue(network, value);
        return project with { Network = network, Variants = [] };
    }

    internal void ValidateValues(SimulationProject project)
    {
        foreach (var (name, value) in Values) project.FindParameter(name).ValidateValue(project.Network, value);
    }
}
