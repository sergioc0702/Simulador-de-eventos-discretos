using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class SetupTests
{
    private static SourceNodeDefinition Source(string id, double first, double interval, long count, int type) =>
        new(id, new SourceDefinition(first, interval, count) { Types = [new TypeShare(type, 1)] }, RoutingDefinition.To("maquina"));

    [Fact]
    public void Type_change_setup_only_when_the_type_differs_from_the_previous_one()
    {
        // Type 1 at 0, 10, 20; type 2 at 5. Process 2 s, changeover 3 s, first entity ready.
        // 1: 0–2 · 2: setup 5–8, 8–10 · 1: setup 10–13, 13–15 · 1: 20–22 (same type, no setup).
        var run = new NetworkRun(new NetworkDefinition(
            Source("a", 0, 10, 3, 1), Source("b", 5, 1, 1, 2),
            new ProcessorNodeDefinition("maquina", new ProcessorDefinition(2) { Setup = new SetupDefinition(3) }, RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.RunUntil(9);
        Assert.False(run.GetNodeSnapshot("maquina").IsSettingUp);
        run.RunUntil(11);
        Assert.True(run.GetNodeSnapshot("maquina").IsSettingUp);
        run.RunUntil(25);
        var machine = run.GetNodeSnapshot("maquina");
        Assert.Equal(2, machine.SetupCount);
        Assert.Equal(6, machine.SetupTime, 12);
        Assert.Equal(8, machine.BusyTime, 12);
        Assert.Equal(11, machine.IdleTime, 12);
        var types = run.GetSnapshot().Types.ToDictionary(type => type.Type);
        Assert.Equal((2 + 5 + 2) / 3d, types[1].MeanTimeInSystem, 12);
        Assert.Equal(5, types[2].MeanTimeInSystem, 12);
    }

    [Fact]
    public void Always_mode_prepares_before_every_entity()
    {
        var run = new NetworkRun(new NetworkDefinition(
            Source("a", 0, 10, 3, 1),
            new ProcessorNodeDefinition("maquina", new ProcessorDefinition(2) { Setup = new SetupDefinition(1, SetupMode.Always) },
                RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.RunUntil(30);
        Assert.Equal(3, run.GetNodeSnapshot("maquina").SetupCount);
        Assert.Equal(3, run.GetStatistics().MeanCompletedTimeInSystem, 12);
    }

    [Fact]
    public void A_failure_interrupts_the_setup_and_it_resumes_afterwards()
    {
        // Setup 4 s from 0, failure at 2 until 5, setup ends at 7. Processing 7–8 is hit by the
        // failure at 7 (5 + 2) until 10, so the entity leaves at 11.
        var run = new NetworkRun(new NetworkDefinition(
            Source("a", 0, 1, 1, 1),
            new ProcessorNodeDefinition("maquina", new ProcessorDefinition(1)
            {
                Setup = new SetupDefinition(4, SetupMode.Always), Breakdowns = new BreakdownDefinition(2, 3)
            }, RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.RunUntil(10.999);
        Assert.Equal(0, run.CompletedCount);
        run.RunUntil(11.001);
        Assert.Equal(1, run.CompletedCount);
        var machine = run.GetNodeSnapshot("maquina");
        Assert.Equal(4, machine.SetupTime, 12);
        Assert.Equal(1, machine.BusyTime, 12);
    }

    [Fact]
    public void Machine_states_including_setup_add_up_to_the_observed_time()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, new ExponentialDistribution(2), long.MaxValue)
                { Types = [new TypeShare(1, 1), new TypeShare(2, 1), new TypeShare(3, 1)] }, RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(3), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(new UniformDistribution(0.2, 1))
            {
                Setup = new SetupDefinition(new TriangularDistribution(0.1, 0.4, 1)),
                Breakdowns = new BreakdownDefinition(new ExponentialDistribution(40), new ExponentialDistribution(3))
            }, RoutingDefinition.To("n")),
            new ProcessorNodeDefinition("n", new ProcessorDefinition(new ExponentialDistribution(1.1))
                { Setup = new SetupDefinition(0.3, SetupMode.Always) }, RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")), seed: 21);
        run.RunUntil(20_000);
        foreach (var id in new[] { "m", "n" })
        {
            var machine = run.GetNodeSnapshot(id);
            Assert.True(machine.SetupCount > 1_000);
            Assert.Equal(run.Now, machine.BusyTime + machine.SetupTime + machine.BlockedTime + machine.IdleTime + machine.DownTime, 6);
        }
    }

    [Fact]
    public void Setup_does_not_change_arrivals()
    {
        static long[] Created(SetupDefinition? setup)
        {
            var run = new NetworkRun(new NetworkDefinition(
                new SourceNodeDefinition("entrada", new SourceDefinition(0, new ExponentialDistribution(2), long.MaxValue)
                    { Types = [new TypeShare(1, 1), new TypeShare(2, 1)] }, RoutingDefinition.To("cola")),
                new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
                new ProcessorNodeDefinition("maquina", new ProcessorDefinition(new ExponentialDistribution(1)) { Setup = setup },
                    RoutingDefinition.To("salida")),
                new SinkNodeDefinition("salida")), seed: 5);
            var created = new long[10];
            for (var i = 0; i < created.Length; i++) { run.RunUntil((i + 1) * 100); created[i] = run.CreatedCount; }
            return created;
        }
        Assert.Equal(Created(null), Created(new SetupDefinition(new ExponentialDistribution(0.5))));
    }

    [Fact]
    public void Invalid_setup_is_rejected_and_definitions_compare_by_value()
    {
        static NetworkDefinition With(SetupDefinition setup) => new(
            new SourceNodeDefinition("s", new SourceDefinition(0, 1, 1), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(1) { Setup = setup }, RoutingDefinition.To("out")),
            new SinkNodeDefinition("out"));
        Assert.ThrowsAny<ArgumentException>(() => With(new SetupDefinition(null!)).Validate());
        Assert.ThrowsAny<ArgumentException>(() => With(new SetupDefinition(-1)).Validate());
        Assert.ThrowsAny<ArgumentException>(() => With(new SetupDefinition(1, (SetupMode)9)).Validate());
        Assert.Equal(new ProcessorDefinition(1) { Setup = new SetupDefinition(2) }, new ProcessorDefinition(1) { Setup = new SetupDefinition(2) });
        Assert.NotEqual(new ProcessorDefinition(1) { Setup = new SetupDefinition(2) },
            new ProcessorDefinition(1) { Setup = new SetupDefinition(2, SetupMode.Always) });
    }
}
