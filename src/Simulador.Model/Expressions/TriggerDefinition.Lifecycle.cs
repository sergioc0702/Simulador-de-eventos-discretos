using System.Collections.Immutable;

namespace Simulador.Model.Expressions;

public sealed partial record TriggerDefinition
{
    public ImmutableArray<LifecycleRule> Lifecycle { get; init; } = [];
    public TriggerTimer? Timer { get; init; }
    public string? ReceiveInto { get; init; }
    public bool HasLifecycle => !Lifecycle.IsDefaultOrEmpty || Timer is not null || ReceiveInto is not null;

    private void ValidateLifecycle(FlowNodeDefinition node, IReadOnlyDictionary<string, FlowNodeDefinition> nodes,
        IReadOnlySet<string> attributes, IReadOnlySet<string>? globals, IReadOnlyList<GlobalTable>? tables)
    {
        if (!HasLifecycle) return;
        if (ReceiveInto is { } label && !node.Labels.Any(item => item.Name == label))
            throw new ArgumentException($"«{node.Id}» necesita una etiqueta llamada «{label}» para recibir el mensaje.");
        if (Timer is { } timer && (!double.IsFinite(timer.First) || timer.First < 0 ||
            timer.Repeat is { } repeat && (!double.IsFinite(repeat) || repeat <= 0)))
            throw new ArgumentException($"«{node.Id}»: escribe una demora finita y un intervalo positivo si el temporizador se repite.");

        var moments = new HashSet<TriggerMoment>();
        foreach (var rule in Lifecycle.IsDefault ? [] : Lifecycle)
        {
            if (rule is null || !LifecycleRule.Supports(rule.Moment, node) || !moments.Add(rule.Moment))
                throw new ArgumentException($"«{node.Id}»: elige un evento disponible y configúralo una sola vez.");
            if (rule.Statements.IsDefaultOrEmpty || rule.Statements.Length > MaxActions)
                throw new ArgumentException($"«{node.Id}»: escribe de 1 a {MaxActions} acciones por evento.");
            if (rule.Moment == TriggerMoment.Timer && Timer is null)
                throw new ArgumentException($"«{node.Id}»: indica cuándo vence el temporizador.");
            for (var index = 0; index < rule.Statements.Length; index++)
            {
                try
                {
                    switch (LifecycleStatement.Parse(rule.Statements[index]))
                    {
                        case LifecycleStatement.Assign(var action):
                            if (action.Target.Owner is null || ExpressionValidation.IsPiece(action.Target.Owner) ||
                                ExpressionValidation.IsParameter(action.Target.Owner))
                                throw new ArgumentException("Escribe en una etiqueta, por ejemplo esta.contador.");
                            ExpressionValidation.ValidateReference(action.Target, node, nodes, attributes, globals);
                            Check(action.Value, rule.Moment);
                            break;
                        case LifecycleStatement.Send(var target, var delay, var payload):
                            ExpressionValidation.FindNode(target, nodes);
                            Check(delay, rule.Moment);
                            Check(payload, rule.Moment);
                            break;
                    }
                }
                catch (Exception error) when (error is ArgumentException or ExpressionException)
                {
                    throw new ArgumentException($"«{node.Id}», {LifecycleRule.Label(rule.Moment)}, línea {index + 1}: {error.Message}", error);
                }
            }
        }

        void Check(Expression expression, TriggerMoment moment) =>
            ExpressionValidation.Validate(expression, node, nodes, attributes, globals, tables, allowPiece: LifecycleRule.HasPiece(moment));
    }
}
