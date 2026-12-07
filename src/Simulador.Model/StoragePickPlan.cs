using System.Collections.Immutable;

namespace Simulador.Model;

public readonly record struct StorageOrderDefinition(string Name, double Time, int? Type, int Quantity);

/// <summary>When present, the rack releases only stock assigned to its scheduled orders.</summary>
public sealed class StoragePickPlan : IEquatable<StoragePickPlan>
{
    public const int MaxOrders = 1_000;
    public const int MaxQuantity = 1_000_000;
    public StoragePickPlan(IEnumerable<StorageOrderDefinition> orders)
    {
        Orders = [.. orders];
        if (Orders.Length > MaxOrders) throw new ArgumentException($"Usa hasta {MaxOrders:N0} pedidos por almacén.");
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var order in Orders)
        {
            if (string.IsNullOrWhiteSpace(order.Name) || order.Name.Length > 60 || !names.Add(order.Name.Trim()))
                throw new ArgumentException("Escribe un nombre distinto de 1 a 60 caracteres para cada pedido.");
            if (!double.IsFinite(order.Time) || order.Time < 0)
                throw new ArgumentException($"«{order.Name}»: indica una hora en segundos desde el inicio de la corrida.");
            if (order.Type is <= 0 || order.Quantity is < 1 or > MaxQuantity)
                throw new ArgumentException($"«{order.Name}»: usa un tipo positivo o déjalo vacío, y pide de 1 a {MaxQuantity:N0} piezas.");
        }
    }

    public ImmutableArray<StorageOrderDefinition> Orders { get; }

    public bool Equals(StoragePickPlan? other) => other is not null && Orders.AsSpan().SequenceEqual(other.Orders.AsSpan());
    public override bool Equals(object? obj) => obj is StoragePickPlan other && Equals(other);
    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var order in Orders) hash.Add(order);
        return hash.ToHashCode();
    }
}
