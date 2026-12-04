using System.Globalization;
using Simulador.Model;

namespace Simulador.Application.Editing;

/// <summary>
/// Work periods written as clock times within the cycle, «6:00-14:00; 14:30-22:00» (hours may pass 24
/// in longer cycles, seconds are optional: 6:00:30). Messages are for the editor.
/// </summary>
public static class ShiftText
{
    public const string WorkLabel = "Horario de trabajo";

    /// <param name="label">The field the messages name: the machine's work schedule or a source's arrival schedule.</param>
    public static WorkPeriod[] Parse(string text, double cycle, string label = WorkLabel)
    {
        var entries = (text ?? "").Split([';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (entries.Length == 0) throw new ArgumentException($"{label}: escribe al menos un periodo, por ejemplo 6:00-14:00.");
        if (entries.Length > ShiftDefinition.MaxPeriods)
            throw new ArgumentException($"{label}: como máximo {ShiftDefinition.MaxPeriods:N0} periodos.");
        var periods = new WorkPeriod[entries.Length];
        for (var i = 0; i < entries.Length; i++)
        {
            var ends = entries[i].Split('-', StringSplitOptions.TrimEntries);
            if (ends.Length != 2)
                throw new ArgumentException($"{label}: escribe cada periodo como inicio-fin separados por punto y coma, por ejemplo 6:00-14:00; 14:30-22:00.");
            var (start, end) = (Seconds(ends[0], label), Seconds(ends[1], label));
            if (end <= start)
                throw new ArgumentException($"{label}: {entries[i]} termina antes de empezar. Para pasar la medianoche, divídelo: 22:00-24:00; 0:00-6:00.");
            if (end > cycle)
                throw new ArgumentException($"{label}: {entries[i]} pasa del final del ciclo ({Clock(cycle)}).");
            if (i > 0 && start < periods[i - 1].End)
                throw new ArgumentException($"{label}: los periodos van en orden y sin solaparse; revisa {entries[i - 1]} y {entries[i]}.");
            periods[i] = new WorkPeriod(start, end);
        }
        return periods;
    }

    public static string Format(IEnumerable<WorkPeriod> periods) =>
        string.Join("; ", periods.Select(period => $"{Clock(period.Start)}-{Clock(period.End)}"));

    /// <summary>Seconds as hours:minutes, with :seconds only when there are any.</summary>
    public static string Clock(double seconds)
    {
        var total = (long)Math.Round(seconds);
        var (hours, rest) = Math.DivRem(total, 3600);
        var (minutes, rest2) = Math.DivRem(rest, 60);
        return rest2 == 0
            ? string.Create(CultureInfo.InvariantCulture, $"{hours}:{minutes:00}")
            : string.Create(CultureInfo.InvariantCulture, $"{hours}:{minutes:00}:{rest2:00}");
    }

    /// <summary>A clock time as hours, hours:minutes or hours:minutes:seconds, in seconds.</summary>
    internal static double Seconds(string text, string label)
    {
        var fields = text.Split(':');
        var values = new int[3];
        if (fields.Length > 3 || fields[0].Length == 0) throw NotAClockTime(text, label);
        for (var i = 0; i < fields.Length; i++)
            if (!int.TryParse(fields[i], NumberStyles.None, CultureInfo.InvariantCulture, out values[i]) || (i > 0 && values[i] > 59))
                throw NotAClockTime(text, label);
        return values[0] * 3600d + values[1] * 60 + values[2];
    }

    private static ArgumentException NotAClockTime(string text, string label) =>
        new($"{label}: «{text}» no es una hora; escribe horas:minutos, por ejemplo 6:30.");
}
