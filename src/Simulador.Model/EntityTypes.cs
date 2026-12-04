using System.Collections.ObjectModel;

namespace Simulador.Model;

/// <summary>Share of a source's entities that receive <paramref name="Type"/>, by relative weight.</summary>
public sealed record TypeShare(int Type, double Weight);

/// <summary>Processing time a machine uses for entities of <paramref name="Type"/>.</summary>
public sealed record TypeTime(int Type, Distribution Time);

internal static class TypedList
{
    internal const int MinimumType = 1;

    /// <summary>Defensive copy; an empty list means "not configured" and is stored as null.</summary>
    internal static ReadOnlyCollection<T>? Copy<T>(IEnumerable<T>? items)
    {
        if (items is null) return null;
        var array = items.ToArray();
        return array.Length == 0 ? null : Array.AsReadOnly(array);
    }

    internal static bool SameItems<T>(IReadOnlyList<T>? left, IReadOnlyList<T>? right) =>
        left is null ? right is null : right is not null && left.SequenceEqual(right);

    internal static void AddItems<T>(ref HashCode hash, IReadOnlyList<T>? items)
    {
        if (items is null) return;
        foreach (var item in items) hash.Add(item);
    }

    internal static void ValidType(int type, string name)
    {
        if (type < MinimumType) throw new ArgumentOutOfRangeException(name, type, "Entity types start at 1.");
    }

    internal static void Unique(IEnumerable<int> types, string name)
    {
        var seen = new HashSet<int>();
        foreach (var type in types)
            if (!seen.Add(type)) throw new ArgumentException($"Entity type {type} appears more than once.", name);
    }
}
