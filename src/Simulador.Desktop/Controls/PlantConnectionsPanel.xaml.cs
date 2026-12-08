using System.Windows;
using System.Windows.Controls;

namespace Simulador.Desktop.Controls;

public partial class PlantConnectionsPanel : UserControl
{
    internal sealed record Endpoint(string Label, string From, string To);

    public PlantConnectionsPanel() => InitializeComponent();

    internal event Action<Endpoint>? LinkRequested;

    internal void SetConnections(IEnumerable<Endpoint> incoming, IEnumerable<Endpoint> outgoing)
    {
        Incoming.ItemsSource = incoming.ToArray();
        Outgoing.ItemsSource = outgoing.ToArray();
    }

    private void Navigate(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: Endpoint link }) LinkRequested?.Invoke(link);
    }
}
