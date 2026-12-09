using System.Windows.Controls;

namespace Simulador.Desktop.Controls;

public partial class ProjectSettingsPanel : UserControl
{
    public ProjectSettingsPanel()
    {
        InitializeComponent();
        SectionPicker.ItemsSource = SettingsTabs.Items.Cast<TabItem>().Select(tab => tab.Header).ToArray();
        SettingsTabs.SelectedIndex = 0;
    }
}
