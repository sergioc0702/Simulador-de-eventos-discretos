namespace Simulador.Desktop.ViewModels;

internal sealed partial class MainViewModel
{
    private bool _liveChartsExpanded;
    public LiveChartsViewModel LiveCharts { get; } = new();

    public bool LiveChartsExpanded
    {
        get => _liveChartsExpanded;
        set
        {
            if (!Set(ref _liveChartsExpanded, value)) return;
            if (value) LiveInspector = false;
            if (value) { DiagnosticsExpanded = false; DashboardExpanded = false; }
            RefreshLiveChartsVisibility();
        }
    }

    public bool ShowLiveCharts => IsRunMode && LiveChartsExpanded;

    private void RefreshLiveChartsVisibility()
    {
        Raise(nameof(ShowLiveCharts));
        RefreshLiveCharts();
    }

    private void RefreshLiveCharts()
    {
        if (!ShowLiveCharts) { LiveCharts.Clear(); return; }
        LiveCharts.Show(Results.Series, PlantSnapshot, _selectedId, Results.SeriesWarmUp, _selectedIds.Count == 1);
    }
}
