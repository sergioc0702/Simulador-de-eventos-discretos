using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

/// <summary>Logic blocks on deterministic lines; the expected times are worked out in each comment.</summary>
public sealed class LogicBlockTests
{
    private static SourceNodeDefinition Source(string id, double first, double interval, long count, string target, int type = 1) =>
        new(id, new SourceDefinition(first, interval, count) { Types = [new TypeShare(type, 1)] }, RoutingDefinition.To(target));

    private static ProcessorNodeDefinition Machine(string id, double time, string target) => new(id, new ProcessorDefinition(time), RoutingDefinition.To(target));

    private static RouteDefinition When(string target, string attribute, Comparison comparison, double value) =>
        new(target) { Condition = new AttributeCondition(attribute, comparison, value) };

    private static RoutingDefinition ByAttribute(params RouteDefinition[] routes) => new(RoutingRule.ByAttribute, routes);

    [Fact]
    public void An_assign_block_changes_an_attribute_and_routes_by_the_new_value()
    {
        // The part counts its rounds: 1 at t = 0, 2 at 1 and 3 at 2, when it leaves.
        var run = new NetworkRun(new NetworkDefinition(
            Source("entrada", 0, 1, 1, "contar"),
            new AssignNodeDefinition("contar", new AssignDefinition { Changes = [new AttributeChange("vueltas", ChangeOperation.Add, 1)] },
                ByAttribute(When("salida", "vueltas", Comparison.GreaterOrEqual, 3), new RouteDefinition("maquina"))),
            Machine("maquina", 1, "contar"),
            new SinkNodeDefinition("salida")));
        run.RunUntil(10);
        Assert.Equal(1, run.CompletedCount);
        Assert.Equal(2, run.GetNodeSnapshot("salida").MeanTimeInSystem, 9);
        var block = run.GetNodeSnapshot("contar");
        Assert.Equal((FlowNodeKind.Assign, 3L, 0), (block.Kind, block.ReceivedCount, block.Content));
        Assert.Equal(2, run.GetNodeSnapshot("maquina").ReceivedCount);
    }

    [Fact]
    public void Changing_the_type_consumes_the_part_and_keeps_the_counts_balanced()
    {
        // Changes read the type the part arrives with; then it becomes type 2.
        var run = new NetworkRun(new NetworkDefinition(
            Source("entrada", 0, 1, 4, "pintar"),
            new AssignNodeDefinition("pintar", new AssignDefinition { Changes = [new AttributeChange("color", ChangeOperation.Set, 3) { Type = 1 }], NewType = 2 },
                ByAttribute(When("salida", "color", Comparison.Equal, 3), new RouteDefinition("error"))),
            new SinkNodeDefinition("salida"), new SinkNodeDefinition("error")));
        run.RunUntil(10);
        Assert.Equal(4, run.GetNodeSnapshot("salida").ReceivedCount);
        Assert.Equal((4L, 4L, 4L, 4L, 0L), (run.CreatedCount, run.GeneratedCount, run.ConsumedCount, run.CompletedCount, run.WorkInProcess));
        var types = run.GetTypeStatistics();
        Assert.Equal((1, 4L, 0L, 4L, 0L), (types[0].Type, types[0].CreatedCount, types[0].CompletedCount, types[0].ConsumedCount, types[0].WorkInProcess));
        Assert.Equal((2, 4L, 4L, 0L, 0L), (types[1].Type, types[1].CreatedCount, types[1].CompletedCount, types[1].ConsumedCount, types[1].WorkInProcess));
    }

    [Fact]
    public void Wait_until_below_keeps_the_watched_queue_under_its_limit()
    {
        // Arrivals 0–5, a 4 s machine. «cola» never holds more than 2; the rest wait at «puerta»,
        // which opens again each time the machine takes from «cola» (t = 4, 8…).
        var run = new NetworkRun(new NetworkDefinition(
            Source("entrada", 0, 1, 6, "puerta"),
            new WaitNodeDefinition("puerta", new WaitDefinition(WaitRule.UntilBelow, 2, "cola"), RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
            Machine("maquina", 4, "salida"),
            new SinkNodeDefinition("salida")));
        run.RunUntil(4.5);
        var gate = run.GetNodeSnapshot("puerta");
        Assert.Equal((FlowNodeKind.Wait, 1, true), (gate.Kind, gate.Content, gate.IsWaitingCondition));
        run.RunUntil(100);
        Assert.Equal(6, run.CompletedCount);
        Assert.Equal(2, run.GetNodeSnapshot("cola").MaxContent);
        Assert.Equal(2, run.GetNodeSnapshot("puerta").MaxContent);
        Assert.False(run.GetNodeSnapshot("puerta").IsWaitingCondition);
    }

    [Fact]
    public void Wait_reopens_when_the_watched_machine_empties_even_through_another_element()
    {
        // «puerta» lets a part through only while «maquina» (behind «cola») is empty: one part at a
        // time, finishing at 4, 8 … 24. Times in the system: 4, 7, 10, 13, 16, 19 → mean 11.5.
        var run = new NetworkRun(new NetworkDefinition(
            Source("entrada", 0, 1, 6, "puerta"),
            new WaitNodeDefinition("puerta", new WaitDefinition(WaitRule.UntilBelow, 1, "maquina"), RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
            Machine("maquina", 4, "salida"),
            new SinkNodeDefinition("salida")));
        run.RunUntil(23.9);
        Assert.Equal(5, run.CompletedCount);
        run.RunUntil(30);
        Assert.Equal(6, run.CompletedCount);
        Assert.Equal(11.5, run.GetNodeSnapshot("salida").MeanTimeInSystem, 9);
        Assert.Equal(1, run.GetNodeSnapshot("cola").MaxContent);
    }

    [Fact]
    public void Wait_for_a_batch_lets_the_parts_out_in_groups()
    {
        // Arrivals 0–6 in groups of 3: out at 2 and 5, waits 2, 1, 0 each; the seventh stays.
        var run = new NetworkRun(new NetworkDefinition(
            Source("entrada", 0, 1, 7, "lote"),
            new WaitNodeDefinition("lote", new WaitDefinition(WaitRule.Batch, 3), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.RunUntil(4.5);
        Assert.Equal(3, run.CompletedCount);
        run.RunUntil(20);
        Assert.Equal(6, run.CompletedCount);
        Assert.Equal(1, run.GetNodeSnapshot("salida").MeanWaitingTime, 9);
        var batch = run.GetNodeSnapshot("lote");
        Assert.Equal((1, true), (batch.Content, batch.IsWaitingCondition));
        Assert.Equal(1, batch.MeanWaitingTime, 9);
    }

    [Fact]
    public void A_resource_caps_the_parts_between_take_and_release()
    {
        // Two cards, arrivals 0–9, a 3 s machine: completions every 3 s up to 30. Cards in use:
        // 1 in [0, 1), 2 in [1, 27), 1 in [27, 30): 56 card-seconds, 0.7 of 2 cards over 40 s.
        var run = new NetworkRun(new NetworkDefinition(
            Source("entrada", 0, 1, 10, "tomar"),
            new AcquireNodeDefinition("tomar", new AcquireDefinition("tarjetas"), RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
            Machine("maquina", 3, "soltar"),
            new ReleaseNodeDefinition("soltar", new ReleaseDefinition("tarjetas"), RoutingDefinition.To("salida")),
            new ResourceNodeDefinition("tarjetas", new ResourceDefinition(2)),
            new SinkNodeDefinition("salida")));
        run.RunUntil(2.5);
        var take = run.GetNodeSnapshot("tomar");
        Assert.Equal((FlowNodeKind.Acquire, 1, true), (take.Kind, take.Content, take.IsWaitingCondition));
        Assert.Equal(1, run.GetNodeSnapshot("tarjetas").WaitingRequests);
        run.RunUntil(40);
        Assert.Equal(10, run.CompletedCount);
        var cards = run.GetNodeSnapshot("tarjetas");
        Assert.Equal((FlowNodeKind.Resource, 0, 2), (cards.Kind, cards.Content, cards.MaxContent));
        Assert.Equal(0.7, cards.Utilization, 9);
        Assert.Equal(28, cards.BusyTime, 9);
    }

    [Fact]
    public void Parts_give_back_their_units_when_they_leave_the_plant()
    {
        // Each part takes both units and never meets a release block: the sink returns them.
        var run = new NetworkRun(new NetworkDefinition(
            Source("entrada", 0, 1, 3, "tomar"),
            new AcquireNodeDefinition("tomar", new AcquireDefinition("palés", 2), RoutingDefinition.To("maquina")),
            Machine("maquina", 0.5, "salida"),
            new ResourceNodeDefinition("palés", new ResourceDefinition(2)),
            new SinkNodeDefinition("salida")));
        run.RunUntil(10);
        Assert.Equal(3, run.CompletedCount);
        Assert.Equal(0, run.GetNodeSnapshot("palés").Content);
    }

    [Fact]
    public void Take_blocks_are_served_in_the_order_their_parts_started_waiting()
    {
        // One unit. A1 takes it at 0 (2 s machine); B1 waits from 0.5, A2 from 1. At 2 the unit goes
        // to B1, which finishes at 4 (3.5 s in the plant); A2 then finishes at 6.
        var run = new NetworkRun(new NetworkDefinition(
            Source("a", 0, 1, 2, "tomar-a"),
            Source("b", 0.5, 1, 1, "tomar-b"),
            new AcquireNodeDefinition("tomar-a", new AcquireDefinition("llave"), RoutingDefinition.To("maquina-a")),
            new AcquireNodeDefinition("tomar-b", new AcquireDefinition("llave"), RoutingDefinition.To("maquina-b")),
            Machine("maquina-a", 2, "soltar-a"),
            Machine("maquina-b", 2, "soltar-b"),
            new ReleaseNodeDefinition("soltar-a", new ReleaseDefinition("llave"), RoutingDefinition.To("salida-a")),
            new ReleaseNodeDefinition("soltar-b", new ReleaseDefinition("llave"), RoutingDefinition.To("salida-b")),
            new ResourceNodeDefinition("llave", new ResourceDefinition(1)),
            new SinkNodeDefinition("salida-a"), new SinkNodeDefinition("salida-b")));
        run.RunUntil(20);
        Assert.Equal(3, run.CompletedCount);
        Assert.Equal(3.5, run.GetNodeSnapshot("salida-b").MeanTimeInSystem, 9);
        // A1: 2 s in the plant, none waiting; A2: from 1 to 6, waiting at «tomar-a» from 1 to 4.
        Assert.Equal(3.5, run.GetNodeSnapshot("salida-a").MeanTimeInSystem, 9);
        Assert.Equal(1.5, run.GetNodeSnapshot("salida-a").MeanWaitingTime, 9);
    }

    [Fact]
    public void Splitting_and_assembling_return_the_units_of_what_is_consumed()
    {
        // Split without a new type: the original keeps its unit, the copies have none. Assembly:
        // both parts give theirs back and the product starts without any.
        var split = new NetworkRun(new NetworkDefinition(
            Source("entrada", 0, 10, 2, "tomar"),
            new AcquireNodeDefinition("tomar", new AcquireDefinition("molde"), RoutingDefinition.To("cortar")),
            new ProcessorNodeDefinition("cortar", new ProcessorDefinition(1) { Split = new SplitDefinition(3) }, RoutingDefinition.To("salida")),
            new ResourceNodeDefinition("molde", new ResourceDefinition(1)),
            new SinkNodeDefinition("salida")));
        split.RunUntil(30);
        Assert.Equal(6, split.CompletedCount);
        Assert.Equal((0, 1), (split.GetNodeSnapshot("molde").Content, split.GetNodeSnapshot("molde").MaxContent));

        var assembly = new NetworkRun(new NetworkDefinition(
            Source("asientos", 0, 10, 1, "tomar-asiento", type: 1),
            Source("patas", 0, 10, 1, "tomar-pata", type: 2),
            new AcquireNodeDefinition("tomar-asiento", new AcquireDefinition("bandejas"), RoutingDefinition.To("ensamble")),
            new AcquireNodeDefinition("tomar-pata", new AcquireDefinition("bandejas"), RoutingDefinition.To("ensamble")),
            new ProcessorNodeDefinition("ensamble", new ProcessorDefinition(1) { Assembly = new AssemblyDefinition(3, new PartCount(1, 1), new PartCount(2, 1)) },
                RoutingDefinition.To("salida")),
            new ResourceNodeDefinition("bandejas", new ResourceDefinition(2)),
            new SinkNodeDefinition("salida")));
        assembly.RunUntil(30);
        Assert.Equal(1, assembly.CompletedCount);
        Assert.Equal((0, 2), (assembly.GetNodeSnapshot("bandejas").Content, assembly.GetNodeSnapshot("bandejas").MaxContent));
    }

    [Fact]
    public void Synchronize_lets_one_part_of_each_input_out_together()
    {
        // «a» at 0 and 5, «b» at 5 and 10: pairs leave at 5 and 10; «a» waits 5 s each time.
        var run = new NetworkRun(new NetworkDefinition(
            Source("a", 0, 5, 2, "juntar"),
            Source("b", 5, 5, 2, "juntar"),
            new SynchronizeNodeDefinition("juntar", new SynchronizeDefinition(), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.RunUntil(4.9);
        var block = run.GetNodeSnapshot("juntar");
        Assert.Equal((FlowNodeKind.Synchronize, 1, true), (block.Kind, block.Content, block.IsWaitingCondition));
        run.RunUntil(5.1);
        Assert.Equal(2, run.CompletedCount);
        run.RunUntil(20);
        Assert.Equal(4, run.CompletedCount);
        Assert.Equal(2.5, run.GetNodeSnapshot("salida").MeanWaitingTime, 9);
    }

    [Fact]
    public void Synchronize_by_attribute_pairs_equal_values_and_a_lone_part_does_not_hold_the_others()
    {
        // Orders: «orden» 1 at 0 and 2 at 1. Pieces: 2 at 2 and 1 at 3. Order 2 leaves at 2 although
        // order 1 waits since 0. Waits: type 2 → 1 and 0; type 1 → 3 and 0.
        static SourceDefinition Table(params ArrivalRow[] rows) => new(0, 1, rows.Length)
        {
            Table = new ArrivalTable(rows),
            Attributes = [new AttributeAssignment("orden", 1) { Type = 1 }, new AttributeAssignment("orden", 2) { Type = 2 }]
        };
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("pedidos", Table(new ArrivalRow(0, 1, 1), new ArrivalRow(1, 1, 2)), RoutingDefinition.To("juntar")),
            new SourceNodeDefinition("piezas", Table(new ArrivalRow(2, 1, 2), new ArrivalRow(3, 1, 1)), RoutingDefinition.To("juntar")),
            new SynchronizeNodeDefinition("juntar", new SynchronizeDefinition("orden"), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.RunUntil(2.5);
        Assert.Equal(2, run.CompletedCount);
        run.RunUntil(10);
        Assert.Equal(4, run.CompletedCount);
        var types = run.GetTypeStatistics();
        Assert.Equal(1.5, types[0].MeanWaitingTime, 9);
        Assert.Equal(0.5, types[1].MeanWaitingTime, 9);
    }
}
