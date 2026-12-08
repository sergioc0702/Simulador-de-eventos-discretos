using System.Text;
using System.Text.Json.Nodes;
using Simulador.Application;
using Simulador.Infrastructure.Projects;
using Simulador.Model;
using Xunit;

namespace Simulador.Persistence.Tests;

public sealed class CalendarFormatTests
{
    [Fact]
    public async Task A_project_calendar_round_trips_with_the_fixed_offset()
    {
        var calendar = new ProjectCalendar(new DateTimeOffset(2026, 11, 12, 8, 0, 0, TimeSpan.FromHours(-5)))
        {
            Holidays = [new(2026, 11, 13)],
            Shifts = [new SharedShift("Día", [new(DayOfWeek.Friday, 28800, 57600)], ["machine"]) { AtEnd = ShiftEnd.Pause }],
            Failures = [new("Fallas", "machine", ["other"])]
        };
        var project = new SimulationProject("Calendario", new NetworkDefinition(
            new ProcessorNodeDefinition("machine", new ProcessorDefinition(1) { Breakdowns = new BreakdownDefinition(60, 5) }, RoutingDefinition.To("out")),
            new ProcessorNodeDefinition("other", new ProcessorDefinition(1), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")), new RunSettings(7 * 86400) { Calendar = calendar });
        var codec = new JsonProjectCodec();
        using var stream = new MemoryStream();
        await codec.WriteAsync(stream, project);
        var json = JsonNode.Parse(stream.ToArray())!;
        Assert.Equal(24, (int)json["version"]!);
        stream.Position = 0;
        var saved = (await codec.ReadAsync(stream)).Run.Calendar!;
        Assert.True(calendar.Start.EqualsExact(saved.Start));
        Assert.Equal(calendar.Holidays, saved.Holidays);
        var shift = Assert.Single(saved.Shifts);
        Assert.Equal(ShiftEnd.Pause, shift.AtEnd);
        Assert.Equal(calendar.Shifts[0].Periods, shift.Periods);
        Assert.Equal("machine", Assert.Single(saved.Failures).FromMachine);
        json["version"] = 23;
        using var previous = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        var error = await Assert.ThrowsAsync<ProjectFormatException>(() => codec.ReadAsync(previous));
        Assert.Equal("$.run.calendar", error.JsonPath);
    }
}
