using Simulador.Model;

namespace Simulador.Engine;

public sealed record ConnectionRow(string From, int Output, string To, int Input, long Delivered,
    double? Since, string Status);

public sealed record ConnectionReport(double Time, bool Stalled, string Detail, IReadOnlyList<ConnectionRow> Rows)
{
    public IReadOnlyList<PoolReport> Resources { get; init; } = [];
}

public sealed partial class NetworkRun
{
    public ConnectionReport InspectConnections()
    {
        var recording = Recording ?? throw new InvalidOperationException("Activa el registro de la corrida antes de consultar conexiones.");
        var flows = recording.Flows.ToDictionary(f => (f.From, f.To), f => f.Count);
        var input = new Dictionary<string, int>();
        var rows = new List<ConnectionRow>();
        var waiting = new Dictionary<string, string>();
        var details = new List<string>();
        var closed = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < _nodes.Length; i++)
        {
            var source = _nodes[i];
            var node = Definition.Nodes[i];
            if (node is WaypointNodeDefinition) continue;
            if (IsStalled && source.Content > 0 && source.RefusedPort is null)
                details.Add($"{source.Id} ({source.Content})");
            var routes = node.Routing.Routes;
            string? only = null;
            var count = 0;
            for (var port = 0; port < routes.Count; port++)
            {
                var route = routes[port];
                var target = _byId[route.TargetId];
                var number = input[target.Id] = input.GetValueOrDefault(target.Id) + 1;
                var disabled = node.Routing.IsDisabled(route);
                var blocked = !disabled && source.RefusedPort is int p && (p < 0 || p == port);
                var status = disabled ? "Peso cero" : "";
                if (blocked)
                {
                    count++;
                    only = target.Id;
                    var state = target.Snapshot();
                    if (target.IsClosedValve) closed.Add(target.Id);
                    status = target.IsClosedValve ? "Válvula cerrada" : state.IsFull ? "Destino lleno" : state.IsDown ? "En avería" :
                        state.IsOffShift ? "Fuera de turno" : state.IsBlocked ? "Destino bloqueado" :
                        !target.CanReceive && target.Reserved > 0 ? "Con reservas" :
                        !target.CanReceive && state.IsProcessing ? "Procesando" : "No acepta la pieza";
                }
                rows.Add(new(source.Id, port + 1, target.Id, number, flows.GetValueOrDefault((source.Id, target.Id)),
                    blocked ? source.RefusedSince : null, status));
            }
            if (count == 1) waiting[source.Id] = only!;
        }
        var detail = IsStalled ? "Estancamiento sin eventos futuros." : "";
        if (IsStalled && closed.Count > 0)
            detail += " Revisa el cierre de " + string.Join(", ", closed.Take(8).Select(id => $"«{id}»")) + " antes de volver a ejecutar.";
        if (details.Count > 0) detail += " Contenido pendiente en " + string.Join(", ", details.Take(8)) + ".";
        if (IsStalled && WaitCycle(waiting) is { } cycle) detail += " Ciclo de espera " + cycle + ".";
        return new(Now, IsStalled, detail, rows.AsReadOnly()) { Resources = InspectResources() };
    }

    private static string? WaitCycle(Dictionary<string, string> waiting)
    {
        var visited = new HashSet<string>();
        foreach (var start in waiting.Keys)
        {
            if (visited.Contains(start)) continue;
            var path = new List<string>();
            var at = start;
            while (waiting.TryGetValue(at, out var next))
            {
                if (!visited.Add(at))
                {
                    var index = path.IndexOf(at);
                    if (index >= 0) return string.Join(" → ", path.Skip(index).Append(at));
                    break;
                }
                path.Add(at);
                at = next;
            }
        }
        return null;
    }
}
