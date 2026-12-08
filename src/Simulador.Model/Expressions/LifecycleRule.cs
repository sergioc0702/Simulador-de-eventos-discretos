using System.Collections.Immutable;

namespace Simulador.Model.Expressions;

public enum TriggerMoment { Enter, Exit, SetupComplete, ProcessComplete, Failure, Repair, Reset, Message, Timer }

public sealed record TriggerTimer(double First, double? Repeat = null);

public sealed record LifecycleRule(TriggerMoment Moment, ImmutableArray<string> Statements)
{
    public static string Label(TriggerMoment moment) => moment switch
    {
        TriggerMoment.Enter => "Al entrar",
        TriggerMoment.Exit => "Al salir",
        TriggerMoment.SetupComplete => "Al terminar la preparación",
        TriggerMoment.ProcessComplete => "Al terminar el proceso",
        TriggerMoment.Failure => "Al averiarse",
        TriggerMoment.Repair => "Al repararse",
        TriggerMoment.Reset => "Al iniciar o reiniciar",
        TriggerMoment.Message => "Al recibir un mensaje",
        TriggerMoment.Timer => "Al vencer el temporizador",
        _ => "Evento desconocido"
    };

    public static bool Supports(TriggerMoment moment, FlowNodeDefinition node) => moment switch
    {
        TriggerMoment.Enter => TriggerDefinition.SupportsEnter(node),
        TriggerMoment.Exit => TriggerDefinition.SupportsBeforeExit(node),
        TriggerMoment.SetupComplete or TriggerMoment.ProcessComplete or TriggerMoment.Failure or TriggerMoment.Repair =>
            node is ProcessorNodeDefinition,
        TriggerMoment.Reset or TriggerMoment.Message or TriggerMoment.Timer => true,
        _ => false
    };

    public static bool HasPiece(TriggerMoment moment) =>
        moment is TriggerMoment.Enter or TriggerMoment.Exit or TriggerMoment.SetupComplete or TriggerMoment.ProcessComplete;

    public bool Equals(LifecycleRule? other) => other is not null && Moment == other.Moment &&
        Statements.AsSpan().SequenceEqual(other.Statements.AsSpan());

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Moment);
        foreach (var line in Statements) hash.Add(line);
        return hash.ToHashCode();
    }
}

public abstract record LifecycleStatement
{
    public sealed record Assign(ExpressionAction Action) : LifecycleStatement;
    public sealed record Send(string Target, Expression Delay, Expression Payload) : LifecycleStatement;

    public static LifecycleStatement Parse(string text)
    {
        if (!IsMessage(text)) return new Assign(ExpressionParser.ParseAction(text));
        var fields = MessageFields(text);
        return new Send(fields[0], ExpressionParser.Parse(fields[1]), ExpressionParser.Parse(fields[2]));
    }

    public static string Remap(string text, IReadOnlyDictionary<string, string> mapping)
    {
        if (!IsMessage(text)) return ExpressionParser.RemapNodes(text, mapping, action: true);
        var fields = MessageFields(text);
        var target = mapping.GetValueOrDefault(fields[0]) ?? fields[0];
        return $"enviar {target} | {ExpressionParser.RemapNodes(fields[1], mapping)} | {ExpressionParser.RemapNodes(fields[2], mapping)}";
    }

    private static bool IsMessage(string text) => text.TrimStart().StartsWith("enviar ", StringComparison.OrdinalIgnoreCase);

    private static string[] MessageFields(string text)
    {
        var fields = text.TrimStart()[7..].Split('|', StringSplitOptions.TrimEntries);
        if (fields.Length != 3 || fields.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Escribe enviar destino | demora en segundos | valor.");
        return fields;
    }
}
