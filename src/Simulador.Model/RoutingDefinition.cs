using System.Collections.ObjectModel;

namespace Simulador.Model;

public enum RoutingRule { Fixed, RoundRobin, ShortestQueue, Weighted }
public sealed record RouteDefinition(string TargetId, double Weight = 1);

public sealed class RoutingDefinition
{
    public RoutingRule Rule { get; }
    public ReadOnlyCollection<RouteDefinition> Routes { get; }

    public RoutingDefinition(RoutingRule rule, params RouteDefinition[] routes)
    {
        ArgumentNullException.ThrowIfNull(routes);
        Rule = rule;
        Routes = Array.AsReadOnly((RouteDefinition[])routes.Clone());
    }

    public static RoutingDefinition To(string targetId) => new(RoutingRule.Fixed, new RouteDefinition(targetId));
    public static RoutingDefinition None { get; } = new(RoutingRule.Fixed);
}
