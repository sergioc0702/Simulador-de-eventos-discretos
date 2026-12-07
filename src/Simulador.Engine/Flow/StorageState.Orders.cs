using Simulador.Engine.Recording;
using Simulador.Model;

namespace Simulador.Engine.Flow;

internal sealed partial class StorageState
{
    private sealed class OrderBook
    {
        private readonly StorageState _rack;
        private readonly Order[] _orders;
        private readonly LinkedList<Stored> _unassigned = new();
        private readonly LinkedList<Order> _waiting = new();

        internal OrderBook(StorageState rack, StoragePickPlan plan)
        {
            _rack = rack;
            _orders = plan.Orders.Select(definition => new Order(definition)).ToArray();
        }

        internal void Schedule()
        {
            foreach (var order in _orders.OrderBy(order => order.Definition.Time))
                _rack.ScheduleEvent(order.Definition.Time, _ => Activate(order), CalendarEventKind.StorageOrder);
        }

        private void Activate(Order order)
        {
            order.IsActive = true;
            if (_rack.Run.Calendar.InspectsEvents) _rack.Run.Calendar.DescribeCurrentEvent($"Pedido «{order.Definition.Name}»");
            for (var node = _unassigned.First; node is not null && order.NeedsStock;)
            {
                var next = node.Next;
                if (order.Accepts(node.Value.Entity.Type))
                {
                    Assign(order, node.Value);
                    _unassigned.Remove(node);
                }
                node = next;
            }
            if (order.NeedsStock) _waiting.AddLast(order);
            _rack.Run.DrainTransfers();
        }

        internal void Ready(Stored stock)
        {
            // Earlier orders retain priority among compatible requests, even when they filled only in part.
            for (var node = _waiting.First; node is not null; node = node.Next)
            {
                var order = node.Value;
                if (!order.Accepts(stock.Entity.Type)) continue;
                Assign(order, stock);
                if (!order.NeedsStock) _waiting.Remove(node);
                return;
            }
            _unassigned.AddLast(stock);
        }

        private void Assign(Order order, Stored stock)
        {
            order.Allocated++;
            stock.Order = order;
            _rack.QueueForRelease(stock);
        }

        internal IReadOnlyList<StorageOrderProgress> Snapshot() => Array.AsReadOnly(_orders.Select(order =>
        {
            var definition = order.Definition;
            return new StorageOrderProgress(definition.Name, definition.Time, definition.Type, definition.Quantity,
                order.IsActive, order.IsActive ? definition.Quantity - order.Allocated : 0, order.Allocated - order.Picked, order.Picked);
        }).ToArray());
    }

    private sealed class Order(StorageOrderDefinition definition)
    {
        internal StorageOrderDefinition Definition { get; } = definition;
        internal bool IsActive { get; set; }
        internal int Allocated { get; set; }
        internal int Picked { get; set; }
        internal bool NeedsStock => Allocated < Definition.Quantity;
        internal bool Accepts(int type) => Definition.Type is null || Definition.Type == type;
    }
}
