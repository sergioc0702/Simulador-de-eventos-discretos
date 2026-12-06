namespace Simulador.Engine.Recording;

public sealed record RecordingLimits(int MaxSpans = 500_000, int MaxPassages = 1_000_000, int MaxCompletions = 1_000_000,
    int MaxEvents = 10_000);
