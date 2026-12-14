using System.Reflection;
using System.Windows;

namespace Simulador.Desktop;

public partial class BrandWindow : Window
{
    public BrandWindow(bool startup = false)
    {
        InitializeComponent();
        var version = typeof(BrandWindow).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
        VersionLabel.Text = version?.InformationalVersion.Split('+')[0];
        Artwork.Visibility = startup ? Visibility.Visible : Visibility.Collapsed;
        AboutPanel.Visibility = startup ? Visibility.Collapsed : Visibility.Visible;
        if (!startup) return;
        WindowStyle = WindowStyle.None;
        ShowActivated = false;
        Title = "SIMETRA Education";
        Edition.Text = "Iniciando SIMETRA Education…";
    }
}
