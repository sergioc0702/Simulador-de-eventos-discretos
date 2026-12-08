namespace Simulador.Engine.Flow;

/// <param name="Attributes">
/// Values by attribute slot (see <see cref="NetworkRun.AttributeSlot"/>), or null when the entity got none.
/// Never changed once set, so entities made from another one share it.
/// </param>
/// <param name="Held">
/// Units the entity holds, by resource index, or null when none. Never changed once set: taking or giving
/// back units makes a new array.
/// </param>
internal readonly record struct FlowEntity(long Id, double CreatedAt, int Priority, int Type = 1,
    double WaitingTime = 0, int PreferredDestination = -1, double[]? Attributes = null, int[]? Held = null)
{
    /// <summary>Original entities inside this box; null for an empty box or an ordinary entity.</summary>
    internal IReadOnlyList<FlowEntity>? Contents { get; init; }

    /// <summary>The value of the attribute in <paramref name="slot"/>; 0 when the entity did not get it.</summary>
    internal double Attribute(int slot) => Attributes is { } values ? values[slot] : 0;
}
