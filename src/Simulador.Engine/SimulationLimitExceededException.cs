namespace Simulador.Engine;

public sealed class SimulationLimitExceededException(double time, int limit)
    : InvalidOperationException($"Exceeded {limit} events without advancing simulated time at {time:R} seconds.");
