namespace Simulador.Desktop.ViewModels;

internal sealed partial class MainViewModel
{
    private bool _diagnosticsExpanded;
    public RunDiagnosticsViewModel Diagnostics { get; }

    public bool DiagnosticsExpanded
    {
        get => _diagnosticsExpanded;
        set
        {
            if (!Set(ref _diagnosticsExpanded, value)) return;
            if (value) LiveInspector = false;
            if (value)
            {
                LiveChartsExpanded = false;
                DashboardExpanded = false;
                Diagnostics.LoadElements();
            }
            RefreshDiagnosticsVisibility();
        }
    }

    public bool ShowDiagnostics => IsRunMode && DiagnosticsExpanded;

    private void RefreshDiagnosticsVisibility()
    {
        Raise(nameof(ShowDiagnostics));
        RefreshDiagnostics();
    }

    private void RefreshDiagnostics()
    {
        if (_session is { } session) session.MonitorConnections = ShowDiagnostics || IndicatorsVisible;
        if (ShowDiagnostics)
        {
            Diagnostics.Connections = _session?.Connections;
            Diagnostics.Show(_session?.Diagnostics);
        }
    }
}
