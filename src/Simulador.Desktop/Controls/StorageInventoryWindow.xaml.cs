using System.Globalization;
using System.Windows;
using Simulador.Engine;

namespace Simulador.Desktop.Controls;

public partial class StorageInventoryWindow : Window
{
    internal StorageInventoryWindow(StorageInventory inventory)
    {
        InitializeComponent();
        Title = $"Inventario y pedidos · {inventory.NodeId}";
        var available = inventory.Capacity - inventory.Occupied.Count - inventory.Reserved;
        Summary.Text = $"t = {inventory.Time:0.###} s · {inventory.Occupied.Count:N0} ocupados · {available:N0} disponibles";
        if (inventory.Reserved > 0) Summary.Text += $" · {inventory.Reserved:N0} reservados para transporte";
        Slots.ItemsSource = inventory.Occupied.Select(slot => new
        {
            slot.Bay,
            slot.Level,
            slot.EntityId,
            slot.Type,
            Status = slot.OrderName is not null ? "Asignada" : slot.IsReady ? "Lista" : "En estancia mínima",
            Order = slot.OrderName
        }).ToArray();
        OrderHint.Text = inventory.Orders.Count == 0 ? "Este almacén no tiene pedidos programados."
            : "Las piezas asignadas conservan su hueco hasta que salen del almacén.";
        Orders.ItemsSource = inventory.Orders.Select(order => new
        {
            order.Name,
            Time = order.Time.ToString("0.###", CultureInfo.CurrentCulture),
            Type = order.Type?.ToString(CultureInfo.CurrentCulture) ?? "Cualquiera",
            order.Quantity,
            order.PendingStock,
            order.Assigned,
            order.Picked,
            Status = !order.IsActive ? "Programado" : order.Picked == order.Quantity ? "Retirado" : "Abierto"
        }).ToArray();
    }
}
