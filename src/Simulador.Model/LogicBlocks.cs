using System.Collections.ObjectModel;

namespace Simulador.Model;

// Logic blocks: small elements parts go through in zero time (Assign, Release) or wait in (Wait,
// Acquire, Synchronize), and the resources they take units from. Validation runs through
// NetworkDefinition.Validate.

public enum ChangeOperation { Set, Add }

/// <summary>
/// Sets (<see cref="ChangeOperation.Set"/>) or adds to (<see cref="ChangeOperation.Add"/>) an attribute
/// a value drawn from <paramref name="Value"/>; with <see cref="Type"/>, only for parts of that type.
/// </summary>
public sealed record AttributeChange(string Name, ChangeOperation Operation, Distribution Value)
{
    public int? Type { get; init; }

    internal void Validate()
    {
        AttributeAssignment.ValidName(Name);
        if (!Enum.IsDefined(Operation)) throw new ArgumentOutOfRangeException(nameof(Operation));
        ArgumentNullException.ThrowIfNull(Value, nameof(Value));
        Value.Validate(nameof(Value));
        if (Type is { } type) TypedList.ValidType(type, nameof(Type));
    }
}

/// <summary>
/// Changes applied in order to each part that passes, by the type it arrives with; then, with
/// <see cref="NewType"/>, the part becomes that type (counted as consumed and made anew, as in a split).
/// Without changes the block only routes.
/// </summary>
public sealed record AssignDefinition
{
    public const int MaxChanges = 100;
    private readonly ReadOnlyCollection<AttributeChange>? _changes;

    public IReadOnlyList<AttributeChange>? Changes { get => _changes; init => _changes = TypedList.Copy(value); }
    public int? NewType { get; init; }

    internal void Validate()
    {
        if (_changes is { Count: > MaxChanges })
            throw new ArgumentOutOfRangeException(nameof(Changes), _changes.Count, $"An assign block makes at most {MaxChanges} changes.");
        foreach (var change in _changes ?? [])
        {
            if (change is null) throw new ArgumentException("Changes cannot be null.", nameof(Changes));
            change.Validate();
        }
        if (NewType is { } type) TypedList.ValidType(type, nameof(NewType));
    }

    public bool Equals(AssignDefinition? other) =>
        other is not null && NewType == other.NewType && TypedList.SameItems(_changes, other._changes);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(NewType);
        TypedList.AddItems(ref hash, _changes);
        return hash.ToHashCode();
    }
}

/// <summary>
/// <see cref="UntilBelow"/>: a part leaves while the watched element holds fewer than the count.
/// <see cref="Batch"/>: parts leave in groups of the count.
/// </summary>
public enum WaitRule { UntilBelow, Batch }

/// <summary>
/// A line of parts that leave only when <paramref name="Rule"/> allows; <paramref name="WatchedId"/> is the
/// element <see cref="WaitRule.UntilBelow"/> watches. Optional <paramref name="Capacity"/>.
/// </summary>
public sealed record WaitDefinition(WaitRule Rule, int Count, string? WatchedId = null, int? Capacity = null)
{
    public const int MaxCount = 100_000;

    internal void Validate()
    {
        if (!Enum.IsDefined(Rule)) throw new ArgumentOutOfRangeException(nameof(Rule));
        if (Count is < 1 or > MaxCount)
            throw new ArgumentOutOfRangeException(nameof(Count), Count, $"A wait block counts between 1 and {MaxCount} parts.");
        if (Capacity is <= 0) throw new ArgumentOutOfRangeException(nameof(Capacity));
        if (Rule == WaitRule.Batch && Capacity < Count)
            throw new ArgumentException("A wait block that groups parts needs room for a whole group.", nameof(Capacity));
    }
}

public enum ResourceDispatch { Fifo, Priority, FirstFit }

/// <summary><paramref name="Count"/> units (pallets, cards, fixtures) that parts take and give back.</summary>
public sealed record ResourceDefinition(int Count)
{
    public ResourceDispatch Dispatch { get; init; }
    public const int MaxCount = 10_000;

    internal void Validate()
    {
        if (!Enum.IsDefined(Dispatch)) throw new ArgumentException("Elige una regla de asignación de recursos.");
        if (Count is < 1 or > MaxCount)
            throw new ArgumentOutOfRangeException(nameof(Count), Count, $"A resource has between 1 and {MaxCount} units.");
    }
}

/// <summary>
/// Parts wait in line until <paramref name="Units"/> units of <paramref name="ResourceId"/> are free and
/// take them along. The resource dispatch rule orders requests across take blocks.
/// </summary>
public sealed record AcquireDefinition(string ResourceId, int Units = 1, int? Capacity = null)
{
    internal void Validate()
    {
        if (Capacity is <= 0) throw new ArgumentOutOfRangeException(nameof(Capacity));
    }
}

/// <summary>Each part that passes gives back every unit of <paramref name="ResourceId"/> it holds.</summary>
public sealed record ReleaseDefinition(string ResourceId);

/// <summary>
/// Waits for one part from each input and lets them out together; with <paramref name="MatchAttribute"/>,
/// only parts with the same value of that attribute go together.
/// </summary>
public sealed record SynchronizeDefinition(string? MatchAttribute = null);

/// <summary>Sets attributes or the type of each part that passes, in zero time.</summary>
public sealed record AssignNodeDefinition(string Id, AssignDefinition Assign, RoutingDefinition Routing) : FlowNodeDefinition(Id, Routing);
/// <summary>Holds parts until its condition lets them out.</summary>
public sealed record WaitNodeDefinition(string Id, WaitDefinition Wait, RoutingDefinition Routing) : FlowNodeDefinition(Id, Routing);
/// <summary>Units parts take and give back; it never holds or sends parts.</summary>
public sealed record ResourceNodeDefinition(string Id, ResourceDefinition Resource) : FlowNodeDefinition(Id, RoutingDefinition.None);
/// <summary>Parts wait here for units of a resource.</summary>
public sealed record AcquireNodeDefinition(string Id, AcquireDefinition Acquire, RoutingDefinition Routing) : FlowNodeDefinition(Id, Routing);
/// <summary>Parts give back the units of a resource here, in zero time.</summary>
public sealed record ReleaseNodeDefinition(string Id, ReleaseDefinition Release, RoutingDefinition Routing) : FlowNodeDefinition(Id, Routing);
/// <summary>Parts from different inputs wait for each other here.</summary>
public sealed record SynchronizeNodeDefinition(string Id, SynchronizeDefinition Synchronize, RoutingDefinition Routing) : FlowNodeDefinition(Id, Routing);
