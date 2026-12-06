using System.Globalization;
using System.Windows.Data;

namespace Simulador.Desktop.Controls;

/// <summary>Leaves room for the plant when the inspector opens a wider data tab.</summary>
public sealed class InspectorWidthLimit : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is double width && width > 0 ? Math.Max(330, Math.Floor(width * .46)) : double.PositiveInfinity;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
