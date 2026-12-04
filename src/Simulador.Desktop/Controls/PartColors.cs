using System.Windows.Media;
using Simulador.Model;

namespace Simulador.Desktop.Controls;

/// <summary>The brush of each product type that has a colour in the catalog; the others keep the usual part colour.</summary>
public static class PartColors
{
    public static IReadOnlyDictionary<int, Brush> From(IEnumerable<EntityTypeDefinition> types)
    {
        var brushes = new Dictionary<int, Brush>();
        foreach (var type in types)
        {
            if (type.Color is null) continue;
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(type.Color));
            brush.Freeze();
            brushes[type.Type] = brush;
        }
        return brushes;
    }
}
