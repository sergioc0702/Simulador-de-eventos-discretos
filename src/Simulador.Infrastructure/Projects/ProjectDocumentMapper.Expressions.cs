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
        triggers is null || (triggers.Enter.IsEmpty && triggers.BeforeExit.IsEmpty)
            ? null : new TriggerDocument
            {
                Enter = triggers.Enter.Select(action => action.Text).ToArray(),
                BeforeExit = triggers.BeforeExit.Select(action => action.Text).ToArray()
            };

    private static FlowNodeDefinition ReadCustomLogic(FlowNodeDefinition definition, NodeDocument node, int index, int version)
    {
        var path = $"$.nodes[{index}]";
        if (version < ExpressionVersion)
        {
            if (node.Labels is not null) throw RequiresExpressions(path + ".labels");
            if (node.Triggers is not null) throw RequiresExpressions(path + ".triggers");
        }

        var labels = node.Labels?.Select((label, i) => label is not null
            ? new ElementLabel(label.Name, label.Value)
            : throw new ProjectFormatException("Escribe un nombre y un valor para cada etiqueta.", ProjectFormatError.InvalidProject, $"{path}.labels[{i}]"));
        return definition with
        {
            Labels = labels?.ToImmutableArray() ?? [],
            Triggers = node.Triggers is { } triggers ? new TriggerDefinition(
                ReadActions(triggers.Enter, path + ".triggers.enter"),
                ReadActions(triggers.BeforeExit, path + ".triggers.beforeExit")) : null
        };
    }

    private static ImmutableArray<ExpressionActionDefinition> ReadActions(string[] actions, string path) =>
        actions.Select((text, i) => text is not null
            ? new ExpressionActionDefinition(text)
            : throw new ProjectFormatException("Escribe una acción en esa línea o quítala.", ProjectFormatError.InvalidProject, $"{path}[{i}]")).ToImmutableArray();

    private static ProjectFormatException RequiresExpressions(string path) =>
        new("Las etiquetas, los disparadores y las expresiones requieren la versión 9.", ProjectFormatError.InvalidProject, path);
}
