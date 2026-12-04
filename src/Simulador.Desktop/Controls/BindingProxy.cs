using System.Windows;

namespace Simulador.Desktop.Controls;

/// <summary>
/// Carries the window's data context to places outside the visual tree, such as a DataGrid column
/// header: as a freezable resource it inherits the data context of the element that holds it.
/// </summary>
public sealed class BindingProxy : Freezable
{
    public static readonly DependencyProperty DataProperty = DependencyProperty.Register(nameof(Data), typeof(object), typeof(BindingProxy));

    public object? Data { get => GetValue(DataProperty); set => SetValue(DataProperty, value); }

    protected override Freezable CreateInstanceCore() => new BindingProxy();
}
