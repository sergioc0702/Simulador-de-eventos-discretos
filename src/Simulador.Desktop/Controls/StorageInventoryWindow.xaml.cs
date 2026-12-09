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
        Summary.Text = $"Huecos ocupados · {inventory.Occupied.Count:N0} de {inventory.Capacity:N0}";
        Availability.Text = $"Instante {inventory.Time:0.###} s · Disponibles {available:N0}";
        if (inventory.Reserved > 0) Availability.Text += $" · Reservados para transporte {inventory.Reserved:N0}";
        Slots.Visibility = inventory.Occupied.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        EmptySlots.Visibility = inventory.Occupied.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        Slots.ItemsSource = inventory.Occupied.Select(slot => new
        {
            slot.Bay,
            slot.Level,
            slot.EntityId,
            slot.Type,
            Status = slot.OrderName is not null ? "Asignada" : slot.IsReady ? "Lista" : "En estancia mínima",
            Order = slot.OrderName ?? "Sin pedido"
        }).ToArray();
        OrderProgress.Visibility = inventory.Orders.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
        EmptyOrders.Visibility = inventory.Orders.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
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
