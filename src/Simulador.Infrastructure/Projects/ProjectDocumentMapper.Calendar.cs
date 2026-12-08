using Simulador.Application;
using Simulador.Model;

namespace Simulador.Infrastructure.Projects;

internal static partial class ProjectDocumentMapper
{
    private static CalendarDocument? WriteCalendar(ProjectCalendar? calendar) => calendar is null ? null : new CalendarDocument
    {
        Start = calendar.Start,
        Holidays = calendar.Holidays.Count == 0 ? null : calendar.Holidays.ToArray(),
        Shifts = calendar.Shifts.Count == 0 ? null : calendar.Shifts.Select(shift => new WeeklyShiftDocument
        {
            Name = shift.Name, AtEnd = shift.AtEnd == ShiftEnd.Finish ? null : shift.AtEnd, Machines = shift.Machines.ToArray(),
            Periods = shift.Periods.Select(period => new WeeklyPeriodDocument
            {
                Day = period.Day, Start = period.Start, End = period.End
            }).ToArray()
        }).ToArray(),
        Failures = calendar.Failures.Count == 0 ? null : calendar.Failures.Select(profile => new FailureProfileDocument
        {
            Name = profile.Name, FromMachine = profile.FromMachine, Machines = profile.Machines.ToArray()
        }).ToArray()
    };

    private static ProjectCalendar? ReadCalendar(CalendarDocument? calendar) => calendar is null ? null : new ProjectCalendar(calendar.Start)
    {
        Holidays = calendar.Holidays ?? [],
        Shifts = (calendar.Shifts ?? []).Select((shift, index) => shift?.Periods is null || shift.Machines is null
            ? throw BadCalendar($"shifts[{index}]")
            : new SharedShift(shift.Name, shift.Periods.Select((period, slot) => period is null
                ? throw BadCalendar($"shifts[{index}].periods[{slot}]")
                : new WeeklyWorkPeriod(period.Day, period.Start, period.End)).ToArray(), shift.Machines)
            { AtEnd = shift.AtEnd ?? ShiftEnd.Finish }).ToArray(),
        Failures = (calendar.Failures ?? []).Select((profile, index) => profile?.Machines is null
            ? throw BadCalendar($"failures[{index}]")
            : new SharedFailure(profile.Name, profile.FromMachine, profile.Machines)).ToArray()
    };

    private static ProjectFormatException BadCalendar(string path) =>
        new("Completa la configuración del calendario.", ProjectFormatError.InvalidProject, "$.run.calendar." + path);
}
