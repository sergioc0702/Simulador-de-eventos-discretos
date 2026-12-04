using Simulador.Model;
using Simulador.Testing;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class NetworkTests
{
    private static SourceNodeDefinition Source(string id, string target, long count = 1, double interval = 0,
        double first = 0, int priority = 0) =>
        new(id, new SourceDefinition(first, interval, count, priority), RoutingDefinition.To(target));
    private static QueueNodeDefinition Queue(string id, string target, int? capacity = null,
        QueueDiscipline discipline = QueueDiscipline.Fifo) =>
        new(id, new QueueDefinition(capacity, discipline), RoutingDefinition.To(target));
    private static ProcessorNodeDefinition Machine(string id, string target, double service) =>
        new(id, new ProcessorDefinition(service), RoutingDefinition.To(target));

    [Fact]
    public void Finite_queue_pauses_source_without_losses_or_polling()
    {
        var run = new NetworkRun(new NetworkDefinition(Source("s", "q", count: 4),
            Queue("q", "m", 1), Machine("m", "out", 5), new SinkNodeDefinition("out")));
        run.RunUntil(1);
        Assert.Equal(3, run.CreatedCount);
        Assert.Equal(1, run.GetNodeSnapshot("s").Content);
        Assert.True(run.GetNodeSnapshot("s").IsBlocked);
        Assert.Equal(1, run.GetNodeSnapshot("q").Content);
        Assert.Equal(1, run.GetNodeSnapshot("m").Content);
        Assert.Equal(1, run.PendingEventCount);
        AssertConservation(run);
        run.RunUntil(21);
        Assert.Equal(4, run.CompletedCount);
        Assert.Equal(0, run.PendingEventCount);
        Assert.False(run.IsStalled);
        AssertConservation(run);
    }

    [Fact]
    public void Completed_machine_holds_entity_until_downstream_space_and_excludes_blocked_time_from_busy()
    {
        var run = new NetworkRun(new NetworkDefinition(Source("s", "q1", count: 5),
            Queue("q1", "m1"), Machine("m1", "q2", 1), Queue("q2", "m2", 1),
            Machine("m2", "out", 10), new SinkNodeDefinition("out")));
        run.RunUntil(5);
        var blocked = run.GetNodeSnapshot("m1");
        Assert.True(blocked.IsBlocked);
        Assert.False(blocked.IsProcessing);
        Assert.Equal(3, blocked.CurrentEntityId);
        Assert.Equal(3, blocked.BusyTime);
        Assert.Equal(2, blocked.BlockedTime);
        Assert.Equal(1, run.GetNodeSnapshot("q2").Content);
        AssertConservation(run);
        run.RunUntil(52);
        Assert.Equal(5, run.CompletedCount);
        Assert.Equal(5, run.GetNodeSnapshot("m1").BusyTime);
        Assert.Equal(26, run.GetNodeSnapshot("m1").BlockedTime);
        AssertConservation(run);
    }

    [Theory]
    [InlineData(QueueDiscipline.Fifo, 2)]
    [InlineData(QueueDiscipline.Priority, 3)]
    public void Priority_queue_is_stable_and_never_preempts_active_job(QueueDiscipline discipline, long nextId)
    {
        var run = new NetworkRun(new NetworkDefinition(Source("initial", "q"),
            Source("low", "q", first: 1, priority: 10), Source("high", "q", first: 2, priority: -1),
            Queue("q", "m", discipline: discipline), Machine("m", "out", 5), new SinkNodeDefinition("out")));
        run.RunUntil(3);
        Assert.Equal(1, run.GetNodeSnapshot("m").CurrentEntityId);
        run.Step();
        Assert.Equal(nextId, run.GetNodeSnapshot("m").CurrentEntityId);
        run.RunUntil(16);
        Assert.Equal(3, run.CompletedCount);
        AssertConservation(run);
    }

    [Fact]
    public void Round_robin_distributes_and_skips_full_destinations()
    {
        var routing = new RoutingDefinition(RoutingRule.RoundRobin, new RouteDefinition("a"), new RouteDefinition("b"));
        var run = new NetworkRun(new NetworkDefinition(new SourceNodeDefinition("s", new SourceDefinition(0, 0, 10), routing),
            Queue("a", "ma", 1), Queue("b", "mb", 1), Machine("ma", "out", 2), Machine("mb", "out", 2),
            new SinkNodeDefinition("out")));
        while (run.Step())
        {
            Assert.InRange(run.GetNodeSnapshot("a").Content, 0, 1);
            Assert.InRange(run.GetNodeSnapshot("b").Content, 0, 1);
            AssertConservation(run);
        }
        Assert.Equal(5, run.GetNodeSnapshot("a").ReceivedCount);
        Assert.Equal(5, run.GetNodeSnapshot("b").ReceivedCount);
        Assert.Equal(10, run.CompletedCount);
    }

    [Fact]
    public void Shortest_queue_uses_available_capacity_and_declared_order_for_ties()
    {
        var routing = new RoutingDefinition(RoutingRule.ShortestQueue, new RouteDefinition("a"), new RouteDefinition("b"));
        var run = new NetworkRun(new NetworkDefinition(new SourceNodeDefinition("s", new SourceDefinition(0, 0, 5), routing),
            Queue("a", "ma", 1), Queue("b", "mb", 1), Machine("ma", "out", 100), Machine("mb", "out", 100),
            new SinkNodeDefinition("out")));
        run.RunUntil(1);
        Assert.Equal(1, run.GetNodeSnapshot("s").Content);
        Assert.Equal(2, run.GetNodeSnapshot("a").ReceivedCount);
        Assert.Equal(2, run.GetNodeSnapshot("b").ReceivedCount);
        AssertConservation(run);
        run.RunUntil(301);
        Assert.Equal(5, run.CompletedCount);
    }

    [Fact]
    public void Weighted_routing_is_reproducible_and_zero_weight_is_never_selected()
    {
        var routing = new RoutingDefinition(RoutingRule.Weighted, new RouteDefinition("a", 25),
            new RouteDefinition("b", 75), new RouteDefinition("zero", 0));
        var definition = new NetworkDefinition(new SourceNodeDefinition("s", new SourceDefinition(0, 0, 1000), routing),
            new SinkNodeDefinition("a"), new SinkNodeDefinition("b"), new SinkNodeDefinition("zero"));
        static long[] Trace(NetworkDefinition definition)
        {
            var run = new NetworkRun(definition, seed: 123);
            var trace = new List<long>();
            while (run.Step()) trace.Add(run.GetNodeSnapshot("a").ReceivedCount);
            Assert.Equal(0, run.GetNodeSnapshot("zero").ReceivedCount);
            Assert.InRange(run.GetNodeSnapshot("a").ReceivedCount, 150, 350);
            AssertConservation(run);
            return trace.ToArray();
        }
        Assert.Equal(Trace(definition), Trace(definition));
    }

    [Fact]
    public void Weighted_choices_depend_on_node_id_not_declaration_order()
    {
        var routing = new RoutingDefinition(RoutingRule.Weighted, new RouteDefinition("a", 1), new RouteDefinition("b", 1));
        var split = new SourceNodeDefinition("split", new SourceDefinition(0, 1, 200), routing);
        var unrelated = new SourceNodeDefinition("idle", new SourceDefinition(0, 1, 0), RoutingDefinition.To("idle-out"));
        static string Destinations(params FlowNodeDefinition[] nodes)
        {
            var run = new NetworkRun(new NetworkDefinition(nodes), seed: 42);
            var sequence = new System.Text.StringBuilder();
            long a = 0, b = 0;
            while (run.Step())
            {
                var nowA = run.GetNodeSnapshot("a").ReceivedCount;
                var nowB = run.GetNodeSnapshot("b").ReceivedCount;
                if (nowA > a) sequence.Append('a');
                if (nowB > b) sequence.Append('b');
                (a, b) = (nowA, nowB);
            }
            Assert.Equal(200, a + b);
            return sequence.ToString();
        }

        var original = Destinations(split, new SinkNodeDefinition("a"), new SinkNodeDefinition("b"));
        Assert.Contains('a', original);
        Assert.Contains('b', original);
        Assert.Equal(original, Destinations(new SinkNodeDefinition("b"), new SinkNodeDefinition("a"), split));
        Assert.Equal(original, Destinations(unrelated, new SinkNodeDefinition("idle-out"),
            new SinkNodeDefinition("a"), new SinkNodeDefinition("b"), split));
    }

    [Fact]
    public void Zero_time_queue_cycle_faults_instead_of_hanging()
    {
        var run = new NetworkRun(new NetworkDefinition(Source("s", "a"), Queue("a", "b"), Queue("b", "a")),
            options: new SimulationOptions { MaxTransfersAtSameTime = 10 });
        Assert.Throws<InvalidOperationException>(() => run.Step());
        Assert.True(run.IsFaulted);
        AssertConservation(run);
        Assert.Throws<InvalidOperationException>(() => run.Step());
    }

    [Fact]
    public void Blocked_network_with_no_future_events_is_reported_as_stalled()
    {
        // Each processor holds a finished entity, waiting for the other processor to become free.
        var deadlock = new NetworkRun(new NetworkDefinition(Source("sa", "a"), Source("sb", "b"),
            Machine("a", "b", 1), Machine("b", "a", 1)));
        deadlock.RunUntil(2);
        Assert.True(deadlock.IsStalled);
        Assert.False(deadlock.IsFaulted);
        Assert.Equal(2, deadlock.CreatedCount);
        Assert.Equal(0, deadlock.CompletedCount);
        Assert.Equal(0, deadlock.PendingEventCount);
        AssertConservation(deadlock);
    }

    [Fact]
    public void Invalid_graphs_and_capacities_are_rejected_before_execution()
    {
        Assert.Throws<ArgumentException>(() => new NetworkRun(new NetworkDefinition(Source("s", "missing"))));
        Assert.Throws<ArgumentException>(() => new NetworkRun(new NetworkDefinition(new SinkNodeDefinition("x"), new SinkNodeDefinition("x"))));
        Assert.Throws<ArgumentOutOfRangeException>(() => new NetworkRun(new NetworkDefinition(Queue("q", "out", 0), new SinkNodeDefinition("out"))));
        Assert.Throws<ArgumentException>(() => new NetworkRun(new NetworkDefinition(Queue("q", "q"))));
        Assert.Throws<ArgumentException>(() => new NetworkRun(new NetworkDefinition(Queue("q", "s"), Source("s", "q"))));
        Assert.Throws<ArgumentException>(() => new NetworkRun(new NetworkDefinition(new SourceNodeDefinition("s", new SourceDefinition(0, 1, 1),
            new RoutingDefinition(RoutingRule.Weighted, new RouteDefinition("out", 0))), new SinkNodeDefinition("out"))));
    }

    [Fact]
    public void Graph_copies_input_arrays_and_runs_do_not_share_runtime_state()
    {
        var edges = new[] { new RouteDefinition("out") };
        var routing = new RoutingDefinition(RoutingRule.Fixed, edges);
        var nodes = new FlowNodeDefinition[] { new SourceNodeDefinition("s", new SourceDefinition(0, 0, 1), routing), new SinkNodeDefinition("out") };
        var definition = new NetworkDefinition(nodes);
        edges[0] = new RouteDefinition("missing");
        nodes[0] = new SinkNodeDefinition("replacement");
        var first = new NetworkRun(definition);
        var second = new NetworkRun(definition);
        first.RunUntil(1);
        Assert.Equal(1, first.CompletedCount);
        Assert.Equal(0, second.CreatedCount);
        second.RunUntil(1);
        Assert.Equal(1, second.CompletedCount);
    }

    [Fact]
    public void Cancelled_blocked_run_can_resume_with_same_balances()
    {
        var run = new NetworkRun(new NetworkDefinition(Source("s", "q", count: 10), Queue("q", "m", 1),
            Machine("m", "out", 2), new SinkNodeDefinition("out")));
        run.RunUntil(1);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() => run.RunUntil(30, cancellation.Token));
        AssertConservation(run);
        run.RunUntil(30);
        Assert.Equal(10, run.CompletedCount);
    }

    [Fact]
    public void Merge_notifications_rotate_so_a_backlogged_feeder_cannot_starve_the_other()
    {
        var run = new NetworkRun(new NetworkDefinition(Source("a", "m", count: 10), Source("b", "m", count: 10),
            Machine("m", "out", 1), new SinkNodeDefinition("out")));
        run.RunUntil(2.5);
        Assert.True(run.GetNodeSnapshot("b").DepartedCount > 0);
        Assert.True(run.GetNodeSnapshot("a").DepartedCount > 0);
        AssertConservation(run);
        run.RunUntil(21);
        Assert.Equal(20, run.CompletedCount);
    }

    [Fact]
    public void Event_budget_does_not_limit_transfers_inside_one_calendar_event()
    {
        var definition = new ProductionLineDefinition(new SourceDefinition(0, 0, 1), new QueueDefinition(),
            new ProcessorDefinition(4), new SinkDefinition());
        var run = new ProductionLineRun(definition, new SimulationOptions { MaxEventsAtSameTime = 1 });
        run.RunUntil(5);
        Assert.Equal(1, run.GetSnapshot().CompletedCount);
        Assert.False(run.IsFaulted);
    }

    [Fact]
    public void Transfer_budget_must_be_positive()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new NetworkRun(new NetworkDefinition(),
            options: new SimulationOptions { MaxTransfersAtSameTime = 0 }));
    }

    [Fact]
    public void Blocked_weighted_choices_survive_priority_reordering_and_repeated_wakeups()
    {
        static Dictionary<long, string> Destinations(QueueDiscipline discipline, int seed)
        {
            var fill = new RoutingDefinition(RoutingRule.RoundRobin, new RouteDefinition("a"), new RouteDefinition("b"));
            var split = new RoutingDefinition(RoutingRule.Weighted, new RouteDefinition("a"), new RouteDefinition("b"));
            var run = new NetworkRun(new NetworkDefinition(
                new SourceNodeDefinition("fill", new SourceDefinition(0, 0, 2), fill),
                Source("low", "q", first: 1, priority: 10), Source("high", "q", first: 2, priority: -1),
                new QueueNodeDefinition("q", new QueueDefinition(2, discipline), split),
                Machine("a", "out", 10), Machine("b", "out", 10), new SinkNodeDefinition("out")), seed);
            var destinations = new Dictionary<long, string>();
            while (run.Step())
            {
                foreach (var id in new[] { "a", "b" })
                    if (run.GetNodeSnapshot(id).LastReceivedEntityId is >= 3 and var entityId)
                        destinations[entityId] = id;
                AssertConservation(run);
            }
            Assert.Equal(4, run.CompletedCount);
            return destinations;
        }
        var coveredDifferentChoices = false;
        for (var seed = 0; seed < 8; seed++)
        {
            var fifo = Destinations(QueueDiscipline.Fifo, seed);
            var priority = Destinations(QueueDiscipline.Priority, seed);
            Assert.Equal(fifo.OrderBy(pair => pair.Key), priority.OrderBy(pair => pair.Key));
            coveredDifferentChoices |= fifo[3] != fifo[4];
        }
        Assert.True(coveredDifferentChoices);
    }

    [Fact]
    public void Direct_processor_handoff_wakes_blocked_upstream_and_counts_exact_block_time()
    {
        var run = new NetworkRun(new NetworkDefinition(Source("s", "a", count: 2),
            Machine("a", "b", 1), Machine("b", "out", 10), new SinkNodeDefinition("out")));
        run.RunUntil(22);
        Assert.Equal(2, run.CompletedCount);
        Assert.Equal(2, run.GetNodeSnapshot("a").BusyTime);
        Assert.Equal(9, run.GetNodeSnapshot("a").BlockedTime);
        Assert.Equal(0, run.GetNodeSnapshot("out").MeanWaitingTime);
        Assert.Equal(16, run.GetNodeSnapshot("out").MeanTimeInSystem);
        AssertConservation(run);
    }

    [Fact]
    public void Processor_handoff_scheduling_failure_keeps_entity_at_receiving_processor()
    {
        var run = new NetworkRun(new NetworkDefinition(Source("s", "a"), Machine("a", "b", 1e308),
            Machine("b", "out", 1e308), new SinkNodeDefinition("out")));
        Assert.Throws<InvalidOperationException>(() => run.RunUntil(1.5e308));
        Assert.True(run.IsFaulted);
        Assert.Equal(0, run.GetNodeSnapshot("a").Content);
        Assert.Equal(1, run.GetNodeSnapshot("b").Content);
        AssertConservation(run);
        Assert.Throws<InvalidOperationException>(() => run.Step());
    }

    [Fact]
    public void Legacy_line_adapter_exposes_source_hold_for_finite_queue()
    {
        var run = new ProductionLineRun(new ProductionLineDefinition(new SourceDefinition(0, 0, 4),
            new QueueDefinition(1), new ProcessorDefinition(5), new SinkDefinition()));
        run.RunUntil(1);
        var state = run.GetSnapshot();
        Assert.Equal(1, state.SourceHeldCount);
        Assert.Equal(1, state.WaitingCount);
        Assert.Equal(state.CreatedCount,
            state.CompletedCount + state.SourceHeldCount + state.WaitingCount + state.InServiceCount);
    }

    [Fact]
    public void Equal_priority_waiters_preserve_queue_entry_order()
    {
        var run = new NetworkRun(new NetworkDefinition(Source("s", "q", count: 3, interval: 1),
            Queue("q", "m", discipline: QueueDiscipline.Priority), Machine("m", "out", 5), new SinkNodeDefinition("out")));
        run.RunUntil(5);
        run.Step();
        Assert.Equal(2, run.GetNodeSnapshot("m").CurrentEntityId);
        run.Step();
        Assert.Equal(3, run.GetNodeSnapshot("m").CurrentEntityId);
        AssertConservation(run);
    }

    [Fact]
    public void Long_chain_runs_without_recursive_transfers_or_object_count_limit()
    {
        const int queueCount = 5000;
        var nodes = new List<FlowNodeDefinition> { Source("s", "q0") };
        for (var i = 0; i < queueCount; i++)
            nodes.Add(Queue($"q{i}", i + 1 < queueCount ? $"q{i + 1}" : "out", 1));
        nodes.Add(new SinkNodeDefinition("out"));
        var run = new NetworkRun(new NetworkDefinition(nodes.ToArray()));
        Assert.True(run.Step());
        Assert.Equal(1, run.CompletedCount);
        Assert.Equal(0, run.PendingEventCount);
        AssertConservation(run);
    }

    private static void AssertConservation(NetworkRun run)
    {
        var state = run.GetSnapshot();
        Assert.Equal(state.CreatedCount, state.CompletedCount + state.Nodes.Sum(node => (long)node.Content));
    }
}
