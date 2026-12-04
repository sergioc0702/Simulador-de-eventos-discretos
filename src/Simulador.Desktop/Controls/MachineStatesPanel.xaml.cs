using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Controls;
using Simulador.Application.Analysis;

namespace Simulador.Desktop.Controls;

public partial class MachineStatesPanel : UserControl
{
    public static readonly DependencyProperty RowsProperty = DependencyProperty.Register(nameof(Rows),
        typeof(IReadOnlyList<MachineStateRow>), typeof(MachineStatesPanel));

    public MachineStatesPanel()
    {
        InitializeComponent();
        Language = XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag);
    }

    public IReadOnlyList<MachineStateRow>? Rows
    {
        get => (IReadOnlyList<MachineStateRow>?)GetValue(RowsProperty);
        set => SetValue(RowsProperty, value);
    }

    public IReadOnlyList<MachineStateKey> Legend => MachineStates.Keys;
}
