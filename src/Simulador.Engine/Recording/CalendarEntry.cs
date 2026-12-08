namespace Simulador.Engine.Recording;

public enum CalendarEventKind
{
    Custom, Arrival, ProcessComplete, SetupComplete, BatchDeadline, Failure, Repair,
    ShiftStart, ShiftEnd, ShiftPause, BeltReady, BeltRoom, StorageReady,
    OperatorArrival, OperatorReturn, VehicleArrival, VehicleLoaded, VehicleUnloaded, ProcessToken, BeltMotion, StorageOrder, AgvCharged, OperatorDelivery, ProcessStageComplete, NodeMessage, NodeTimer
}

public readonly record struct CalendarEntry(double Time, int Priority, long Sequence, CalendarEventKind Kind, string? ElementId)
{
    public string? Detail { get; init; }
}
