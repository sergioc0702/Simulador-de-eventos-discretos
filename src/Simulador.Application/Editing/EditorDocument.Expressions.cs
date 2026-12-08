using Simulador.Model;
using Simulador.Model.Expressions;

namespace Simulador.Application.Editing;

public sealed partial class EditorDocument
{
    private static FlowNodeDefinition RemapExpressions(FlowNodeDefinition node, IReadOnlyDictionary<string, string> mapping)
    {
        ExpressionDefinition? Remap(ExpressionDefinition? expression) => expression is null ? null :
            new(ExpressionParser.RemapNodes(expression.Text, mapping));
        ExpressionActionDefinition RemapAction(ExpressionActionDefinition action) =>
            new(ExpressionParser.RemapNodes(action.Text, mapping, action: true));
        Distribution RemapTime(Distribution time) => time is ExpressionDistribution expression
            ? new ExpressionDistribution(ExpressionParser.RemapNodes(expression.Text, mapping)) : time;

        var routing = node.Routing;
        if (routing.Expression is not null || routing.Routes.Any(route => route.ConditionExpression is not null))
            node = node with { Routing = new RoutingDefinition(routing.Rule, routing.Routes.Select(route =>
                route with { ConditionExpression = Remap(route.ConditionExpression) }).ToArray())
                { TransporterId = routing.TransporterId, Expression = Remap(routing.Expression) } };
        if (node.Triggers is { } triggers)
            node = node with
            {
                Triggers = new([.. triggers.Enter.Select(RemapAction)], [.. triggers.BeforeExit.Select(RemapAction)])
                {
                    ReceiveInto = triggers.ReceiveInto, Timer = triggers.Timer,
                    Lifecycle = [.. triggers.Lifecycle.Select(rule => rule with
                    {
                        Statements = [.. rule.Statements.Select(text => LifecycleStatement.Remap(text, mapping))]
                    })]
                }
            };
        if (node.Pull is { } pull)
            node = node with { Pull = pull with { Requirement = Remap(pull.Requirement), Value = Remap(pull.Value) } };
        if (node is ProcessorNodeDefinition { Processor: var settings } machine)
            node = machine with { Processor = settings with
            {
                ProcessingTime = RemapTime(settings.ProcessingTime),
                TimesByType = settings.TimesByType?.Select(item => item with { Time = RemapTime(item.Time) }).ToArray()
            } };
        return node;
    }
}
