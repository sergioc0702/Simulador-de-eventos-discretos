namespace Simulador.Engine.Flow;

/// <summary>A pickup and delivery that uses the same operator throughout and preserves the target reservation.</summary>
internal sealed class OperatorTransfer(NetworkRun run, OperatorPoolState pool, NodeState origin, NodeState target, FlowEntity entity)
    : IOperatorClient, IEntityTransfer
{
    private FlowEntity _entity = entity;
    private bool _readyToLoad;

    public string Id => origin.Id;
    public string TaskName => $"Traslado a {target.Id}";
    public bool OperatorsOnTheWay { get; set; }
    internal int Priority => _entity.Priority;

    public void OnOperatorsGranted()
    {
        _readyToLoad = true;
        TryLoad();
    }

    public void TryLoad()
    {
        if (!_readyToLoad || !origin.CanRelease(_entity)) return;
        _readyToLoad = false;
        var loaded = origin.TakeReserved(_entity);
        run.Recording?.Leave(loaded.Id);
        _entity = origin.Triggers is { } triggers ? triggers.Complete(loaded) : loaded;
        run.Recording?.Enter(_entity, pool.Id);
        origin.PendingTrip = null;
        origin.AfterTransfer();
        pool.Carry(this, target.Id);
    }

    internal bool TryDeliver()
    {
        target.Unreserve(_entity, origin.Id);
        if (!target.Accepts(_entity, hasReservation: true, origin: origin.Id))
        {
            target.Reserve(_entity, origin.Id);
            return false;
        }
        run.Recording?.Leave(_entity.Id);
        target.Accept(_entity, origin);
        pool.Release(this);
        return true;
    }
}
