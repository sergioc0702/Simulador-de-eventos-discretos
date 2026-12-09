namespace Simulador.Desktop;

public partial class MainWindow
{
    internal async Task PrepareLiveChartsCaptureAsync()
    {
        _viewModel.SelectNode("maquina");
        _viewModel.LiveChartsExpanded = true;
        _viewModel.StopAt = "29";
        await _viewModel.RunForCaptureAsync();
        UpdateLayout();
        Surface.FitToContent();
    }

    internal async Task PrepareStatesReportCaptureAsync(string reportPath)
    {
        await PrepareVariantBatchCaptureAsync();
        Analysis.ResultTabs.SelectedItem = Analysis.StatesTab;
        await _viewModel.WriteReportAsync(reportPath);
    }
}
