using Simulador.Application.Execution;
using Simulador.Engine.Recording;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class RunDiagnosticsTests
{
    private static SimulationProject Line(double warmUp = 5) => new("Línea", new NetworkDefinition(
        new SourceNodeDefinition("entrada", new(0, 2, 5), RoutingDefinition.To("maquina")),
        new ProcessorNodeDefinition("maquina", new(2), RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida")), new RunSettings(20) { WarmUp = warmUp });

    [Fact]
    public async Task Resource_monitor_preserves_each_published_instant()
    {
        var session = new RunSession(new SimulationProject("Equipo", new NetworkDefinition(
            new SourceNodeDefinition("a", new SourceDefinition(0, 1, 1), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(2) { Operators = new OperatorUse("team") }, RoutingDefinition.To("out")),
            new OperatorPoolNodeDefinition("team", new OperatorPoolDefinition(1)), new SinkNodeDefinition("out")), new RunSettings(5)));
        await session.StepAsync();
        var busy = Assert.Single(session.Connections.Resources);
        await session.RunAsync();
        var idle = Assert.Single(session.Connections.Resources);
        Assert.Equal(0, busy.Available);
        Assert.Equal("m", Assert.Single(busy.Tasks).Client);
        Assert.Equal(1, idle.Available);
        Assert.Empty(idle.Tasks);
    }

    [Fact]
    public async Task Two_busy_machines_form_a_wait_cycle_only_after_both_finish()
    {
        var session = new RunSession(new SimulationProject("Circuito", new NetworkDefinition(
            new SourceNodeDefinition("a", new SourceDefinition(0, 1, 1), RoutingDefinition.To("uno")),
            new SourceNodeDefinition("b", new SourceDefinition(0, 1, 1), RoutingDefinition.To("dos")),
            new ProcessorNodeDefinition("uno", new ProcessorDefinition(1), RoutingDefinition.To("dos")),
            new ProcessorNodeDefinition("dos", new ProcessorDefinition(2), RoutingDefinition.To("uno"))),
            new RunSettings(10)));
        await session.StepAsync();
        await session.StepAsync();
        await session.StepAsync();
        Assert.False(session.Connections.Stalled);
        Assert.Empty(session.Connections.Detail);
        await session.RunAsync();
        Assert.True(session.Connections.Stalled);
        Assert.Contains("uno → dos → uno", session.Connections.Detail);
        Assert.Equal(2, session.Connections.Rows[2].Input);
        Assert.Equal(1, session.Connections.Rows[2].Since);
        Assert.Equal(2, session.Connections.Rows[3].Since);
    }

    [Fact]
    public async Task Connection_monitor_counts_only_deliveries_and_tracks_the_blocked_port()
    {
        var project = new SimulationProject("Bloqueo", new NetworkDefinition(
            new SourceNodeDefinition("a", new SourceDefinition(0, 1, 3),
                new RoutingDefinition(RoutingRule.ByType, new RouteDefinition("fin", Type: 2), new RouteDefinition("m"))),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(5), RoutingDefinition.To("fin")),
            new SinkNodeDefinition("fin")), new RunSettings(20));
        var session = new RunSession(project);
        await session.StepAsync();
        await session.StepAsync();
        var report = session.Connections;
        var blocked = Assert.Single(report.Rows, r => r.Since.HasValue);
        Assert.Equal("m", blocked.To);
        Assert.Equal(2, blocked.Output);
        Assert.Equal(1, blocked.Since);
        Assert.Equal(1, blocked.Delivered);
        Assert.Equal(0, report.Rows[0].Delivered);
        await session.RunAsync();
        Assert.Equal(3, session.Connections.Rows[1].Delivered);
        Assert.All(session.Connections.Rows, row => Assert.Null(row.Since));
        Assert.Equal(1, blocked.Delivered);
    }

    [Fact]
    public async Task Stalled_incomplete_group_has_no_invented_blocked_destination()
    {
        var session = new RunSession(new SimulationProject("Grupo", new NetworkDefinition(
            new SourceNodeDefinition("a", new SourceDefinition(0, 1, 1), RoutingDefinition.To("q")),
            new QueueNodeDefinition("q", new QueueDefinition(4) { ReleaseSize = 2 }, RoutingDefinition.To("fin")),
            new SinkNodeDefinition("fin")), new RunSettings(10)));
        await session.RunAsync();
        Assert.True(session.Connections.Stalled);
        Assert.All(session.Connections.Rows, row => Assert.Null(row.Since));
        Assert.Contains("q", session.Connections.Detail);
    }

    [Fact]
    public async Task ElementBreakpointStopsAfterTheEventBeforeWarmUp()
    {
        var session = new RunSession(Line());
        Assert.Equal("entrada", Assert.Single(session.Diagnostics!.Upcoming).ElementId);
        session.ConfigureDiagnostics(true, [new RunBreakpoint("maquina")]);

        Assert.Equal(RunStop.Paused, await session.RunAsync());
        Assert.Equal(2, session.Now);
        Assert.Equal(1, session.Latest.CompletedCount);
        Assert.Equal("entrada", Assert.Single(session.Diagnostics!.Upcoming).ElementId);
        Assert.Equal(2, session.Diagnostics.Upcoming[0].Time);
        var hit = Assert.IsType<BreakpointHit>(session.Diagnostics.Breakpoint);
        Assert.Equal(CalendarEventKind.ProcessComplete, hit.Event.Kind);
        Assert.Equal("maquina", hit.Breakpoint.ElementId);
        Assert.Equal(new[] { CalendarEventKind.Arrival, CalendarEventKind.ProcessComplete },
            session.Diagnostics.Events.Select(entry => entry.Kind));
        Assert.Equal(RunStop.Paused, await session.StepAsync());
        Assert.Equal(2, session.Now);
        Assert.Equal(3, session.EventCount);
        Assert.Null(session.Diagnostics!.Breakpoint);
    }

    [Fact]
    public async Task AConditionOnlyPausesOnTheTransitionAndKeepsTheMeasuredResults()
    {
        var project = Line();
        var session = new RunSession(project);
        var rule = new RunBreakpoint(Condition: "salidas(salida) >= 1");
        session.ConfigureDiagnostics(true, [rule]);
        Assert.Equal(RunStop.Paused, await session.RunAsync());
        Assert.Equal(2, session.Now);
        Assert.Equal(rule, session.Diagnostics!.Breakpoint!.Breakpoint);

        session.ConfigureDiagnostics(true, [rule]);
        Assert.Equal(RunStop.Finished, await session.RunAsync());
        var expected = await new ProjectRunner().RunAsync(project);
        var observed = await session.FinishAsync();
        Assert.Equal(expected.Snapshot.Nodes.ToArray(), observed.Snapshot.Nodes.ToArray());
        Assert.Equal(3, Assert.Single(observed.Experiment!.Replications).Window.Completed);
        Assert.Equal(expected.Experiment!.Summary.Completed, observed.Experiment.Summary.Completed);
        Assert.Equal(expected.Experiment.Series!.Values.SelectMany(values => values),
            observed.Experiment.Series!.Values.SelectMany(values => values));
    }

    [Fact]
    public void AConditionRejectsRandomFunctionsAndUnboundPieceAttributes()
    {
        var session = new RunSession(Line());
        Assert.Contains("azar", Assert.Throws<ArgumentException>(() =>
            session.ConfigureDiagnostics(false, [new RunBreakpoint(Condition: "1 y uniforme(0; 1) > 0")])).Message);
        Assert.Contains("pieza", Assert.Throws<ArgumentException>(() =>
            session.ConfigureDiagnostics(false, [new RunBreakpoint("maquina", "pieza.tipo = 1")])).Message);
    }

    [Fact]
    public async Task AConditionFailureIsReportedAlongsideAnEarlierMatchingPoint()
    {
        var session = new RunSession(Line());
        var first = new RunBreakpoint("entrada");
        var broken = new RunBreakpoint(Condition: "1 / salidas(maquina) > 0");
        session.ConfigureDiagnostics(false, [first, broken]);

        Assert.Equal(RunStop.Paused, await session.RunAsync());
        var diagnostics = session.Diagnostics!;
        Assert.Equal(first, diagnostics.Breakpoint!.Breakpoint);
        var error = Assert.Single(diagnostics.EvaluationErrors);
        Assert.Equal(broken, error.Breakpoint);
        Assert.Contains("división", error.Error);
    }

    [Fact]
    public async Task AConditionErrorPausesWithoutFaultingTheRun()
    {
        var session = new RunSession(Line());
        session.ConfigureDiagnostics(true, [new RunBreakpoint(Condition: "1 / salidas(maquina) > 0")]);

        Assert.Equal(RunStop.Paused, await session.RunAsync());
        Assert.Equal(0, session.Now);
        Assert.False(session.Latest.IsFaulted);
        Assert.Contains("división", session.Diagnostics!.Breakpoint!.Error);
        Assert.Equal(RunStop.Finished, await session.RunAsync());
        Assert.Equal(5, session.Latest.CompletedCount);
    }
}
