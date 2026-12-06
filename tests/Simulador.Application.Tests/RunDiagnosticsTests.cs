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
