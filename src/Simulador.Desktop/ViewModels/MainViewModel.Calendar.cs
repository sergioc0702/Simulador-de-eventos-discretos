using Simulador.Application;
using Simulador.Application.Editing;

namespace Simulador.Desktop.ViewModels;

internal sealed partial class MainViewModel
{
    private string _calendarStart = "", _calendarHolidays = "", _calendarShifts = "", _calendarFailures = "";
    public string CalendarStart { get => _calendarStart; set => EditCalendarField(ref _calendarStart, value); }
    public string CalendarHolidays { get => _calendarHolidays; set => EditCalendarField(ref _calendarHolidays, value); }
    public string CalendarShifts { get => _calendarShifts; set => EditCalendarField(ref _calendarShifts, value); }
    public string CalendarFailures { get => _calendarFailures; set => EditCalendarField(ref _calendarFailures, value); }
    public string CalendarRange => Project.Run.Calendar?.FormatRange(Project.Run.Horizon) ?? "";

    private void EditCalendarField(ref string field, string value, [System.Runtime.CompilerServices.CallerMemberName] string? name = null)
    {
        if (!Set(ref field, value, name)) return;
        DiscardRun();
        RefreshTitle();
    }

    private bool CalendarChanged => CalendarStart != CalendarText.StartOf(Project.Run.Calendar) ||
        CalendarHolidays != CalendarText.HolidaysOf(Project.Run.Calendar) ||
        CalendarShifts != CalendarText.ShiftsOf(Project.Run.Calendar) ||
        CalendarFailures != CalendarText.FailuresOf(Project.Run.Calendar);

    private ProjectCalendar? ReadCalendar() => CalendarChanged
        ? CalendarText.Parse(CalendarStart, CalendarHolidays, CalendarShifts, CalendarFailures)
        : Project.Run.Calendar;

    private void ResetCalendarFields()
    {
        var calendar = Project.Run.Calendar;
        CalendarStart = CalendarText.StartOf(calendar);
        CalendarHolidays = CalendarText.HolidaysOf(calendar);
        CalendarShifts = CalendarText.ShiftsOf(calendar);
        CalendarFailures = CalendarText.FailuresOf(calendar);
        Raise(nameof(CalendarRange));
        Raise(nameof(ClockText));
    }
}
