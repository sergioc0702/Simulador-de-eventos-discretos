using Simulador.Engine.Recording;
using Simulador.Model;
using Simulador.Model.Expressions;

namespace Simulador.Application.Execution;

public sealed record RunBreakpoint(string? ElementId = null, string? Condition = null)
{
    public void Validate(NetworkDefinition network) => Parse(network);

    internal Expression? Parse(NetworkDefinition network)
    {
        if (ElementId is not null && !network.Nodes.Any(node => node.Id == ElementId))
            throw new ArgumentException($"No se encontró «{ElementId}». Elige un elemento de la planta.");
        if (string.IsNullOrWhiteSpace(Condition))
        {
            if (ElementId is null) throw new ArgumentException("Elige un elemento o escribe una condición de parada.");
            return null;
        }
        return DiagnosticExpression.Parse(Condition, network, ElementId);
    }
}

public sealed record BreakpointHit(RunBreakpoint Breakpoint, CalendarEntry Event, string? Error = null);

public sealed record RunDiagnosticsSnapshot(double Time, int PendingCount, IReadOnlyList<CalendarEntry> Upcoming,
    IReadOnlyList<CalendarEntry> Events, long DiscardedEventCount, BreakpointHit? Breakpoint)
{
    public IReadOnlyList<BreakpointHit> EvaluationErrors { get; init; } = [];
}
