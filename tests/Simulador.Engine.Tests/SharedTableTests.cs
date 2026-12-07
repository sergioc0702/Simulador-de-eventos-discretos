using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class SharedTableTests
{
    [Fact]
    public void Two_sources_follow_one_shared_table_on_each_run()
    {
        var source = new SourceDefinition(0, 10, 50) { TableName = "turno" };
        var network = new NetworkDefinition(new SourceNodeDefinition("a", source, RoutingDefinition.To("fin")),
            new SourceNodeDefinition("b", source, RoutingDefinition.To("fin")), new SinkNodeDefinition("fin"));
        foreach (var count in new[] { 2, 3 })
        {
            network = network.WithTables([new GlobalTable("turno", [[4, count]])]);
            var run = new NetworkRun(network);
            Assert.Equal(4, run.NextEventTime);
            while (run.Step()) { }
            Assert.Equal(2 * count, run.CompletedCount);
        }
    }

    [Fact]
    public void Rules_read_dynamic_one_based_indexes()
    {
        var source = new SourceDefinition(0, 1, 2);
        var route = new RoutingDefinition(RoutingRule.ByExpression, [new("a"), new("b")])
            { Expression = new("tabla.rutas(tiempo + 1)") };
        var network = new NetworkDefinition(new SourceNodeDefinition("s", source, route), new SinkNodeDefinition("a"), new SinkNodeDefinition("b"))
            .WithTables([new GlobalTable("rutas", [[2], [1]])]);
        var run = new NetworkRun(network);
        while (run.Step()) { }
        Assert.Equal(2, run.CompletedCount);
        Assert.Throws<ArgumentException>(() => network.WithTables([]).Validate());
    }
}
