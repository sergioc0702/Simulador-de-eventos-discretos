using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
using Simulador.Application;
using Simulador.Application.Execution;
using Simulador.Desktop.ViewModels;
using Simulador.Model;

namespace Simulador.Desktop;

public partial class MainWindow
{
    internal async Task MeasureLiveChartsAsync(string outputPath, int repetitions)
    {
        const long pieces = 1_000_000;
        var project = new SimulationProject("L1", new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 1, pieces), RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
            new ProcessorNodeDefinition("maquina", new ProcessorDefinition(.5), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")), new RunSettings(pieces));
        var rows = new List<LiveMeasurement>(2 * repetitions);
        await Measure(visible: false);
        await Measure(visible: true);
        for (var i = 0; i < repetitions; i++)
        {
            var firstVisible = i % 2 == 0;
            rows.Add(await Measure(firstVisible));
            rows.Add(await Measure(!firstVisible));
        }
        await File.WriteAllTextAsync(outputPath, JsonSerializer.Serialize(rows));

        async Task<LiveMeasurement> Measure(bool visible)
        {
            _viewModel.AdoptForCapture(project);
            _viewModel.SelectNode("maquina");
            _viewModel.Mode = EditorMode.Run;
            _viewModel.LiveChartsExpanded = visible;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            UpdateLayout();
            if (visible != (LiveChartsHost.IsVisible && LiveChartsHost.ActualWidth > 0) ||
                (!visible && LiveChartsHost.Content is not null))
                throw new InvalidOperationException("El panel no coincide con el estado de la medición.");

            var refreshes = 0;
            void CountRefresh(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
            {
                if (args.PropertyName == nameof(LiveChartsViewModel.Series) && _viewModel.IsRunning &&
                    _viewModel.LiveCharts.Series is { Count: > 0 and < RunSeries.Intervals }) refreshes++;
            }

            _viewModel.LiveCharts.PropertyChanged += CountRefresh;
            Stopwatch watch;
            try
            {
                watch = Stopwatch.StartNew();
                await _viewModel.RunForCaptureAsync();
                watch.Stop();
            }
            finally { _viewModel.LiveCharts.PropertyChanged -= CountRefresh; }
            if (_viewModel.Results.Snapshot?.CompletedCount != pieces || _viewModel.RunEventCount != pieces * 2)
                throw new InvalidOperationException("La corrida L1 no completó las piezas y eventos esperados.");
            if (visible != (refreshes > 0))
                throw new InvalidOperationException("El refresco de gráficas no coincide con el panel medido.");
            return new LiveMeasurement(visible, _viewModel.RunEventCount, watch.Elapsed.TotalMilliseconds,
                _viewModel.RunEventCount / watch.Elapsed.TotalSeconds, refreshes);
        }
    }

    private sealed record LiveMeasurement(bool Visible, long Events, double Milliseconds, double EventsPerSecond, int Refreshes);
}
