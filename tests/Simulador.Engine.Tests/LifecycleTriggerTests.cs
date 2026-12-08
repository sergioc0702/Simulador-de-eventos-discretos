using Simulador.Model;
using Simulador.Model.Expressions;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class LifecycleTriggerTests
{
    [Fact]
    public void Machine_events_and_messages_follow_calendar_order()
    {
        var triggers = new TriggerDefinition([], [])
        {
            Lifecycle =
            [
                Rule(TriggerMoment.Reset, "esta.orden = 1"),
                Rule(TriggerMoment.Enter, "esta.orden = esta.orden * 10 + 2"),
                Rule(TriggerMoment.SetupComplete, "esta.orden = esta.orden * 10 + 3"),
                Rule(TriggerMoment.ProcessComplete, "esta.orden = esta.orden * 10 + 4", "enviar receiver | 1 | 2", "enviar receiver | 1 | 3"),
                Rule(TriggerMoment.Exit, "esta.orden = esta.orden * 10 + 5"),
                Rule(TriggerMoment.Failure, "esta.orden = esta.orden * 10 + 6"),
                Rule(TriggerMoment.Repair, "esta.orden = esta.orden * 10 + 7")
            ]
        };
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("source", new SourceDefinition(0, 60, 1), RoutingDefinition.To("press")),
            new ProcessorNodeDefinition("press", new ProcessorDefinition(2)
            {
                Setup = new SetupDefinition(1, SetupMode.Always), Breakdowns = new BreakdownDefinition(5, 1)
            }, RoutingDefinition.To("receiver")) { Labels = [new("orden", 0)], Triggers = triggers },
            new SinkNodeDefinition("receiver")
            {
                Labels = [new("dato", 0), new("orden", 0), new("llegada", -1)],
                Triggers = new TriggerDefinition([], [])
                {
                    ReceiveInto = "dato",
                    Lifecycle = [Rule(TriggerMoment.Message, "esta.orden = esta.orden * 10 + esta.dato", "esta.llegada = tiempo")]
                }
            }));

        run.RunUntil(4);
        Assert.Equal(12345, Label(run, "press", "orden"));
        Assert.Equal(0, Label(run, "receiver", "orden"));
        run.RunUntil(4.01);
        Assert.Equal(23, Label(run, "receiver", "orden"));
        Assert.Equal(4, Label(run, "receiver", "llegada"));
        run.RunUntil(7);
        Assert.Equal(1234567, Label(run, "press", "orden"));
    }

    [Fact]
    public void The_timer_can_repeat_without_a_piece()
    {
        var run = new NetworkRun(new NetworkDefinition(new SinkNodeDefinition("clock")
        {
            Labels = [new("ticks", 0)],
            Triggers = new TriggerDefinition([], [])
            {
                Timer = new TriggerTimer(2, 3),
                Lifecycle = [Rule(TriggerMoment.Timer, "esta.ticks = esta.ticks + 1")]
            }
        }));
        run.RunUntil(8);
        Assert.Equal(2, Label(run, "clock", "ticks"));
        run.RunUntil(8.01);
        Assert.Equal(3, Label(run, "clock", "ticks"));
    }

    [Fact]
    public void A_message_requires_an_existing_target()
    {
        var sink = new SinkNodeDefinition("sink")
        {
            Triggers = new TriggerDefinition([], []) { Lifecycle = [Rule(TriggerMoment.Reset, "enviar missing | 1 | 5")] }
        };
        Assert.Throws<ArgumentException>(() => new NetworkRun(new NetworkDefinition(sink)));
    }

    private static LifecycleRule Rule(TriggerMoment moment, params string[] actions) => new(moment, [.. actions]);
    private static double Label(NetworkRun run, string node, string name) => run.GetNodeSnapshot(node).Labels![name];
}
