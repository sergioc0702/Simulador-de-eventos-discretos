using System.IO;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed partial class WorkspaceLayoutTests
{
    [Fact]
    public Task PersonalSettingsKeepProductionIdentical() => OnDesktop(() =>
    {
        double[]? baseline = null;
        foreach (var theme in new[] { "Light", "Dark", "System" })
        {
            var window = new MainWindow(TestServices.Projects(), new Dialogs()) { CaptureMode = true,
                Left = -10000, Top = -10000, ShowInTaskbar = false };
            try
            {
                window.Show();
                window.ApplyAppearance(new(theme));
                var view = (MainViewModel)window.DataContext;
                var run = view.RunForCaptureAsync();
                var elapsed = System.Diagnostics.Stopwatch.StartNew();
                while (!run.IsCompleted && elapsed.Elapsed < TimeSpan.FromSeconds(10)) Flush();
                Assert.True(run.IsCompletedSuccessfully, view.Status);
                view.DashboardExpanded = true;
                view.CreateBoard("Producción", "Producción");
                var samples = view.CardValues.Single(c => c.Card.Metric == "Rate").Samples;
                Assert.Equal(360, samples.Average(), 6);
                baseline ??= samples;
                Assert.Equal(baseline, samples);
            }
            finally { window.ApplyAppearance(new()); window.Close(); }
        }
    });

    [Fact]
    public void PersonalSettingsRecoverWithoutChangingLayout()
    {
        var path = Path.GetTempFileName();
        try
        {
            var settings = new PersonalSettings("Dark", 15, false, false, "5×", true);
            Assert.True(settings.Save(path));
            Assert.Equal(settings, PersonalSettings.Load(path));
            File.WriteAllText(path, """{"Theme":"Other","TextSize":999}""");
            Assert.Equal(new PersonalSettings(), PersonalSettings.Load(path));
            File.WriteAllText(path, "{");
            Assert.Equal(new PersonalSettings(), PersonalSettings.Load(path));
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData(1000, 620)]
    [InlineData(1360, 820)]
    public Task PersonalSettingsPreserveProject(int width, int height) => OnDesktop(() =>
    {
        var window = new MainWindow(TestServices.Projects(), new Dialogs()) { CaptureMode = true,
            Width = width, Height = height, Left = -10000, Top = -10000, ShowInTaskbar = false };
        try
        {
            window.Show();
            var view = (MainViewModel)window.DataContext;
            var project = view.Project;
            var settings = new PersonalSettings("Dark", 15, false, false, "5×", true);
            window.ApplyAppearance(settings);
            window.UpdateLayout();
            Assert.False(window.Surface.ShowGrid);
            Assert.Equal(15, window.FontSize);
            Assert.Same(project, view.Project);
            Assert.NotEqual("5×", view.Speed.Label);
            var dialog = new PreferencesWindow(settings, view.SpeedOptions) { Owner = window };
            dialog.Show();
            Assert.Equal(settings, dialog.Selection);
            foreach (var (index, control) in new[] { (1, dialog.GridLines as System.Windows.FrameworkElement), (2, dialog.Speed), (3, dialog.Surround), (0, dialog.Sizes) })
            {
                dialog.Sections.SelectedIndex = index;
                Flush();
                Assert.True(control.IsVisible);
            }
            dialog.Reset();
            Assert.Equal(new PersonalSettings(), dialog.Selection);
            Assert.False(window.Surface.ShowGrid);
            dialog.Close();
        }
        finally { window.ApplyAppearance(new()); window.Close(); }
    });
}
