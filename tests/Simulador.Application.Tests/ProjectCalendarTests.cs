using Simulador.Application.Editing;
using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class ProjectCalendarTests
{
    [Theory]
    [InlineData("45 min", 2700)]
    [InlineData("1,5h", 5400)]
    [InlineData("2 d", 172800)]
    [InlineData("60 s", 60)]
    [InlineData("1e3", 1000)]
    public void Durations_are_converted_to_seconds(string text, double expected) =>
        Assert.Equal(expected, EditorNumber.Duration(text, "Tiempo"));

    [Fact]
    public async Task Both_machines_skip_the_holiday_and_use_the_shared_breakdown()
    {
        var production = new SharedShift("Día", [new(DayOfWeek.Thursday, 8 * 3600, 16 * 3600),
            new(DayOfWeek.Friday, 8 * 3600, 16 * 3600)], ["press", "finish"]);
        var start = new DateTimeOffset(2026, 11, 12, 8, 0, 0, TimeSpan.FromHours(-5));
        var calendar = new ProjectCalendar(start)
        {
            Holidays = [new(2026, 11, 12)],
            Shifts = [production],
            Failures = [new SharedFailure("Prensas", "press", ["finish"])]
        };
        var project = new SimulationProject("Planta", new NetworkDefinition(
            new SourceNodeDefinition("in", new SourceDefinition(0, 60, 1), RoutingDefinition.To("press")),
            new ProcessorNodeDefinition("press", new ProcessorDefinition(60) { Breakdowns = new BreakdownDefinition(3600, 1) },
                RoutingDefinition.To("finish")),
            new ProcessorNodeDefinition("finish", new ProcessorDefinition(60), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")),
            new RunSettings(26 * 3600) { Calendar = calendar });
        var result = await new ProjectRunner().RunAsync(project);

        Assert.Equal(ExecutionStatus.Completed, result.Status);
        Assert.Equal(1, result.Snapshot.CompletedCount);
        var machines = result.Snapshot.Nodes.Where(node => node.Kind == FlowNodeKind.Processor).ToArray();
        Assert.Equal(2, machines.Length);
        Assert.All(machines, node =>
        {
            Assert.Equal(24 * 3600, node.OffShiftTime, 10);
            Assert.Equal(25, node.FailureCount);
        });
        Assert.Equal("12/11/2026 08:00 → 13/11/2026 10:00", calendar.FormatRange(project.Run.Horizon));
    }
}
