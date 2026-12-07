using Simulador.Model;

namespace Simulador.Application.Editing;

public sealed partial class EditorDocument
{
    private void CheckTokenResource(string id, int available)
    {
        foreach (var flow in Current.ProcessFlows)
        {
            var required = flow.Activities.Any(activity => activity switch
            {
                TakeResource take => take.ResourceId == id && take.Units > available,
                ReturnResource give => give.ResourceId == id && available == 0,
                _ => false
            });
            if (required) throw new ArgumentException($"El flujo «{flow.Name}» utiliza «{id}». Ajusta sus tarjetas antes de cambiar el recurso.");
        }
    }

    public void SetProcessFlows(IEnumerable<ProcessFlowDefinition> flows)
    {
        var next = flows.ToArray();
        ProcessFlowDefinition.Validate(next, Current.Network);
        var current = Current.ProcessFlows;
        if (current.Count == next.Length && current.Zip(next).All(pair => pair.First.Name == pair.Second.Name
            && pair.First.StartAt == pair.Second.StartAt && pair.First.Activities.SequenceEqual(pair.Second.Activities))) return;
        Current = _history.Execute(Current, new ProcessFlowsChange(current, next));
    }
}

internal sealed record ProcessFlowsChange(IReadOnlyList<ProcessFlowDefinition> Before, IReadOnlyList<ProcessFlowDefinition> After) : EditorChange
{
    public override SimulationProject Apply(SimulationProject project, bool forward) =>
        project with { ProcessFlows = forward ? After : Before };
}
