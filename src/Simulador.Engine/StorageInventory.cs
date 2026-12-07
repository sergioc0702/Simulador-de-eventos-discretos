namespace Simulador.Engine;

/// <summary>Addresses in bays and levels, both starting at one.</summary>
public readonly record struct StorageSlot(int Bay, int Level, long EntityId, int Type, bool IsReady, string? OrderName);

public sealed record StorageInventory(string NodeId, double Time, int Capacity, int Reserved, IReadOnlyList<StorageSlot> Occupied,
    IReadOnlyList<StorageOrderProgress> Orders);

public readonly record struct StorageOrderProgress(string Name, double Time, int? Type, int Quantity,
    bool IsActive, int PendingStock, int Assigned, int Picked);

/// <summary>Occupied addresses to draw, limited independently from the full inventory query.</summary>
public readonly record struct StorageMotion(string NodeId, IReadOnlyList<StorageSlot> Occupied)
{
    public const int MaxShown = 4_000;
}
