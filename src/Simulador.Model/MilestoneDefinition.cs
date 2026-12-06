using Simulador.Model.Expressions;

namespace Simulador.Model;

/// <summary>
/// The time a part takes from entering <see cref="FromId"/> (being made, for a source) to entering
/// <see cref="ToId"/>. Each mark counts once: entering <see cref="ToId"/> clears it.
/// </summary>
public sealed record MilestoneDefinition(string Name, string FromId, string ToId)
{
    public const int MaxCount = 20;

    internal static void Validate(IReadOnlyList<MilestoneDefinition> milestones, IReadOnlyDictionary<string, FlowNodeDefinition> nodes)
    {
        if (milestones.Count > MaxCount) throw new ArgumentException($"Un modelo tiene como máximo {MaxCount} hitos.");
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var milestone in milestones)
        {
            if (milestone is null) throw new ArgumentException("Los hitos no pueden ser nulos.");
            if (!AttributeAssignment.IsName(milestone.Name) || ExpressionParser.IsReserved(milestone.Name))
                throw new ArgumentException($"«{milestone.Name}» no sirve como nombre de hito: empieza por una letra y usa letras, números o '_'.");
            if (!names.Add(milestone.Name)) throw new ArgumentException($"Ya existe un hito llamado «{milestone.Name}».");
            if (milestone.FromId is null || !nodes.TryGetValue(milestone.FromId, out var from))
                throw new ArgumentException($"El hito «{milestone.Name}» empieza en un elemento que no existe: «{milestone.FromId}».");
            if (milestone.ToId is null || !nodes.TryGetValue(milestone.ToId, out var to))
                throw new ArgumentException($"El hito «{milestone.Name}» termina en un elemento que no existe: «{milestone.ToId}».");
            if (!TriggerDefinition.SupportsEnter(from) || from is SinkNodeDefinition)
                throw new ArgumentException($"El hito «{milestone.Name}» debe empezar en un elemento por el que pasan piezas, no en «{from.Id}».");
            if (!TriggerDefinition.SupportsEnter(to) || to is SourceNodeDefinition)
                throw new ArgumentException($"El hito «{milestone.Name}» debe terminar en un elemento al que entran piezas, no en «{to.Id}».");
            if (from.Id == to.Id) throw new ArgumentException($"El hito «{milestone.Name}» debe empezar y terminar en elementos distintos.");
        }
    }
}
