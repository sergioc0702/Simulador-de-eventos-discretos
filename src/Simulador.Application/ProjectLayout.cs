namespace Simulador.Application;

public readonly record struct NodePosition(double X, double Y)
{
    public const double MaxCoordinate = 1_000_000;
    public void Validate()
    {
        if (!double.IsFinite(X) || !double.IsFinite(Y) || X < 0 || Y < 0 || X > MaxCoordinate || Y > MaxCoordinate)
            throw new ArgumentOutOfRangeException(nameof(X), "Las posiciones deben estar entre 0 y 1.000.000.");
    }
}

public sealed class ProjectLayout
{
    public ProjectLayout(IEnumerable<KeyValuePair<string, NodePosition>> positions)
    {
        ArgumentNullException.ThrowIfNull(positions);
        var copy = new Dictionary<string, NodePosition>(StringComparer.Ordinal);
        foreach (var pair in positions)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(pair.Key);
            pair.Value.Validate();
            if (!copy.TryAdd(pair.Key, pair.Value)) throw new ArgumentException("Posición de nodo duplicada.");
        }
        Positions = new System.Collections.ObjectModel.ReadOnlyDictionary<string, NodePosition>(copy);
    }
    public IReadOnlyDictionary<string, NodePosition> Positions { get; }
    public void Validate(IEnumerable<string> nodeIds)
    {
        var ids = new HashSet<string>(nodeIds, StringComparer.Ordinal);
        if (Positions.Keys.Any(id => !ids.Contains(id))) throw new ArgumentException("Una posición hace referencia a un nodo inexistente.");
    }
}
