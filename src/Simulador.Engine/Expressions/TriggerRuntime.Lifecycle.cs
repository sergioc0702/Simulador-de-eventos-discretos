using Simulador.Engine.Flow;
using Simulador.Engine.Recording;
using Simulador.Model.Expressions;

namespace Simulador.Engine.Expressions;

internal sealed partial class TriggerRuntime
{
    private readonly NodeState _owner;
    private readonly TriggerTimer? _timer;
    private readonly int? _receiveInto;
    private readonly Dictionary<TriggerMoment, Action<FlowEntity>[]>? _lifecycle;

    internal void StartLifecycle()
    {
        Fire(TriggerMoment.Reset);
        if (_timer is { } timer)
            _run.Calendar.Schedule(timer.First, OnTimer, kind: CalendarEventKind.NodeTimer, elementId: _owner.Id);
    }

    internal void Fire(TriggerMoment moment, FlowEntity entity = default)
    {
        if (_lifecycle is null || !_lifecycle.TryGetValue(moment, out var actions)) return;
        foreach (var action in actions) action(entity);
    }

    private Action<FlowEntity> BindStatement(TriggerMoment moment, string text)
    {
        var context = LifecycleRule.Label(moment);
        switch (LifecycleStatement.Parse(text))
        {
            case LifecycleStatement.Assign(var action):
            {
                var owner = _expressions.ResolveNode(action.Target.Owner!);
                var index = owner.LabelIndex(action.Target.Name);
                var value = _expressions.Bind(action.Value);
                return entity => owner.SetLabel(index, _expressions.Evaluate(value, entity, context));
            }
            case LifecycleStatement.Send(var target, var wait, var data):
            {
                var destination = _run.ExpressionNode(target);
                var delay = _expressions.Bind(wait);
                var payload = _expressions.Bind(data);
                return entity =>
                {
                    var seconds = _expressions.Evaluate(delay, entity, context);
                    if (seconds < 0 || !double.IsFinite(_run.Now + seconds))
                        throw _expressions.Fault(context, "la demora del mensaje debe ser finita y no negativa.");
                    var value = _expressions.Evaluate(payload, entity, context);
                    _run.Calendar.Schedule(_run.AfterDelay(seconds), _ => Deliver(destination, value),
                        kind: CalendarEventKind.NodeMessage, elementId: destination.Id);
                };
            }
            default:
                throw new InvalidOperationException("Acción de evento desconocida.");
        }
    }

    private void Deliver(NodeState destination, double payload)
    {
        if (destination.Triggers is not { } receiver) return;
        if (receiver._receiveInto is { } index) destination.SetLabel(index, payload);
        receiver.Fire(TriggerMoment.Message);
        _run.RequestTransfer(destination);
        _run.DrainTransfers();
    }

    private void OnTimer(Simulation _)
    {
        Fire(TriggerMoment.Timer);
        if (_timer!.Repeat is { } interval)
            _run.Calendar.Schedule(_run.AfterDelay(interval), OnTimer, kind: CalendarEventKind.NodeTimer, elementId: _owner.Id);
        _run.RequestTransfer(_owner);
        _run.DrainTransfers();
    }
}
