namespace Simulador.Application.Editing;

public sealed partial class EditorDocument
{
    public void SetPlan(PlantPlan? plan)
    {
        var next = plan is { HasContent: true } ? plan : null;
        if (ReferenceEquals(Current.Plan, next)) return;
        Current = _history.Execute(Current, new PlanChange(Current.Plan, next));
    }
}

internal sealed record PlanChange(PlantPlan? Before, PlantPlan? After) : EditorChange
{
    public override SimulationProject Apply(SimulationProject project, bool forward) =>
        project with { Plan = forward ? After : Before };
}
