namespace Simulador.Engine.Flow;

/// <summary>A group that moves an entity from its origin to a reserved destination.</summary>
internal interface IEntityTransport
{
    void Request(NodeState origin, NodeState target, FlowEntity entity);
}

/// <summary>Pickup is retried if the origin could not release its reserved entity.</summary>
internal interface IEntityTransfer
{
    void TryLoad();
}
