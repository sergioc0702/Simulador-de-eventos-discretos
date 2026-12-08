using System.Globalization;
using Simulador.Model;

namespace Simulador.Application;

public sealed record WeeklyWorkPeriod(DayOfWeek Day, double Start, double End);

public sealed record SharedShift(string Name, IReadOnlyList<WeeklyWorkPeriod> Periods, IReadOnlyList<string> Machines)
{
    public IReadOnlyList<WeeklyWorkPeriod> Periods { get; init; } = Array.AsReadOnly(Periods.ToArray());
    public IReadOnlyList<string> Machines { get; init; } = Array.AsReadOnly(Machines.ToArray());
    public ShiftEnd AtEnd { get; init; }
}

public sealed record SharedFailure(string Name, string FromMachine, IReadOnlyList<string> Machines)
{
    public IReadOnlyList<string> Machines { get; init; } = Array.AsReadOnly(Machines.ToArray());
}

/// <summary>The civil clock and common schedules of one run, using the start's fixed UTC offset.</summary>
public sealed record ProjectCalendar(DateTimeOffset Start)
{
    private IReadOnlyList<DateOnly> _holidays = [];
    private IReadOnlyList<SharedShift> _shifts = [];
    private IReadOnlyList<SharedFailure> _failures = [];

    public IReadOnlyList<DateOnly> Holidays { get => _holidays; init => _holidays = Array.AsReadOnly(value.ToArray()); }
    public IReadOnlyList<SharedShift> Shifts { get => _shifts; init => _shifts = Array.AsReadOnly(value.ToArray()); }
    public IReadOnlyList<SharedFailure> Failures { get => _failures; init => _failures = Array.AsReadOnly(value.ToArray()); }

    public string FormatRange(double endSeconds, double currentSeconds = 0) => $"{DateAt(currentSeconds)} → {DateAt(endSeconds)}";

    private string DateAt(double seconds)
    {
        var date = Start.AddSeconds(seconds);
        var format = date.TimeOfDay.Ticks % TimeSpan.TicksPerMinute == 0 ? "dd/MM/yyyy HH:mm" : "dd/MM/yyyy HH:mm:ss";
        return date.ToString(format, CultureInfo.InvariantCulture);
    }

    internal void Validate(double horizon)
    {
        try { _ = Start.AddSeconds(horizon); }
        catch (ArgumentOutOfRangeException) { throw new ArgumentException("La fecha final de la corrida queda fuera del calendario. Reduce el horizonte."); }
        ValidateGroups(Shifts.Select(shift => (shift.Name, shift.Machines)), "horario");
        ValidateGroups(Failures.Select(profile => (profile.Name, profile.Machines)), "perfil de averías");
        foreach (var shift in Shifts)
        {
            if (shift.Periods.Count == 0 || !Enum.IsDefined(shift.AtEnd))
                throw new ArgumentException($"Agrega al menos una franja válida al horario «{shift.Name}».");
            foreach (var day in shift.Periods.GroupBy(period => period.Day))
            {
                var end = 0d;
                foreach (var period in day.OrderBy(period => period.Start))
                {
                    if (!Enum.IsDefined(day.Key) || !double.IsFinite(period.Start) || !double.IsFinite(period.End) ||
                        period.Start < end || period.End <= period.Start || period.End > 86400)
                        throw new ArgumentException($"Revisa las horas del horario «{shift.Name}». Las franjas deben caber en el día y no solaparse.");
                    end = period.End;
                }
            }
        }
    }

    private static void ValidateGroups(IEnumerable<(string Name, IReadOnlyList<string> Machines)> groups, string label)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var machines = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (name, members) in groups)
        {
            if (string.IsNullOrWhiteSpace(name) || !names.Add(name) || members.Count == 0)
                throw new ArgumentException($"Escribe un nombre único y al menos una máquina para cada {label}.");
            foreach (var id in members)
                if (string.IsNullOrWhiteSpace(id) || !machines.Add(id))
                    throw new ArgumentException($"«{id}» solo puede aparecer una vez como máquina de un {label}.");
        }
    }

    internal void ValidateMachines(NetworkDefinition network)
    {
        if (Shifts.Count == 0 && Failures.Count == 0) return;
        var machines = network.Nodes.OfType<ProcessorNodeDefinition>().ToDictionary(node => node.Id, StringComparer.Ordinal);
        foreach (var id in Shifts.SelectMany(shift => shift.Machines).Concat(Failures.SelectMany(profile => profile.Machines)))
            if (!machines.ContainsKey(id)) throw new ArgumentException($"El calendario hace referencia a «{id}». Usa el identificador de una máquina existente.");
        foreach (var profile in Failures)
            if (string.IsNullOrWhiteSpace(profile.FromMachine) || !machines.TryGetValue(profile.FromMachine, out var machine) || machine.Processor.Breakdowns is null)
                throw new ArgumentException($"El perfil «{profile.Name}» requiere una máquina de referencia que tenga averías configuradas.");
    }

    internal ProjectCalendar WithoutMachines(IReadOnlySet<string> ids)
    {
        if (!Shifts.Any(shift => shift.Machines.Any(ids.Contains)) &&
            !Failures.Any(profile => ids.Contains(profile.FromMachine) || profile.Machines.Any(ids.Contains))) return this;
        return this with
        {
            Shifts = Shifts.Select(shift => new SharedShift(shift.Name, shift.Periods,
                shift.Machines.Where(id => !ids.Contains(id)).ToArray()) { AtEnd = shift.AtEnd })
                .Where(shift => shift.Machines.Count > 0).ToArray(),
            Failures = Failures.Where(profile => !ids.Contains(profile.FromMachine))
                .Select(profile => new SharedFailure(profile.Name, profile.FromMachine,
                    profile.Machines.Where(id => !ids.Contains(id)).ToArray()))
                .Where(profile => profile.Machines.Count > 0).ToArray()
        };
    }

    internal NetworkDefinition Apply(NetworkDefinition network, double horizon)
    {
        if (Shifts.Count == 0 && Failures.Count == 0) return network;
        var holidays = Holidays.ToHashSet();
        var shifts = new Dictionary<string, ShiftDefinition>(StringComparer.Ordinal);
        foreach (var template in Shifts)
        {
            var effective = Expand(template, horizon, holidays);
            foreach (var machine in template.Machines) shifts.Add(machine, effective);
        }
        var machines = network.Nodes.OfType<ProcessorNodeDefinition>().ToDictionary(node => node.Id, StringComparer.Ordinal);
        var failures = new Dictionary<string, BreakdownDefinition>(StringComparer.Ordinal);
        foreach (var profile in Failures)
            foreach (var machine in profile.Machines) failures.Add(machine, machines[profile.FromMachine].Processor.Breakdowns!);

        return network.WithNodes(network.Nodes.Select(node => node is ProcessorNodeDefinition machine
                && (shifts.ContainsKey(node.Id) || failures.ContainsKey(node.Id))
            ? machine with
            {
                Processor = machine.Processor with
                {
                    Shifts = shifts.GetValueOrDefault(node.Id) ?? machine.Processor.Shifts,
                    Breakdowns = failures.GetValueOrDefault(node.Id) ?? machine.Processor.Breakdowns
                }
            }
            : node));
    }

    private ShiftDefinition Expand(SharedShift template, double horizon, IReadOnlySet<DateOnly> holidays)
    {
        var periods = template.Periods.ToLookup(period => period.Day);
        var first = DateOnly.FromDateTime(Start.Date);
        var last = DateOnly.FromDateTime(Start.AddSeconds(horizon).Date);
        var dayStart = -Start.TimeOfDay.TotalSeconds;
        var work = new List<WorkPeriod>();
        for (var day = first.DayNumber; day <= last.DayNumber; day++, dayStart += 86400)
        {
            var date = DateOnly.FromDayNumber(day);
            if (holidays.Contains(date)) continue;
            foreach (var period in periods[date.DayOfWeek].OrderBy(period => period.Start))
            {
                var start = Math.Max(0, dayStart + period.Start);
                var end = Math.Min(horizon, dayStart + period.End);
                if (start < end) work.Add(new WorkPeriod(start, end));
            }
        }
        return new ShiftDefinition(Math.Max(horizon, 1), work) { AtEnd = template.AtEnd, Repeats = false };
    }
}
