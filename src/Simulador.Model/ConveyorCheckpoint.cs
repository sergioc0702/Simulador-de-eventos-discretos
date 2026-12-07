namespace Simulador.Model;

/// <summary>A named passage on a belt. A positive dwell makes it a station.</summary>
public readonly record struct ConveyorCheckpoint(string Name, double Position, double Dwell = 0);
