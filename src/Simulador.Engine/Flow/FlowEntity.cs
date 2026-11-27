namespace Simulador.Engine.Flow;

internal readonly record struct FlowEntity(long Id, double CreatedAt, int Priority,
    double WaitingTime = 0, int PreferredDestination = -1);
