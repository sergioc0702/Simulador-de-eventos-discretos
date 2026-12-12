namespace Simulador.Application.Editing;

internal sealed record DashboardChange(DashboardSettings Before, DashboardSettings After, EditorChange? Inner = null) : EditorChange
{
    public override SimulationProject Apply(SimulationProject project, bool forward)
        => (Inner?.Apply(project, forward) ?? project) with { Dashboard = forward ? After : Before };
}

public sealed partial class EditorDocument
{
    public void SetDashboard(DashboardSettings settings)
    {
        settings.Validate(Current);
        Current = _history.Execute(Current, new DashboardChange(Current.Dashboard, settings));
    }
}
