using Simulador.Engine.Recording;
using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class EventDiagnosticsTests
{
    [Fact]
    public void UpcomingEventsHaveTheSameOrderAsExecution()
    {
        var simulation = new Simulation(inspectEvents: true);
        var order = new List<string>();
        simulation.Schedule(8, _ => order.Add("tardío"), kind: CalendarEventKind.Arrival, elementId: "tardío");
        simulation.Schedule(2, _ => order.Add("normal"), kind: CalendarEventKind.Arrival, elementId: "normal");
        simulation.Schedule(2, _ => order.Add("prioritario"), -1, CalendarEventKind.Arrival, "prioritario");
        simulation.Schedule(2, _ => order.Add("último"), kind: CalendarEventKind.Arrival, elementId: "último");

        Assert.Equal(new[] { "prioritario", "normal" }, simulation.NextEvents(2).Select(entry => entry.ElementId));
        Assert.Equal(4, simulation.PendingCount);
        Assert.True(simulation.Step());
        Assert.Equal("prioritario", simulation.LastEvent!.Value.ElementId);
        Assert.Equal(new[] { "normal", "último", "tardío" }, simulation.NextEvents(10).Select(entry => entry.ElementId));
        simulation.RunUntil(10);
        Assert.Equal(new[] { "prioritario", "normal", "último", "tardío" }, order);
        Assert.Empty(simulation.NextEvents());
    }

    [Fact]
    public void LoggingKeepsTheMostRecentEntriesAndDoesNotChangeTheRun()
    {
        var network = new NetworkDefinition(
            new SourceNodeDefinition("entrada", new(0, new ExponentialDistribution(2), 3), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida"));
        var baseline = new NetworkRun(network, seed: 71);
        var monitored = new NetworkRun(network, seed: 71, inspectEvents: true);
        monitored.StartRecording(new(MaxEvents: 2));
        monitored.RecordEvents(true);
        Assert.Equal("entrada", Assert.Single(monitored.NextEvents()).ElementId);

        baseline.RunUntil(200);
        monitored.RunUntil(200);
        Assert.Equal(baseline.EventCount, monitored.EventCount);
        Assert.Equal(baseline.GetStatistics(), monitored.GetStatistics());
        Assert.Equal(baseline.GetSnapshot().Nodes.ToArray(), monitored.GetSnapshot().Nodes.ToArray());
        var log = monitored.Recording!.Snapshot();
        Assert.Equal(new long[] { 1, 2 }, log.Events.Select(entry => entry.Sequence));
        Assert.All(log.Events, entry => Assert.Equal(CalendarEventKind.Arrival, entry.Kind));
        Assert.Equal(1, log.DiscardedEventCount);
    }

    [Fact]
    public void DisablingLoggingKeepsPreviouslyRecordedEvents()
    {
        var network = new NetworkDefinition(
            new SourceNodeDefinition("entrada", new(0, 1, 3), RoutingDefinition.To("salida")), new SinkNodeDefinition("salida"));
        var run = new NetworkRun(network, inspectEvents: true);
        run.StartRecording();
        run.Step();
        run.RecordEvents(true);
        run.Step();
        run.RecordEvents(false);
        run.Step();

        Assert.Equal(1, Assert.Single(run.Recording!.Events).Time);
        Assert.Equal(3, run.CompletedCount);
    }
}
