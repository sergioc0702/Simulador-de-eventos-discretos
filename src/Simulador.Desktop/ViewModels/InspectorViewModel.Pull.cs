using Simulador.Application;
using Simulador.Model;
using Simulador.Model.Expressions;

namespace Simulador.Desktop.ViewModels;

public sealed partial class InspectorViewModel
{
    private static readonly IReadOnlyList<Choice<PullRule>> PullRuleOptions = Array.AsReadOnly(
        Enum.GetValues<PullRule>().Select(rule => new Choice<PullRule>(rule, NodeKinds.PullName(rule))).ToArray());
    private Choice<PullRule> _pullChoice = PullRuleOptions[0];
    private bool _pulls;
    private string _routingExpression = "", _pullRequirement = "", _pullValue = "";

    public IReadOnlyList<Choice<PullRule>> PullOptions => PullRuleOptions;
    public bool IsByExpression => RoutingChoice.Value == RoutingRule.ByExpression;
    public string RoutingExpression { get => _routingExpression; set => Edit(ref _routingExpression, value); }
    public bool ShowPull => _node is QueueNodeDefinition or ProcessorNodeDefinition or StorageNodeDefinition or ConveyorNodeDefinition;
    public bool Pulls { get => _pulls; set => Edit(ref _pulls, value); }
    public Choice<PullRule> PullChoice
    {
        get => _pullChoice;
        set { Edit(ref _pullChoice, value); Raise(nameof(ShowPullValue)); }
    }
    public string PullRequirement { get => _pullRequirement; set => Edit(ref _pullRequirement, value); }
    public string PullValue { get => _pullValue; set => Edit(ref _pullValue, value); }
    public bool ShowPullValue => PullChoice.Value == PullRule.ByExpression;

    private void LoadPull(FlowNodeDefinition? node)
    {
        RoutingExpression = node?.Routing.Expression?.Text ?? "";
        Pulls = node?.Pull is not null;
        PullChoice = PullRuleOptions.Single(choice => choice.Value == (node?.Pull?.Rule ?? PullRule.InputOrder));
        PullRequirement = node?.Pull?.Requirement?.Text ?? "";
        PullValue = node?.Pull?.Value?.Text ?? "";
        Raise(nameof(ShowPull));
    }

    private ExpressionDefinition? BuildConnectionExpression()
    {
        if (!IsByExpression) return null;
        if (string.IsNullOrWhiteSpace(RoutingExpression))
            throw new ArgumentException(Routes.Count == 0
                ? "Número de conexión: conecta un destino y escribe la expresión."
                : $"Número de conexión: escribe una expresión que dé un número entre 1 y {Routes.Count}.");
        return new(RoutingExpression.Trim());
    }

    private PullDefinition? BuildPull()
    {
        if (!ShowPull || !Pulls) return null;
        if (ShowPullValue && string.IsNullOrWhiteSpace(PullValue))
            throw new ArgumentException("Valor para jalar: escribe una expresión que permita ordenar las piezas.");
        return new(PullChoice.Value)
        {
            Requirement = string.IsNullOrWhiteSpace(PullRequirement) ? null : new(PullRequirement.Trim()),
            Value = ShowPullValue ? new(PullValue.Trim()) : null
        };
    }
}
