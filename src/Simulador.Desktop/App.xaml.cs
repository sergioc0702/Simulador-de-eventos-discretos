using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Simulador.Application;
using Simulador.Infrastructure.Projects;

namespace Simulador.Desktop;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            var capture = e.Args.Length == 2 && e.Args[0] is "--capture" or "--capture-result" or "--capture-group" or "--capture-compact" or "--capture-types" or "--capture-breakdowns" or "--capture-setup" or "--capture-batch" or "--capture-assembly" or "--capture-replications" or "--capture-operators" or "--capture-conveyor" or "--capture-analyze" or "--capture-build" or "--capture-inspector" or "--capture-preferences" or "--capture-dark" or "--capture-dark-compact" or "--capture-workspace" or "--capture-workspace-compact" or "--capture-transporters" or "--capture-paused" or "--capture-motion" or "--capture-walking" or "--capture-paths" or "--capture-storage" or "--capture-shifts" or "--capture-arrivals" or "--capture-attributes" or "--capture-series" or "--capture-scenarios" or "--capture-variant-comparison" or "--capture-live-charts" or "--capture-states-report" or "--capture-logic" or "--capture-logic-build" or "--capture-catalog" or "--capture-object-stats" or "--capture-connections-3d" or "--capture-floating-properties" or "--capture-dashboard" or "--capture-duration" or "--capture-welcome" or "--capture-lesson-compact" or "--capture-flow-compact" or "--capture-people" or "--capture-fluid" or "--capture-handling" or "--capture-handling-compact" or "--capture-library" or "--capture-3d" or "--capture-3d-large" or "--capture-measures" or "--capture-measure-results" or "--capture-optimizer" or "--capture-fit" ? e.Args[1] : null;
            var measureCharts = e.Args is ["--measure-live-charts", _, _];
            var splash = capture is null && !measureCharts ? new BrandWindow(startup: true) : null;
            splash?.Show();
            // Composition root: the only place that chooses concrete infrastructure.
            var projects = new ProjectService(new JsonProjectStore());
            var window = new MainWindow(projects) { CaptureMode = capture is not null || measureCharts,
                StartupProject = e.Args is [var path] && !path.StartsWith("--", StringComparison.Ordinal) ? path : null };
            if (capture is null)
            {
                window.Width = Math.Max(1000, Math.Min(1360, SystemParameters.WorkArea.Width - 48));
                window.Height = Math.Max(620, Math.Min(820, SystemParameters.WorkArea.Height - 48));
            }
            else if (e.Args[0] is "--capture-compact" or "--capture-workspace-compact" or "--capture-dark-compact" or "--capture-handling-compact" or "--capture-flow-compact" or "--capture-lesson-compact") { window.Width = 1000; window.Height = 620; }
            MainWindow = window;
            if (splash != null) window.ContentRendered += CloseSplash;
            window.Show();
            void CloseSplash(object? sender, EventArgs args)
            {
                window.ContentRendered -= CloseSplash;
                splash?.Close();
            }
            if (measureCharts)
            {
                window.Dispatcher.BeginInvoke(async () =>
                {
                    try
                    {
                        await window.MeasureLiveChartsAsync(e.Args[1], int.Parse(e.Args[2], System.Globalization.CultureInfo.InvariantCulture));
                        window.Close();
                    }
                    catch (Exception error) { File.WriteAllText(e.Args[1] + ".error.txt", error.ToString()); Shutdown(1); }
                }, DispatcherPriority.ApplicationIdle);
                return;
            }
            if (capture is not null)
                window.Dispatcher.BeginInvoke(async () =>
                {
                    try
                    {
                        if (e.Args[0] == "--capture-result") await window.PrepareCaptureAsync();
                        if (e.Args[0] is "--capture-group" or "--capture-compact") await window.PrepareGroupCaptureAsync();
                        if (e.Args[0] == "--capture-types") await window.PrepareTypesCaptureAsync();
                        if (e.Args[0] == "--capture-breakdowns") await window.PrepareBreakdownsCaptureAsync();
                        if (e.Args[0] == "--capture-setup") await window.PrepareSetupCaptureAsync();
                        if (e.Args[0] == "--capture-batch") await window.PrepareBatchCaptureAsync();
                        if (e.Args[0] == "--capture-assembly") await window.PrepareAssemblyCaptureAsync();
                        if (e.Args[0] == "--capture-replications") await window.PrepareReplicationsCaptureAsync();
                        if (e.Args[0] == "--capture-operators") await window.PrepareOperatorsCaptureAsync();
                        if (e.Args[0] == "--capture-conveyor") await window.PrepareConveyorCaptureAsync();
                        if (e.Args[0] == "--capture-analyze") await window.PrepareAnalyzeCaptureAsync();
                        if (e.Args[0] is "--capture-workspace" or "--capture-workspace-compact") window.PrepareWorkspaceCapture();
                        if (e.Args[0] == "--capture-inspector") window.Surface.SelectionRequest?.Invoke("maquina", false, false);
                        if (e.Args[0] == "--capture-build") await window.PrepareBuildCaptureAsync();
                        if (e.Args[0] == "--capture-transporters") await window.PrepareTransportersCaptureAsync();
                        if (e.Args[0] == "--capture-paused") await window.PreparePausedCaptureAsync();
                        if (e.Args[0] == "--capture-motion") await window.PrepareMotionCaptureAsync();
                        if (e.Args[0] == "--capture-walking") await window.PrepareWalkingCaptureAsync();
                        if (e.Args[0] == "--capture-paths") await window.PreparePathsCaptureAsync();
                        if (e.Args[0] == "--capture-storage") await window.PrepareStorageCaptureAsync();
                        if (e.Args[0] == "--capture-shifts") await window.PrepareShiftsCaptureAsync();
                        if (e.Args[0] == "--capture-arrivals") await window.PrepareArrivalsCaptureAsync();
                        if (e.Args[0] == "--capture-attributes") await window.PrepareAttributesCaptureAsync();
                        if (e.Args[0] == "--capture-series") await window.PrepareSeriesCaptureAsync();
                        if (e.Args[0] == "--capture-scenarios") await window.PrepareScenariosCaptureAsync();
                        if (e.Args[0] == "--capture-variant-comparison") await window.PrepareVariantBatchCaptureAsync();
                        if (e.Args[0] == "--capture-live-charts") await window.PrepareLiveChartsCaptureAsync();
                        if (e.Args[0] == "--capture-states-report") await window.PrepareStatesReportCaptureAsync(Path.ChangeExtension(capture, ".html"));
                        if (e.Args[0] == "--capture-logic") await window.PrepareLogicCaptureAsync();
                        if (e.Args[0] == "--capture-logic-build") await window.PrepareLogicBuildCaptureAsync();
                        if (e.Args[0] == "--capture-object-stats")
                        {
                            await window.Prepare3DCaptureAsync();
                            ((ViewModels.MainViewModel)window.DataContext).LiveInspector = true;
                        }
                        if (e.Args[0] is "--capture-library" or "--capture-connections-3d") window.PrepareLibraryCapture(e.Args[0] == "--capture-connections-3d");
                        if (e.Args[0] is "--capture-welcome" or "--capture-lesson-compact")
                        {
                            var learner = (ViewModels.MainViewModel)window.DataContext;
                            learner.ShowWelcome();
                            if (e.Args[0] == "--capture-lesson-compact")
                            {
                                await learner.BeginLessonAsync();
                                for (int i = 0; i < 6; i++) await learner.AdvanceLessonAsync();
                            }
                            window.UpdateLayout();
                            window.Surface.FitToContent();
                        }
                        if (e.Args[0] is "--capture-people" or "--capture-fluid" or "--capture-flow-compact")
                        {
                            var model = (ViewModels.MainViewModel)window.DataContext;
                            bool people = e.Args[0] == "--capture-people";
                            await model.LoadTemplateAsync(people ? "personas" : "fluidos");
                            model.Is3D = true;
                            window.ShowObjects = false;
                            if (e.Args[0] == "--capture-flow-compact")
                            {
                                window.ShowInspector = window.InspectorPinned = true;
                                model.SelectNode("valvula");
                            }
                            else
                            {
                                model.StopAt = "12";
                                await model.RunForCaptureAsync();
                                model.SelectNode(people ? "senda" : "tanque");
                            }
                            window.UpdateLayout();
                            window.View3D.RebuildNow();
                            window.View3D.FitToContent();
                        }
                        if (e.Args[0] is "--capture-handling" or "--capture-handling-compact")
                        {
                            var model = (ViewModels.MainViewModel)window.DataContext;
                            await model.LoadTemplateAsync("manipulacion");
                            model.Is3D = true;
                            window.ShowObjects = false;
                            if (e.Args[0] == "--capture-handling")
                            {
                                model.StopAt = "18";
                                await model.RunForCaptureAsync();
                            }
                            else window.ShowInspector = window.InspectorPinned = true;
                            model.SelectNode(e.Args[0] == "--capture-handling" ? "elevador" : "robot");
                            window.UpdateLayout();
                            window.View3D.RebuildNow();
                            window.View3D.FitToContent();
                        }
                        if (e.Args[0] == "--capture-dashboard")
                        {
                            var model = (ViewModels.MainViewModel)window.DataContext;
                            await model.RunForCaptureAsync();
                            model.DashboardExpanded = true;
                            model.CreateBoard("Recursos", "Recursos");
                            model.CreateBoard("Producción", "Producción");
                            model.SelectNode("salida");
                            window.UpdateLayout();
                            window.Surface.FitToContent();
                            File.WriteAllText(Path.ChangeExtension(capture, ".html"), window.BoardReport());
                        }
                        if (e.Args[0] == "--capture-duration")
                        {
                            window.PrepareLibraryCapture();
                            var model = (ViewModels.MainViewModel)window.DataContext;
                            model.Inspector.UnitIndex = (int)Simulador.Model.DurationUnit.Minutes + 1;
                            model.Inspector.Service.First = "300";
                            model.ClockAsDuration = true;
                            model.ApplyCommand.Execute(null);
                        }
                        if (e.Args[0] == "--capture-3d") await window.Prepare3DCaptureAsync();
                        if (e.Args[0] == "--capture-3d-large") await window.PrepareLarge3DCaptureAsync();
                        if (e.Args[0] == "--capture-measures") await window.PrepareMeasuresCaptureAsync();
                        if (e.Args[0] == "--capture-measure-results") await window.PrepareMeasureResultsCaptureAsync();
                        if (e.Args[0] == "--capture-optimizer") await window.PrepareOptimizerCaptureAsync();
                        var dialog = e.Args[0] == "--capture-fit" ? await window.PrepareFitCaptureAsync() : null;
                        if (e.Args[0] == "--capture-floating-properties")
                        {
                            window.PrepareLibraryCapture();
                            window.FloatProperties.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                            await window.Dispatcher.InvokeAsync(() => window.OwnedWindows.Cast<Window>().Single().UpdateLayout(),
                                System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                        }
                        window.UpdateLayout();
                        FrameworkElement? preferences = null;
                        if (e.Args[0] is "--capture-dark" or "--capture-dark-compact" or "--capture-preferences")
                        {
                            var settings = new Services.PersonalSettings(e.Args[0] == "--capture-preferences" ? "Light" : "Dark");
                            window.ApplyAppearance(settings);
                            window.ResetWorkspace();
                            ((ViewModels.MainViewModel)window.DataContext).SelectNode("maquina");
                            window.UpdateLayout();
                            window.Surface.FitToContent();
                            if (e.Args[0] == "--capture-preferences")
                            {
                                var view = (ViewModels.MainViewModel)window.DataContext;
                                var editor = new PreferencesWindow(settings, view.SpeedOptions) { Owner = window };
                                editor.Show();
                                preferences = (FrameworkElement)editor.Content;
                            }
                            await window.Dispatcher.InvokeAsync(window.UpdateLayout, DispatcherPriority.ApplicationIdle);
                        }
                        var visual = e.Args[0] == "--capture-floating-properties" ? (FrameworkElement)window.OwnedWindows.Cast<Window>().Single().Content
                            : e.Args[0] == "--capture-catalog" ? Controls.PlantObjectPalette.CatalogSheet()
                            : preferences ?? dialog ?? (FrameworkElement)window.Content;
                        var bitmap = new RenderTargetBitmap((int)visual.ActualWidth, (int)visual.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                        bitmap.Render(visual);
                        var encoder = new PngBitmapEncoder();
                        encoder.Frames.Add(BitmapFrame.Create(bitmap));
                        using (var stream = File.Create(Path.GetFullPath(capture))) encoder.Save(stream);
                        window.Close();
                    }
                    catch (Exception error) { File.WriteAllText("artifacts/desktop-capture-error.txt", error.ToString()); Shutdown(1); }
                }, DispatcherPriority.ApplicationIdle);
        }
        catch (Exception error)
        {
            Directory.CreateDirectory("artifacts");
            File.WriteAllText("artifacts/desktop-startup-error.txt", error.ToString());
            Shutdown(1);
        }
    }
}
