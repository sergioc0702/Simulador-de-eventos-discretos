using System.Collections.ObjectModel;
using Simulador.Model.Expressions;

namespace Simulador.Model;

public enum RoutingRule { Fixed, RoundRobin, ShortestQueue, Weighted, ByType, ByAttribute, FirstAvailable, RandomAvailable, ByExpression, ByOutput }

/// <summary>
/// <paramref name="Type"/> is only used by <see cref="RoutingRule.ByType"/>: the entity type this
/// route accepts, or null for "every other type".
/// </summary>
public sealed record RouteDefinition(string TargetId, double Weight = 1, int? Type = null)
{
    /// <summary>
    /// Only with <see cref="RoutingRule.ByAttribute"/>: the first route, in order, whose condition holds
    /// takes the entity; a route without one takes those no condition matched.
    /// </summary>
    public AttributeCondition? Condition { get; init; }
    public ExpressionDefinition? ConditionExpression { get; init; }
    public bool OneWay { get; init; }
    public bool Exclusive { get; init; }
    public bool HasCondition => Condition is not null || ConditionExpression is not null;
}

public sealed class RoutingDefinition
{
    public RoutingRule Rule { get; }
    public ReadOnlyCollection<RouteDefinition> Routes { get; }
    /// <summary>The vehicle or walking operator group that carries every entity this element sends, or null to hand them over directly.</summary>
    public string? TransporterId { get; init; }
    public ExpressionDefinition? Expression { get; init; }

    public bool IsDisabled(RouteDefinition route) =>
        Rule is RoutingRule.Weighted or RoutingRule.RandomAvailable && route.Weight == 0;

    public RoutingDefinition(RoutingRule rule, params RouteDefinition[] routes)
    {
        ArgumentNullException.ThrowIfNull(routes);
        Rule = rule;
        Routes = Array.AsReadOnly((RouteDefinition[])routes.Clone());
    }

    /// <summary>The same element's routing with other routes, keeping its transporter and expression.</summary>
    public RoutingDefinition With(RoutingRule rule, IEnumerable<RouteDefinition> routes) =>
        new(rule, routes.ToArray()) { TransporterId = TransporterId, Expression = Expression };

    public static RoutingDefinition To(string targetId) => new(RoutingRule.Fixed, new RouteDefinition(targetId));
    public static RoutingDefinition None { get; } = new(RoutingRule.Fixed);
}
