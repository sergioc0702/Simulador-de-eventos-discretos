using System.Windows.Controls;
using Simulador.Desktop.ViewModels;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed partial class WorkspaceLayoutTests
{
    [Fact]
    public Task SimetraIdentityKeepsTheProjectNameAndLoadsTheBrand() => OnDesktop(() =>
    {
        var window = new MainWindow(TestServices.Projects(), new Dialogs()) { CaptureMode = true };
        try
        {
            var vm = (MainViewModel)window.DataContext;
            Assert.Equal($"{vm.Project.Name} — SIMETRA Education", vm.Title);
            Assert.NotNull(window.Icon);
            foreach (var startup in new[] { true, false })
            {
                var brand = new BrandWindow(startup);
                Assert.Equal(startup, brand.Artwork.Visibility == System.Windows.Visibility.Visible);
                Assert.Equal(!startup, brand.AboutPanel.Visibility == System.Windows.Visibility.Visible);
                Assert.False(string.IsNullOrEmpty(brand.VersionLabel.Text));
                brand.Close();
            }
            Assert.NotNull(Assert.IsType<Image>(window.ProjectHeader.FindName("BrandLogo")).Source);
        }
        finally { window.Close(); }
    });
}
