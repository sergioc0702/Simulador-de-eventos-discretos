using Simulador.Model;
using Simulador.Model.Expressions;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class ExpressionRoutingTests
{
    [Fact]
    public void ChoosesAtExitUsingTheTriggerAndTheSimulationClock()
    {
        var machine = new ProcessorNodeDefinition("maquina", new ProcessorDefinition(new ConstantDistribution(3)),
            new RoutingDefinition(RoutingRule.ByAttribute,
                new RouteDefinition("elegida") { ConditionExpression = new("peso > 10 y tiempo >= 3") },
                new RouteDefinition("otra")))
        { Triggers = new([], [new("peso = 11")]) };
        var run = Run(machine);

        Assert.Equal(1, run.GetNodeSnapshot("elegida").ReceivedCount);
        Assert.Equal(0, run.GetNodeSnapshot("otra").ReceivedCount);
    }

    [Fact]
    public void KeepsLegacyConditionsWithAnAbsentAttributeAndAReservedLegacyName()
    {
        var machine = new ProcessorNodeDefinition("maquina", new ProcessorDefinition(new ConstantDistribution(1)),
            new RoutingDefinition(RoutingRule.ByAttribute,
                new RouteDefinition("elegida") { Condition = new("tipo", Comparison.Equal, 0) },
                new RouteDefinition("otra")));
        var run = Run(machine);
        Assert.Equal(1, run.GetNodeSnapshot("elegida").ReceivedCount);
    }

    [Fact]
    public void ExposesTheEntityTypeAndALegacyAttributeNamedTipo()
    {
        var machine = new ProcessorNodeDefinition("maquina", new ProcessorDefinition(new ConstantDistribution(1)),
            new RoutingDefinition(RoutingRule.ByAttribute,
                new RouteDefinition("elegida") { ConditionExpression = new("pieza.tipo = 1 y pieza.atributo.tipo = 0") },
                new RouteDefinition("otra")));
        var run = Run(machine);
        Assert.Equal(1, run.GetNodeSnapshot("elegida").ReceivedCount);
    }

    private static NetworkRun Run(ProcessorNodeDefinition machine)
    {
        var source = new SourceNodeDefinition("entrada", new SourceDefinition(0, new ConstantDistribution(5), 1)
        {
            Attributes = [new AttributeAssignment("tipo", new ConstantDistribution(10)) { Type = 2 }]
        }, RoutingDefinition.To("maquina"));
        var run = new NetworkRun(new NetworkDefinition(source, machine,
            new SinkNodeDefinition("elegida"), new SinkNodeDefinition("otra")));
        run.RunUntil(4);
        return run;
    }
}
