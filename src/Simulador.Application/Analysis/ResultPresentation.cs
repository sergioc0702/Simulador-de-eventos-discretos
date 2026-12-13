using System.Globalization;
using Simulador.Application.Execution;
using Simulador.Engine;
using Simulador.Model;

namespace Simulador.Application.Analysis;

public sealed record ResultIndicators(string Outputs, string WorkInProcess, string Waiting, string Residence);
public sealed record ResultRow(string Element, string State, int Content, string Outputs, string MeanContent,
    string Utilization, string Failures, string Setups, string OffShift);

public static class ResultPresentation
{
    public static ResultIndicators Indicators(NetworkSnapshot? snapshot, ExperimentResult? experiment, CultureInfo culture, DurationUnit unit = DurationUnit.Seconds)
    {
        if (experiment is { IsReplicated: true, Replications.Count: > 0 })
        {
            var summary = experiment.Summary;
            return new(Format(summary.Completed, false, "", culture), Format(summary.MeanWorkInProcess, false, "", culture),
                Duration(summary.MeanWaitingTime, unit, culture), Duration(summary.MeanTimeInSystem, unit, culture));
        }
        if (snapshot is null) return new("—", "—", "—", "—");
        var statistics = snapshot.Statistics;
        return new(snapshot.CompletedCount.ToString("N0", culture), statistics.WorkInProcess.ToString("N0", culture),
            statistics.IsValid ? Number(statistics.MeanCompletedWaitingTime / unit.Scale(), culture) + " " + unit.Symbol() : "—",
            statistics.IsValid ? Number(statistics.MeanCompletedTimeInSystem / unit.Scale(), culture) + " " + unit.Symbol() : "—");
    }

    public static IReadOnlyList<ResultRow> Elements(NetworkSnapshot? snapshot, ExperimentResult? experiment, CultureInfo culture)
    {
        if (snapshot is null) return [];
        var nodes = snapshot.Nodes.Where(node => node.Kind != FlowNodeKind.Waypoint);
        if (experiment is not { IsReplicated: true, Replications.Count: > 0 })
            return nodes.Select(node => SingleRow(node, snapshot.Statistics.IsValid, snapshot.Time, culture)).ToArray();

        var measured = experiment.Summary.Nodes.ToDictionary(node => node.Id, StringComparer.Ordinal);
        return nodes.Select(node => MeasuredRow(node, measured[node.Id], culture)).ToArray();
    }

    private static ResultRow MeasuredRow(NodeSnapshot node, NodeSummary measured, CultureInfo culture)
    {
        string Plain(Estimate estimate) => Format(estimate, false, "", culture);
        string Percent(Estimate estimate) => Format(estimate, true, "", culture);
        var machine = node.Kind == FlowNodeKind.Processor;
        var fleet = node.Kind == FlowNodeKind.Transporters;
        return new(node.Id, StateOf(node, culture), node.Content,
            fleet ? Trips(node, culture) : NodeKinds.PassesParts(node.Kind) ? Plain(measured.Transferred) : "—",
            Plain(measured.MeanContent), NodeKinds.MeasuresUtilization(node.Kind) ? Percent(measured.Utilization) : "—",
            machine && measured.DownFraction.Mean > 0 ? Percent(measured.DownFraction) : "—",
            machine && measured.SetupFraction.Mean > 0 ? Percent(measured.SetupFraction) : "—",
            (machine || node.Kind == FlowNodeKind.Source) && measured.OffShiftFraction.Mean > 0 ? Percent(measured.OffShiftFraction) : "—");
    }

    private static ResultRow SingleRow(NodeSnapshot node, bool statisticsValid, double time, CultureInfo culture)
    {
        string Fraction(double duration) => statisticsValid && time > 0 ? (duration / time).ToString("P1", culture) : "—";
        var transferred = node.Kind == FlowNodeKind.Sink ? node.ReceivedCount : node.DepartedCount;
        var meanContent = statisticsValid ? Number(node.MeanContent, culture) : "—";
        var utilization = statisticsValid && NodeKinds.MeasuresUtilization(node.Kind) ? node.Utilization.ToString("P1", culture) : "—";
        var failures = node.Kind == FlowNodeKind.Processor && (node.FailureCount > 0 || node.DownTime > 0)
            ? $"{node.FailureCount.ToString("N0", culture)} · {Fraction(node.DownTime)}" : "—";
        var setups = node.Kind == FlowNodeKind.Processor && node.SetupCount > 0
            ? $"{node.SetupCount.ToString("N0", culture)} · {Fraction(node.SetupTime)}" : "—";
        var offShift = node.Kind is FlowNodeKind.Processor or FlowNodeKind.Source && node.OffShiftTime > 0
            ? Fraction(node.OffShiftTime) : "—";
        return new(node.Id, StateOf(node, culture), node.Content,
            node.Kind == FlowNodeKind.Transporters ? Trips(node, culture) : NodeKinds.PassesParts(node.Kind) ? transferred.ToString("N0", culture) : "—",
            meanContent, utilization, failures, setups, offShift);
    }

    private static string StateOf(NodeSnapshot node, CultureInfo culture) => node.Kind == FlowNodeKind.Operators
        ? (node.WaitingRequests > 0 ? $"{node.WaitingRequests.ToString("N0", culture)} en espera" : node.Content > 0 ? "Trabajando" : "Libres")
        : node.Kind == FlowNodeKind.Transporters
            ? (node.WaitingRequests > 0 ? $"{node.WaitingRequests.ToString("N0", culture)} pedidos en espera" : node.Content > 0 ? "Transportando" : "Libres")
        : node.Kind == FlowNodeKind.Resource
            ? (node.WaitingRequests > 0 ? $"{node.WaitingRequests.ToString("N0", culture)} en espera" : node.Content > 0 ? $"{node.Content.ToString("N0", culture)} en uso" : "Libres")
        : node.IsWaitingTransport ? "Esperando transporte"
        : node.Kind == FlowNodeKind.Conveyor
            ? (node.IsFull ? "Llena" : node.IsBlocked ? "Bloqueada" : node.Content > 0 ? "Moviendo" : "Vacía")
        : node.Kind == FlowNodeKind.Storage
            ? (node.IsBlocked ? "Bloqueado" : node.IsFull ? "Lleno" : node.Content > 0 ? $"{node.Content.ToString("N0", culture)} guardadas" : "Vacío")
        : node.IsDown ? "En avería"
        : node.IsOffShift && node.Kind == FlowNodeKind.Source && node.Content == 0 ? "Fuera de horario"
        : node.IsOffShift && !node.IsProcessing && !node.IsSettingUp ? "Fuera de turno"
        : node.IsWaitingOperator ? (node.IsOperatorComing ? "Operario en camino" : "Esperando operario")
        : node.IsSettingUp ? "Preparando"
        : node.IsCollecting ? (node.Assembles ? "Juntando piezas" : "Juntando lote")
        : node.IsWaitingCondition ? node.Kind switch
        {
            FlowNodeKind.Acquire => "Esperando unidades", FlowNodeKind.Synchronize => "Esperando piezas", _ => "Esperando condición"
        }
        : node.IsBlocked ? "Bloqueado"
        : node.IsProcessing ? "Procesando"
        : node.Content > 0 ? "En espera"
        : "Libre";

    private static string Trips(NodeSnapshot node, CultureInfo culture) =>
        node.CarriedCount > node.Trips ? $"{node.Trips.ToString("N0", culture)} · {node.CarriedCount.ToString("N0", culture)} piezas"
            : node.Trips.ToString("N0", culture);

    /// <summary>The half-width with two significant digits and the mean rounded to the same decimal place.</summary>
    public static string Duration(Estimate estimate, DurationUnit unit, CultureInfo culture) =>
        Format(new Estimate(estimate.Mean / unit.Scale(), estimate.HalfWidth / unit.Scale(), estimate.Samples),
            false, " " + unit.Symbol(), culture);

    public static string Format(Estimate estimate, bool percent, string unit, CultureInfo culture)
    {
        if (estimate.Samples == 0) return "—";
        var (mean, half) = (estimate.Mean, estimate.HalfWidth);
        if (!double.IsFinite(mean)) return "Fuera de rango";
        // Identical replications leave only rounding noise in the half-width.
        if (half <= Math.Abs(mean) * 1e-12) half = 0;
        if (double.IsNaN(half) || half == 0)
        {
            var single = percent ? mean.ToString("P1", culture) : Number(mean, culture);
            return double.IsNaN(half) ? single + unit : $"{single} ± 0{unit}";
        }
        if (!double.IsFinite(half)) return "Fuera de rango";
        var shown = percent ? half * 100 : half;
        var decimals = Math.Clamp(1 - (int)Math.Floor(Math.Log10(shown)), 0, 12).ToString(CultureInfo.InvariantCulture);
        var format = (percent ? "P" : "N") + decimals;
        return $"{mean.ToString(format, culture)} ± {half.ToString(format, culture)}{unit}";
    }

    public static string Number(double value, CultureInfo culture) =>
        double.IsFinite(value) ? value.ToString("G5", culture) : "Fuera de rango";
}
