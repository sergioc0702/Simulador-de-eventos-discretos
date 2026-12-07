using Simulador.Engine.Recording;
using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class ConveyorPointTests
{
    [Fact]
    public void Station_delays_each_part_and_sensor_registers_actual_passage_once()
    {
        var network = new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 0, 3), RoutingDefinition.To("cinta")),
            new ConveyorNodeDefinition("cinta", new ConveyorDefinition(8, 1, 1)
            {
                Checkpoints = [new("Inspección", 2, 3), new("Salida de estación", 4)]
            }, RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida"));
        var run = new NetworkRun(network, inspectEvents: true);
        run.StartRecording();
        run.RecordEvents(true);

        run.RunUntil(4);
        var stopped = run.GetMotion().Belts.Single().Positions;
        Assert.Equal(3, stopped.Count);
        Assert.Equal(new[] { 2d, 1d, 0d }, stopped);
        run.RunUntil(29);
        Assert.Equal(3, run.CompletedCount);
        Assert.Equal(new[] { 11d, 15d, 19d }, run.Recording!.Completions.Select(row => row.Completed));
        var crossings = run.Recording.Events.Where(entry => entry.Detail?.Contains("Salida de estación", StringComparison.Ordinal) == true);
        Assert.Equal(new[] { 7d, 11d, 15d }, crossings.Select(entry => entry.Time));
        Assert.All(crossings, row => Assert.Contains("pieza", row.Detail));

        var unobserved = new NetworkRun(network);
        unobserved.RunUntil(29);
        Assert.Equal(run.EventCount, unobserved.EventCount);
        Assert.Equal(run.GetStatistics(), unobserved.GetStatistics());
    }

    [Fact]
    public void Diverging_by_type_sends_each_product_to_its_branch_and_merge_pulls_priority()
    {
        var types = new[] { new EntityTypeDefinition(1, "Azul") { Priority = 8 }, new EntityTypeDefinition(2, "Rojo") { Priority = 0 } };
        var network = new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 1, 2) { Table = new ArrivalTable([new(0, 1, 1), new(1, 1, 2)]) }, RoutingDefinition.To("desvio")),
            new ConveyorNodeDefinition("desvio", new ConveyorDefinition(2, 1, 1),
                new RoutingDefinition(RoutingRule.ByType, new("a", Type: 1), new("b"))),
            new ConveyorNodeDefinition("a", new ConveyorDefinition(3, 1, 1), RoutingDefinition.To("union")),
            new ConveyorNodeDefinition("b", new ConveyorDefinition(2, 1, 1), RoutingDefinition.To("union")),
            new SourceNodeDefinition("reserva", new SourceDefinition(4.5, 1, 1), RoutingDefinition.To("union")),
            new ConveyorNodeDefinition("union", new ConveyorDefinition(2, 1, 1) { Checkpoints = [new("Entrada común", .5)] }, RoutingDefinition.To("salida")) { Pull = new(PullRule.HighestPriority) },
            new SinkNodeDefinition("salida")) { Types = types };
        var run = new NetworkRun(network);
        run.StartRecording();
        run.RunUntil(15);
        Assert.Equal(new[] { 1 }, run.Recording!.Passages.Where(row => row.NodeId == "a").Select(row => row.Type));
        Assert.Equal(new[] { 2 }, run.Recording.Passages.Where(row => row.NodeId == "b").Select(row => row.Type));
        Assert.Equal(new[] { 2, 1 }, run.Recording.Passages.Where(row => row.NodeId == "union").Skip(1).Select(row => row.Type));
        Assert.Equal(3, run.CompletedCount);
    }

    [Fact]
    public void A_sensor_waits_for_real_crossings_when_the_end_is_blocked()
    {
        var network = new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, .5, 20), RoutingDefinition.To("cinta")),
            new ConveyorNodeDefinition("cinta", new ConveyorDefinition(4, 1, 1)
            {
                Checkpoints = [new("Antes de salir", 3.5)]
            }, RoutingDefinition.To("maquina")),
            new ProcessorNodeDefinition("maquina", new ProcessorDefinition(10), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida"));
        var run = new NetworkRun(network, inspectEvents: true);
        run.StartRecording();
        run.RecordEvents(true);
        for (var time = .23; time < 25; time += .17)
        {
            run.RunUntil(time);
            var positions = run.GetMotion().Belts.Single().Positions;
            Assert.True(positions.Count <= 5);
            for (var i = 1; i < positions.Count; i++) Assert.True(positions[i - 1] - positions[i] >= 1 - 1e-9);
        }
        Assert.Equal(new[] { 3.5, 4.5, 14.5, 24.5 }, run.Recording!.Events
            .Where(entry => entry.Detail?.Contains("Antes de salir", StringComparison.Ordinal) == true).Select(entry => entry.Time));
    }

    [Fact]
    public void A_station_just_before_the_end_still_holds_the_part()
    {
        var network = new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 1, 1), RoutingDefinition.To("cinta")),
            new ConveyorNodeDefinition("cinta", new ConveyorDefinition(8, 1, 1)
            {
                Checkpoints = [new("Estación de salida", Math.BitDecrement(8), 3)]
            }, RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida"));
        var run = new NetworkRun(network);
        run.RunUntil(9);
        Assert.Equal(0, run.CompletedCount);
        run.RunUntil(12);
        Assert.Equal(1, run.CompletedCount);
        Assert.Equal(11, run.GetStatistics().MeanCompletedTimeInSystem, 10);
    }

    [Fact]
    public void Invalid_points_are_rejected()
    {
        var definition = new NetworkDefinition(
            new ConveyorNodeDefinition("cinta", new ConveyorDefinition(8, 1, 1)
            {
                Checkpoints = [new("Uno", 5), new("Dos", 5)]
            }, RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida"));
        Assert.Throws<ArgumentException>(definition.Validate);
    }
}
