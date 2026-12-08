using Simulador.Engine.Recording;

namespace Simulador.Engine.Flow;

internal sealed partial class OperatorPoolState
{
    private List<OperatorTransfer>? _waitingDeliveries;

    void IEntityTransport.Request(NodeState origin, NodeState target, FlowEntity entity)
    {
        var transfer = new OperatorTransfer(Run, this, origin, target, entity);
        origin.PendingTrip = transfer;
        if (TryAcquire(transfer, 1)) transfer.OnOperatorsGranted();
    }

    internal void Carry(OperatorTransfer transfer, string target)
    {
        var person = _assigned[transfer].Operators[0];
        var walker = _people[person];
        Run.StartTravel(walker, _position(target), startIfStationary: false);
        var time = walker.OnTheWay ? walker.ArriveAt : Run.Now;
        ScheduleEvent(time, _ =>
        {
            if (walker.OnTheWay) StopWalking(person, time);
            if (!transfer.TryDeliver()) (_waitingDeliveries ??= []).Add(transfer);
            Run.DrainTransfers();
        }, CalendarEventKind.OperatorDelivery);
    }

    internal bool HasWaitingDeliveries => _waitingDeliveries is { Count: > 0 };

    internal void RetryDeliveries()
    {
        if (_waitingDeliveries is not { } waiting) return;
        for (var index = 0; index < waiting.Count;)
        {
            if (waiting[index].TryDeliver()) waiting.RemoveAt(index);
            else index++;
        }
    }
}
