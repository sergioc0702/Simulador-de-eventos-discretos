using System.Globalization;
using System.Windows.Data;

namespace Simulador.Desktop.Controls;

public sealed class PositiveIntegerHint : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        int.TryParse(value as string, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) && number > 0
            ? "" : "Escribe un entero mayor que cero.";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}
