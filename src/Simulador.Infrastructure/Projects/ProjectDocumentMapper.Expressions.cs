using System.Collections.Immutable;
using Simulador.Application;
using Simulador.Model;
using Simulador.Model.Expressions;

namespace Simulador.Infrastructure.Projects;

internal static partial class ProjectDocumentMapper
{
    private const int ExpressionVersion = 9;

    private static bool UsesExpressions(FlowNodeDefinition node) =>
        !node.Labels.IsDefaultOrEmpty ||
        node.Triggers is { } triggers && (!triggers.Enter.IsEmpty || !triggers.BeforeExit.IsEmpty) ||
        node.Routing.Routes.Any(route => route.ConditionExpression is not null) ||
        node is ProcessorNodeDefinition machine && (machine.Processor.ProcessingTime is ExpressionDistribution ||
            machine.Processor.TimesByType?.Any(time => time.Time is ExpressionDistribution) == true);

    private static TriggerDocument? WriteTriggers(TriggerDefinition? triggers) =>
        triggers is null || (triggers.Enter.IsEmpty && triggers.BeforeExit.IsEmpty && !triggers.HasLifecycle)
            ? null : new TriggerDocument
            {
                Enter = triggers.Enter.Select(action => action.Text).ToArray(),
                BeforeExit = triggers.BeforeExit.Select(action => action.Text).ToArray(),
                ReceiveInto = triggers.ReceiveInto,
                Timer = triggers.Timer is { } timer ? new TriggerTimerDocument { First = timer.First, Repeat = timer.Repeat } : null,
                Lifecycle = triggers.Lifecycle.IsDefaultOrEmpty ? null : triggers.Lifecycle.Select(rule => new LifecycleTriggerDocument
                {
                    Moment = rule.Moment, Statements = rule.Statements.ToArray()
                }).ToArray()
            };

    private static FlowNodeDefinition ReadCustomLogic(FlowNodeDefinition definition, NodeDocument node, int index, int version)
    {
        var path = $"$.nodes[{index}]";
        if (version < ExpressionVersion)
        {
            if (node.Labels is not null) throw RequiresExpressions(path + ".labels");
            if (node.Triggers is not null) throw RequiresExpressions(path + ".triggers");
        }

        if (version < LifecycleVersion && node.Triggers is { } triggerDocument)
        {
            var field = triggerDocument.Lifecycle is not null ? "lifecycle" : triggerDocument.Timer is not null ? "timer"
                : triggerDocument.ReceiveInto is not null ? "receiveInto" : null;
            if (field is not null)
                throw new ProjectFormatException("Los eventos, mensajes y temporizadores requieren la versión 25.",
                    ProjectFormatError.InvalidProject, $"{path}.triggers.{field}");
        }
        var labels = node.Labels?.Select((label, i) => label is not null
            ? new ElementLabel(label.Name, label.Value)
            : throw new ProjectFormatException("Escribe un nombre y un valor para cada etiqueta.", ProjectFormatError.InvalidProject, $"{path}.labels[{i}]"));
        return definition with
        {
            Labels = labels?.ToImmutableArray() ?? [],
            Triggers = node.Triggers is { } triggers ? new TriggerDefinition(
                ReadActions(triggers.Enter, path + ".triggers.enter"),
                ReadActions(triggers.BeforeExit, path + ".triggers.beforeExit"))
            {
                ReceiveInto = triggers.ReceiveInto,
                Timer = triggers.Timer is { } timer ? new TriggerTimer(timer.First, timer.Repeat) : null,
                Lifecycle = (triggers.Lifecycle ?? []).Select((rule, i) => rule?.Statements is null
                    ? throw new ProjectFormatException("Completa el evento y sus acciones.", ProjectFormatError.InvalidProject,
                        $"{path}.triggers.lifecycle[{i}]")
                    : new LifecycleRule(rule.Moment, [.. ReadActions(rule.Statements,
                        $"{path}.triggers.lifecycle[{i}].statements").Select(action => action.Text)])).ToImmutableArray()
            } : null
        };
    }

    private static ImmutableArray<ExpressionActionDefinition> ReadActions(string[] actions, string path) =>
        actions.Select((text, i) => text is not null
            ? new ExpressionActionDefinition(text)
            : throw new ProjectFormatException("Escribe una acción en esa línea o quítala.", ProjectFormatError.InvalidProject, $"{path}[{i}]")).ToImmutableArray();

    private static ProjectFormatException RequiresExpressions(string path) =>
        new("Las etiquetas, los disparadores y las expresiones requieren la versión 9.", ProjectFormatError.InvalidProject, path);
}
