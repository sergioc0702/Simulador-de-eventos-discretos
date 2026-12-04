using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class ArrivalTableTests
{
    private static ArrivalTable Table(params ArrivalRow[] rows) => new(rows);

    private static SourceDefinition FromTable(ArrivalTable table, long count = 1000) => new(0, 1, count) { Table = table };

    private static NetworkRun Line(SourceDefinition source) => new(new NetworkDefinition(
        new SourceNodeDefinition("fuente", source, RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida")));

    private static List<double> Arrivals(NetworkRun run, double until)
    {
        var times = new List<double>();
        var created = run.CreatedCount;
        while (run.NextEventTime <= until && run.Step())
            for (; created < run.CreatedCount; created++) times.Add(run.Now);
        return times;
    }

    private static void Validate(SourceDefinition source) => new NetworkDefinition(
        new SourceNodeDefinition("fuente", source, RoutingDefinition.To("salida")), new SinkNodeDefinition("salida")).Validate();

    [Fact]
    public void Each_row_creates_its_parts_together_at_its_time()
    {
        // Three type 2 parts at 10 and one at 25 with the source's own type mix (type 1).
        var run = Line(FromTable(Table(new ArrivalRow(10, 3, 2), new ArrivalRow(25, 1))));
        Assert.Equal([10, 10, 10, 25], Arrivals(run, 1000));
        Assert.Equal(0, run.PendingEventCount);
        var types = run.GetTypeStatistics();
        Assert.Equal(3, types.Single(type => type.Type == 2).CreatedCount);
        Assert.Equal(1, types.Single(type => type.Type == 1).CreatedCount);
    }

    [Fact]
    public void A_repeating_table_runs_every_cycle_until_the_count()
    {
        var table = Table(new ArrivalRow(10, 2), new ArrivalRow(60, 1)) with { Cycle = 100 };
        var run = Line(FromTable(table, count: 7));
        Assert.Equal([10, 10, 60, 110, 110, 160, 210], Arrivals(run, 1000));
        Assert.Equal(0, run.PendingEventCount);
    }

    [Fact]
    public void Parts_that_cannot_leave_wait_in_the_source_in_order()
    {
        // Five parts at 0 for a machine of 10 s without a queue: they leave at 10, 20, …, 50.
        // Rows at the same time keep their order: type 3 goes before type 4.
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("fuente", FromTable(Table(new ArrivalRow(0, 4, 3), new ArrivalRow(0, 1, 4))), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(10), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.RunUntil(5);
        var source = run.GetNodeSnapshot("fuente");
        Assert.Equal(4, source.Content);
        Assert.True(source.IsBlocked);
        run.RunUntil(100);
        Assert.Equal(5, run.CompletedCount);
        Assert.Equal(30, run.GetStatistics().MeanCompletedTimeInSystem, 12);
        Assert.Equal(50, run.GetTypeStatistics().Single(type => type.Type == 4).MeanTimeInSystem, 12);
    }

    [Fact]
    public void A_row_creates_only_what_is_left_of_the_count()
    {
        var run = Line(FromTable(Table(new ArrivalRow(0, 10), new ArrivalRow(5, 10)), count: 4));
        Assert.Equal([0, 0, 0, 0], Arrivals(run, 100));
        Assert.Equal(0, run.PendingEventCount);
    }

    [Fact]
    public void A_vehicle_takes_the_waiting_parts_of_a_table()
    {
        var run = new NetworkRun(new NetworkDefinition(
                new SourceNodeDefinition("fuente", FromTable(Table(new ArrivalRow(0, 3))),
                    new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("salida")) { TransporterId = "carros" }),
                new TransporterPoolNodeDefinition("carros", new TransporterPoolDefinition(1, 1, 1, 1) { Capacity = 2 }),
                new SinkNodeDefinition("salida")),
            positions: new Dictionary<string, PlantPoint> { ["fuente"] = new(0, 0), ["carros"] = new(0, 0), ["salida"] = new(10, 0) });
        run.RunUntil(200);
        Assert.Equal(3, run.CompletedCount);
        Assert.Equal(0, run.GetNodeSnapshot("fuente").Content);
    }

    [Fact]
    public void Tables_are_validated()
    {
        foreach (var invalid in new[]
                 {
                     FromTable(Table()),                                                            // no row
                     FromTable(Table(new ArrivalRow(20, 1), new ArrivalRow(10, 1))),                // out of order
                     FromTable(Table(new ArrivalRow(-1, 1))),
                     FromTable(Table(new ArrivalRow(double.NaN, 1))),
                     FromTable(Table(new ArrivalRow(0, 0))),
                     FromTable(Table(new ArrivalRow(0, ArrivalTable.MaxQuantity + 1))),
                     FromTable(Table(new ArrivalRow(0, 1, 0))),                                     // type 0
                     FromTable(Table(new ArrivalRow(100, 1)) with { Cycle = 100 }),                 // at the end of the cycle
                     FromTable(Table(new ArrivalRow(0, 1)) with { Cycle = 0 }),
                     FromTable(Table(new ArrivalRow(0, 1))) with { Schedule = new ShiftDefinition(100, [new WorkPeriod(0, 50)]) }
                 })
            Assert.ThrowsAny<ArgumentException>(() => Validate(invalid));
        Validate(FromTable(Table(new ArrivalRow(0, 1), new ArrivalRow(0, 2, 5), new ArrivalRow(99, 1)) with { Cycle = 100 }));
        Assert.Equal(4, Table(new ArrivalRow(0, 1), new ArrivalRow(0, 3)).PerCycle);
    }
}
