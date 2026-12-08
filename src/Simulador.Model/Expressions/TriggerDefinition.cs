using System.Collections.Immutable;

namespace Simulador.Model.Expressions;

public sealed record ExpressionActionDefinition(string Text)
{
    public ExpressionAction Parse() => ExpressionParser.ParseAction(Text);
}

public sealed partial record TriggerDefinition
{
    public const int MaxActions = 20;
    public ImmutableArray<ExpressionActionDefinition> Enter { get; }
    public ImmutableArray<ExpressionActionDefinition> BeforeExit { get; }

    public TriggerDefinition(ImmutableArray<ExpressionActionDefinition> enter, ImmutableArray<ExpressionActionDefinition> beforeExit)
    {
        if (enter.Length > MaxActions || beforeExit.Length > MaxActions)
            throw new ArgumentException($"Cada disparador admite hasta {MaxActions} acciones. Reduce la lista.");
        Enter = enter;
        BeforeExit = beforeExit;
    }

    public static bool SupportsEnter(FlowNodeDefinition node) =>
        node is not (WaypointNodeDefinition or OperatorPoolNodeDefinition or TransporterPoolNodeDefinition or ResourceNodeDefinition);

    public static bool SupportsBeforeExit(FlowNodeDefinition node) =>
        SupportsEnter(node) && node is not SinkNodeDefinition;

    internal IEnumerable<ExpressionActionDefinition> Actions => Enter.Concat(BeforeExit);

    internal static bool WritesAttribute(ReferenceExpression target) =>
        target.IsPieceAttribute;

    internal void Validate(FlowNodeDefinition node, IReadOnlyDictionary<string, FlowNodeDefinition> nodes, IReadOnlySet<string> attributes,
        IReadOnlySet<string>? globals = null, IReadOnlyList<GlobalTable>? tables = null)
    {
        if ((!Enter.IsEmpty && !SupportsEnter(node)) || (!BeforeExit.IsEmpty && !SupportsBeforeExit(node)))
            throw new ArgumentException($"«{node.Id}» no admite ese disparador. Quita sus acciones.");
        ValidateActions(Enter, "al entrar");
        ValidateActions(BeforeExit, "antes de salir");
        ValidateLifecycle(node, nodes, attributes, globals, tables);

        void ValidateActions(ImmutableArray<ExpressionActionDefinition> actions, string name)
        {
            for (var index = 0; index < actions.Length; index++)
            {
                try
                {
                    var parsed = actions[index].Parse();
                    if (parsed.Target.Owner is { } owner && ExpressionValidation.IsParameter(owner))
                        throw new ArgumentException($"«parametro.{parsed.Target.Name}» no cambia durante la corrida. Usa una etiqueta para guardar valores.");
                    ExpressionValidation.ValidateReference(parsed.Target, node, nodes, attributes, globals);
                    ExpressionValidation.Validate(parsed.Value, node, nodes, attributes, globals, tables);
                }
                catch (Exception error) when (error is ArgumentException or ExpressionException)
                {
                    throw new ArgumentException($"«{node.Id}», {name}, línea {index + 1}: {error.Message}", error);
                }
            }
        }
    }

    internal static IEnumerable<string> DeclaredAttributes(FlowNodeDefinition node)
    {
        if (node.Triggers is not { } triggers) yield break;
        foreach (var action in triggers.Actions)
        {
            ExpressionAction parsed;
            try { parsed = action.Parse(); }
            catch (ExpressionException) { continue; } // The trigger validator reports the location.
            if (WritesAttribute(parsed.Target) && AttributeAssignment.IsName(parsed.Target.Name) &&
                !ExpressionParser.IsReserved(parsed.Target.Name))
                yield return parsed.Target.Name;
        }
    }
}
