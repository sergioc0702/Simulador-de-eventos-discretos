namespace Simulador.Engine.Recording;

public enum CalendarEventKind
{
    Custom, Arrival, ProcessComplete, SetupComplete, BatchDeadline, Failure, Repair,
    ShiftStart, ShiftEnd, ShiftPause, BeltReady, BeltRoom, StorageReady,
    OperatorArrival, OperatorReturn, VehicleArrival, VehicleLoaded, VehicleUnloaded, ProcessToken
}

public readonly record struct CalendarEntry(double Time, int Priority, long Sequence, CalendarEventKind Kind, string? ElementId);
