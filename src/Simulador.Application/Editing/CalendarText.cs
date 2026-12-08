using System.Globalization;
using Simulador.Model;

namespace Simulador.Application.Editing;

public static class CalendarText
{
    private static readonly string[] DateFormats = ["yyyy-MM-dd HH:mm zzz", "yyyy-MM-dd HH:mm:ss.FFFFFFF zzz"];
    private static readonly string[] Days = ["dom", "lun", "mar", "mié", "jue", "vie", "sáb"];

    public static string StartOf(ProjectCalendar? calendar) => calendar is null ? ""
        : calendar.Start.ToString(calendar.Start.TimeOfDay.Ticks % TimeSpan.TicksPerMinute == 0
            ? DateFormats[0] : DateFormats[1], CultureInfo.InvariantCulture);

    public static string HolidaysOf(ProjectCalendar? calendar) => string.Join(Environment.NewLine,
        (calendar?.Holidays ?? []).Select(date => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));

    public static string ShiftsOf(ProjectCalendar? calendar) => string.Join(Environment.NewLine,
        (calendar?.Shifts ?? []).Select(shift =>
            $"{shift.Name} | {string.Join(", ", shift.Machines)} | {FormatPeriods(shift.Periods)} | {(shift.AtEnd == ShiftEnd.Pause ? "pausa" : "termina")}"));

    public static string FailuresOf(ProjectCalendar? calendar) => string.Join(Environment.NewLine,
        (calendar?.Failures ?? []).Select(profile => $"{profile.Name} | {profile.FromMachine} | {string.Join(", ", profile.Machines)}"));

    public static ProjectCalendar? Parse(string start, string holidays, string shifts, string failures)
    {
        if (string.IsNullOrWhiteSpace(start) && string.IsNullOrWhiteSpace(holidays) &&
            string.IsNullOrWhiteSpace(shifts) && string.IsNullOrWhiteSpace(failures)) return null;
        if (!DateTimeOffset.TryParseExact(start.Trim(), DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            throw new ArgumentException("Inicio del calendario: escribe una fecha, hora y diferencia UTC. Ejemplo: 2026-11-12 08:00 -05:00.");
        return new ProjectCalendar(date)
        {
            Holidays = Lines(holidays).Select(value => DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var holiday) ? holiday
                : throw new ArgumentException($"Festivos: usa el formato año-mes-día para «{value}».")).Distinct().ToArray(),
            Shifts = Lines(shifts).Select(ParseShift).ToArray(),
            Failures = Lines(failures).Select(ParseFailure).ToArray()
        };
    }

    private static SharedShift ParseShift(string line)
    {
        var fields = line.Split('|', StringSplitOptions.TrimEntries);
        if (fields.Length != 4 || fields[3] is not ("pausa" or "termina"))
            throw new ArgumentException("Horario: usa nombre | máquinas | franjas | pausa o termina.");
        var periods = fields[2].Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(entry =>
        {
            var fields = entry.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var day = Array.FindIndex(Days, value => value.Equals(fields[0], StringComparison.OrdinalIgnoreCase));
            if (day < 0 || fields.Length != 2) throw new ArgumentException($"Franja «{entry}»: usa un día abreviado y las horas de inicio y fin.");
            var period = ShiftText.Parse(fields[1], 86400, "Horario semanal").Single();
            return new WeeklyWorkPeriod((DayOfWeek)day, period.Start, period.End);
        }).ToArray();
        return new SharedShift(fields[0], periods, MachineIds(fields[1]))
        { AtEnd = fields[3] == "pausa" ? ShiftEnd.Pause : ShiftEnd.Finish };
    }

    private static SharedFailure ParseFailure(string line)
    {
        var fields = line.Split('|', StringSplitOptions.TrimEntries);
        if (fields.Length != 3) throw new ArgumentException("Averías compartidas: usa nombre | máquina de referencia | máquinas.");
        return new SharedFailure(fields[0], fields[1], MachineIds(fields[2]));
    }

    private static string FormatPeriods(IEnumerable<WeeklyWorkPeriod> periods) => string.Join("; ", periods.Select(period =>
        $"{Days[(int)period.Day]} {ShiftText.Clock(period.Start)}-{ShiftText.Clock(period.End)}"));

    private static string[] Lines(string text) => text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    private static string[] MachineIds(string text) => text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
}
