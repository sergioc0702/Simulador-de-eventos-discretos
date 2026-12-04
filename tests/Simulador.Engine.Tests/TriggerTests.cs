using Simulador.Model;
using Simulador.Model.Expressions;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class TriggerTests
{
    [Fact]
    public void EnterAndExitActionsRunInOrderAndCanChangeTheDestination()
    {
        var source = new SourceNodeDefinition("entrada", new SourceDefinition(0, new ConstantDistribution(1), 1),
            RoutingDefinition.To("cola"));
        var queue = new QueueNodeDefinition("cola", new QueueDefinition(),
            new RoutingDefinition(RoutingRule.ByType, new RouteDefinition("comun"), new RouteDefinition("especial", Type: 2)))
        {
            Labels = [new ElementLabel("contador", 0)],
            Triggers = new(
                [new("esta.contador = esta.contador + 2"), new("peso = esta.contador * 3")],
                [new("pieza.tipo = si(peso = 6; 2; 1)"), new("esta.contador = esta.contador + pieza.tipo")])
        };
        var run = new NetworkRun(new NetworkDefinition(source, queue, new SinkNodeDefinition("comun"),
            new SinkNodeDefinition("especial")) { Types = [new(1, "Común"), new(2, "Especial")] });
        run.RunUntil(1);

        Assert.Equal(4, run.GetNodeSnapshot("cola").Labels!["contador"]);
        Assert.Equal(1, run.GetNodeSnapshot("especial").ReceivedCount);
        Assert.Equal(0, run.GetNodeSnapshot("comun").ReceivedCount);
        Assert.Equal(1, run.GetTypeStatistics().Single(type => type.Type == 2).CompletedCount);
    }

    [Fact]
    public void ABlockedPartKeepsItsPreparedExitAcrossTransferAttempts()
    {
        var source = new SourceNodeDefinition("entrada", new SourceDefinition(0, new ConstantDistribution(2), 3),
            RoutingDefinition.To("maquina"))
        {
            Labels = [new ElementLabel("intentos", 0)],
            Triggers = new([], [new("esta.intentos = esta.intentos + 1")])
        };
        var machine = new ProcessorNodeDefinition("maquina", new ProcessorDefinition(new ConstantDistribution(5)),
            RoutingDefinition.To("salida"));
        var run = new NetworkRun(new NetworkDefinition(source, machine, new SinkNodeDefinition("salida")));
        run.RunUntil(16);

        Assert.Equal(3, run.CompletedCount);
        Assert.Equal(3, run.GetNodeSnapshot("entrada").Labels!["intentos"]);
    }

    [Fact]
    public void SourcesAndSinksCanRunEnterActions()
    {
        var source = new SourceNodeDefinition("entrada", new SourceDefinition(0, new ConstantDistribution(3), 1),
            RoutingDefinition.To("salida")) { Triggers = new([new("peso = 17")], []) };
        var sink = new SinkNodeDefinition("salida")
        {
            Labels = [new ElementLabel("peso_recibido", 0)],
            Triggers = new([new("esta.peso_recibido = pieza.peso")], [])
        };
        var run = new NetworkRun(new NetworkDefinition(source, sink));
        run.RunUntil(1);
        Assert.Equal(17, run.GetNodeSnapshot("salida").Labels!["peso_recibido"]);
    }

    [Theory]
    [InlineData("pieza.tipo = 7", "tipo")]
    [InlineData("esta.contador = 1 / 0", "división entre cero")]
    public void StopsWithNodeTriggerAndTime(string action, string problem)
    {
        var source = new SourceNodeDefinition("entrada", new SourceDefinition(1.25, new ConstantDistribution(2), 1),
            RoutingDefinition.To("salida"))
        {
            Labels = [new ElementLabel("contador", 0)],
            Triggers = new([], [new(action)])
        };
        var run = new NetworkRun(new NetworkDefinition(source, new SinkNodeDefinition("salida")));
        var error = Assert.Throws<InvalidOperationException>(() => run.RunUntil(2));
        Assert.True(run.IsFaulted);
        Assert.Contains("entrada, antes de salir, a los 1,25 s", error.Message);
        Assert.Contains(problem, error.Message);
    }

    [Fact]
    public void ValidatesReferencesAndLimits()
    {
        var source = new SourceNodeDefinition("entrada", new SourceDefinition(0, new ConstantDistribution(1), 1),
            RoutingDefinition.To("salida"));
        var sink = new SinkNodeDefinition("salida");
        var invalid = source with { Triggers = new([new("otra.x = 1")], []) };
        Assert.Contains("otra", Assert.Throws<ArgumentException>(() => new NetworkDefinition(invalid, sink).Validate()).Message);
        Assert.Throws<ArgumentException>(() => new TriggerDefinition([], [.. Enumerable.Repeat(new ExpressionActionDefinition("x = 1"), 21)]));
    }
}
