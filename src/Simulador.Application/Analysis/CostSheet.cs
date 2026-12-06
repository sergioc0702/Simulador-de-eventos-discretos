using Simulador.Engine;
using Simulador.Model;

namespace Simulador.Application.Analysis;

public sealed record CostRow(string Id, double Amount, string Detail);

public sealed record CostSheet(IReadOnlyList<CostRow> Rows, double Total, double PerCompletedPart)
{
    public static CostSheet From(SimulationProject project, NetworkSnapshot window) => Between(project, null, window);

    public static CostSheet Between(SimulationProject project, NetworkSnapshot? start, NetworkSnapshot end)
    {
        var configured = project.Network.Nodes.Where(node => node.Cost is not null).ToDictionary(node => node.Id, StringComparer.Ordinal);
        var rows = new List<CostRow>();
        if (configured.Count > 0)
        {
            var before = start?.Nodes.ToDictionary(node => node.Id, StringComparer.Ordinal);
            foreach (var snapshot in end.Nodes)
            {
                if (!configured.TryGetValue(snapshot.Id, out var definition)) continue;
                rows.Add(Calculate(definition, before?.GetValueOrDefault(snapshot.Id) ?? default,
                    snapshot, start?.Time ?? 0, end.Time));
            }
        }
        var total = rows.Sum(row => row.Amount);
        var completed = end.CompletedCount - (start?.CompletedCount ?? 0);
        return new(rows.AsReadOnly(), total, completed > 0 ? total / completed : double.NaN);
    }

    private static CostRow Calculate(FlowNodeDefinition definition, NodeSnapshot before, NodeSnapshot after,
        double start, double end)
    {
        var cost = definition.Cost!;
        var components = new List<string>();
        var total = 0d;
        void Add(double rate, double quantity, string label)
        {
            if (rate == 0) return;
            var charge = rate * Math.Max(0, quantity);
            total += charge;
            components.Add($"{label} {ResultPresentation.Number(charge, System.Globalization.CultureInfo.CurrentCulture)}");
        }

        var busy = after.BusyTime - before.BusyTime;
        switch (definition)
        {
            case ProcessorNodeDefinition:
                Add(cost.PerHourWorking, busy / 3600, "Trabajo");
                Add(cost.PerHourIdle, (after.IdleTime - before.IdleTime) / 3600, "Tiempo libre");
                Add(cost.PerPart, after.ProcessedCount - before.ProcessedCount, "Piezas procesadas");
                break;
            case SourceNodeDefinition:
                Add(cost.PerPart, after.ReceivedCount - before.ReceivedCount, "Piezas creadas");
                break;
            case SinkNodeDefinition:
                Add(cost.PerPart, after.ReceivedCount - before.ReceivedCount, "Piezas terminadas");
                break;
            case QueueNodeDefinition or StorageNodeDefinition:
                Add(cost.PerPartHour, (after.MeanContent * end - (start > 0 ? before.MeanContent * start : 0)) / 3600,
                    "Contenido por hora");
                break;
            case OperatorPoolNodeDefinition operators:
                Add(cost.PerHourWorking, busy / 3600 * operators.Pool.Count, "Ocupación de operarios");
                Add(cost.PerHourIdle, (end - start - busy) / 3600 * operators.Pool.Count, "Operarios libres");
                break;
            case TransporterPoolNodeDefinition fleet:
                Add(cost.PerHourWorking, busy / 3600 * fleet.Fleet.Count, "Ocupación de vehículos");
                Add(cost.PerHourIdle, (after.IdleTime - before.IdleTime) / 3600, "Vehículos libres");
                Add(cost.PerMetre, after.Distance - before.Distance, "Distancia");
                break;
        }
        return new(definition.Id, total, string.Join(" · ", components));
    }
}
