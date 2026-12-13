using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class StoragePickingTests
{
    [Fact]
    public void A_piece_keeps_its_slot_and_a_short_order_waits_for_more_stock()
    {
        var run = Create(new StoragePickPlan([new("Rojo", 2, 2, 1), new("Azul", 5, 1, 3)]),
            [new(0, 1, 1), new(0, 1, 2), new(0, 1, 3), new(3, 1, 1), new(7, 1, 1)]);
        run.RunUntil(1);
        Assert.Equal(new[] { (1, 1, 1), (1, 2, 2), (2, 1, 3) }, Slots(run));
        Assert.Equal(0, run.CompletedCount);

        run.RunUntil(2.5);
        Assert.Equal(new[] { (1, 1, 1), (2, 1, 3) }, Slots(run));
        Assert.Equal(1, run.CompletedCount);
        run.RunUntil(4);
        Assert.Equal(new[] { (1, 1, 1), (1, 2, 1), (2, 1, 3) }, Slots(run));

        run.RunUntil(6);
        Assert.Equal((2, 1, 0), Progress(run, "Azul"));
        Assert.Equal(new[] { (2, 1, 3) }, Slots(run));
        run.RunUntil(8);
        Assert.Equal((3, 0, 0), Progress(run, "Azul"));
        Assert.Equal(4, run.CompletedCount);
        Assert.Equal(new[] { (2, 1, 3) }, Slots(run));
    }

    [Fact]
    public void Picked_quantity_excludes_reserved_stock_until_the_piece_leaves()
    {
        var run = Create(new StoragePickPlan([new("Pedido", 1, 1, 2)]),
            [new(0, 2, 1)], stay: 3, blocked: true);
        run.RunUntil(2);
        Assert.Equal((0, 2, 0), Progress(run, "Pedido"));
        run.RunUntil(4);
        Assert.Equal((1, 0, 1), Progress(run, "Pedido"));
        var remaining = Assert.Single(run.GetStorageInventory("almacen").Occupied);
        Assert.Equal("Pedido", remaining.OrderName);
        Assert.Equal((1, 2), (remaining.Bay, remaining.Level));
        run.RunUntil(15);
        Assert.Equal((2, 0, 0), Progress(run, "Pedido"));
        Assert.Empty(run.GetStorageInventory("almacen").Occupied);
    }

    [Fact]
    public void A_pending_order_does_not_block_a_different_type()
    {
        var run = Create(new StoragePickPlan([new("Falta", 1, 1, 1), new("Disponible", 2, 2, 1)]), [new(0, 1, 2)]);
        run.RunUntil(4);
        Assert.Equal((0, 1, 0), Progress(run, "Falta"));
        Assert.Equal((1, 0, 0), Progress(run, "Disponible"));
    }

    [Fact]
    public void Simultaneous_orders_cannot_claim_the_same_piece_twice()
    {
        var run = Create(new StoragePickPlan([new("A", 1, 1, 2), new("B", 1, 1, 2)]),
            [new(0, 3, 1), new(5, 1, 1)]);
        run.RunUntil(4);
        Assert.Equal(3, run.CompletedCount);
        Assert.Equal(1, Progress(run, "A").Item2 + Progress(run, "B").Item2);
        run.RunUntil(6);
        Assert.Equal(4, run.CompletedCount);
        Assert.Equal((2, 0, 0), Progress(run, "A"));
        Assert.Equal((2, 0, 0), Progress(run, "B"));
        Assert.Empty(run.GetStorageInventory("almacen").Occupied);
    }

    private static NetworkRun Create(StoragePickPlan plan, ArrivalRow[] rows, double? stay = null, bool blocked = false)
    {
        var source = new SourceNodeDefinition("entrada", new SourceDefinition(0, 1, rows.Sum(row => row.Quantity))
            { Table = new ArrivalTable(rows) }, RoutingDefinition.To("almacen"));
        var storage = new StorageNodeDefinition("almacen", new StorageDefinition(2, 2, stay is { } seconds ? new ConstantDistribution(seconds) : null)
            { Picking = plan }, RoutingDefinition.To(blocked ? "maquina" : "salida"));
        var sink = new SinkNodeDefinition("salida");
        return new(blocked ? new NetworkDefinition(source, storage,
            new ProcessorNodeDefinition("maquina", new ProcessorDefinition(10), RoutingDefinition.To("salida")), sink) : new NetworkDefinition(source, storage, sink));
    }

    private static (int, int, int)[] Slots(NetworkRun run) =>
        run.GetStorageInventory("almacen").Occupied.Select(row => (row.Bay, row.Level, row.Type)).ToArray();

    private static (int, int, int) Progress(NetworkRun run, string name)
    {
        var order = run.GetStorageInventory("almacen").Orders.Single(row => row.Name == name);
        return (order.Picked, order.PendingStock, order.Assigned);
    }
}
