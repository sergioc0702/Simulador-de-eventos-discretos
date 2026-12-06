namespace Simulador.Model;

[Flags]
public enum CostRate { None = 0, WorkingHour = 1, IdleHour = 2, Part = 4, PartHour = 8, Metre = 16 }

public sealed record CostDefinition(double PerHourWorking = 0, double PerHourIdle = 0, double PerPart = 0,
    double PerPartHour = 0, double PerMetre = 0)
{
    public static CostRate RatesOf(FlowNodeDefinition? node) => node switch
    {
        ProcessorNodeDefinition => CostRate.WorkingHour | CostRate.IdleHour | CostRate.Part,
        OperatorPoolNodeDefinition => CostRate.WorkingHour | CostRate.IdleHour,
        TransporterPoolNodeDefinition => CostRate.WorkingHour | CostRate.IdleHour | CostRate.Metre,
        QueueNodeDefinition or StorageNodeDefinition => CostRate.PartHour,
        SourceNodeDefinition or SinkNodeDefinition => CostRate.Part,
        _ => CostRate.None
    };

    public double Rate(CostRate rate) => rate switch
    {
        CostRate.WorkingHour => PerHourWorking,
        CostRate.IdleHour => PerHourIdle,
        CostRate.Part => PerPart,
        CostRate.PartHour => PerPartHour,
        CostRate.Metre => PerMetre,
        _ => throw new ArgumentOutOfRangeException(nameof(rate))
    };

    private static readonly (CostRate Rate, string Name)[] Fields =
    [
        (CostRate.WorkingHour, "por hora de trabajo"), (CostRate.IdleHour, "por hora libre"),
        (CostRate.Part, "por pieza"), (CostRate.PartHour, "por pieza·hora"), (CostRate.Metre, "por metro")
    ];

    internal void Validate(FlowNodeDefinition node)
    {
        var allowed = RatesOf(node);
        foreach (var (rate, name) in Fields)
        {
            var amount = Rate(rate);
            if (!double.IsFinite(amount) || amount < 0)
                throw new ArgumentException($"Costo {name} de «{node.Id}»: escribe un importe finito mayor o igual a cero.");
            if (amount != 0 && (allowed & rate) == 0)
                throw new ArgumentException($"Costo {name} de «{node.Id}»: este elemento no usa ese costo. Déjalo en cero.");
        }
    }
}
