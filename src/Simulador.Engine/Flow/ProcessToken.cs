using Simulador.Engine.Recording;
using Simulador.Model;

namespace Simulador.Engine.Flow;

internal interface IResourceRequester
{
    string RequesterName { get; }
    void NotifyAvailable();
}

/// <summary>Control state scheduled on the plant clock. Each call pushes a return address.</summary>
internal sealed class ProcessToken : IResourceRequester
{
    private readonly NetworkRun _run;
    private readonly IReadOnlyDictionary<string, ProcessFlowDefinition> _flows;
    private readonly IReadOnlyDictionary<string, ResourceState> _resources;
    private readonly Stack<(ProcessFlowDefinition Flow, int Next)> _frames = new();
    private readonly Dictionary<string, int> _held = new();
    private readonly string _name;
    public string RequesterName => _name;
    private readonly Action<Simulation> _advance;
    private bool _scheduled;
    private double? _waitingSince;

    internal ProcessToken(NetworkRun run, ProcessFlowDefinition flow, IReadOnlyDictionary<string, ProcessFlowDefinition> flows,
        IReadOnlyDictionary<string, ResourceState> resources)
    {
        _run = run;
        _name = flow.Name;
        _flows = flows;
        _resources = resources;
        _advance = Advance;
        _frames.Push((flow, 0));
        Schedule(flow.StartAt!.Value);
    }

    public void NotifyAvailable() => Schedule(_run.Now);

    private void Schedule(double time)
    {
        if (_scheduled) return;
        _scheduled = true;
        _run.Calendar.Schedule(time, _advance, kind: CalendarEventKind.ProcessToken, elementId: _name);
    }

    private void Advance(Simulation simulation)
    {
        _scheduled = false;
        var (flow, index) = _frames.Pop();
        if (index == flow.Activities.Count)
        {
            if (_frames.Count == 0) _run.CompleteToken();
            else Schedule(simulation.Now);
            return;
        }
        var nextTime = simulation.Now;
        var activity = flow.Activities[index];
        if (activity is TakeResource take)
        {
            _waitingSince ??= simulation.Now;
            if (!_resources[take.ResourceId].TryLend(this, _waitingSince.Value, take.Units))
            {
                _frames.Push((flow, index));
                return;
            }
            _waitingSince = null;
            _held.Add(take.ResourceId, take.Units);
            _run.DrainTransfers();
        }
        _frames.Push((flow, index + 1));
        switch (activity)
        {
            case ReturnResource give:
                _resources[give.ResourceId].Give(_held[give.ResourceId]);
                _held.Remove(give.ResourceId);
                _run.DrainTransfers();
                break;
            case ProcessDelay delay:
                nextTime = _run.AfterDelay(delay.Seconds);
                break;
            case CallProcess call:
                _frames.Push((_flows[call.FlowName], 0));
                break;
        }
        Schedule(nextTime);
    }
}
