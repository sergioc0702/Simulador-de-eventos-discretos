using Simulador.Application;
using Simulador.Model;

namespace Simulador.Persistence.Tests;

internal static class ProjectFixture
{
    internal const string Json = """
        {
          "format": "simulador-project", "version": 1, "name": "Prueba",
          "run": { "horizon": 40, "seed": 42, "maxEventsAtSameTime": 1000000, "maxTransfersAtSameTime": 1000000 },
          "nodes": [
            { "id": "s", "kind": "source", "source": { "firstArrivalTime": 0, "arrivalInterval": 10, "count": 4, "priority": 0 },
              "routing": { "rule": "fixed", "routes": [ { "targetId": "out", "weight": 1 } ] } },
            { "id": "out", "kind": "sink" }
          ]
        }
        """;

    internal static SimulationProject Create(RoutingRule rule = RoutingRule.Weighted) => new("Línea ñ → fábrica 🏭",
        new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(1, 0.25, 30, -3),
                new RoutingDefinition(rule, rule == RoutingRule.Fixed
                    ? [new RouteDefinition("cola-a")]
                    : [new RouteDefinition("cola-a", 25), new RouteDefinition("cola-b", 75)])),
            new QueueNodeDefinition("cola-a", new QueueDefinition(2, QueueDiscipline.Priority), RoutingDefinition.To("a")),
            new QueueNodeDefinition("cola-b", new QueueDefinition(), RoutingDefinition.To("b")),
            new ProcessorNodeDefinition("a", new ProcessorDefinition(1.5), RoutingDefinition.To("out")),
            new ProcessorNodeDefinition("b", new ProcessorDefinition(2), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")),
        new RunSettings(200, -123, 5000, 6000));
}
