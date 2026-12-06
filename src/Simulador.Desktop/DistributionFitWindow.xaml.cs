using System.Windows;
using Simulador.Desktop.ViewModels;

namespace Simulador.Desktop;

/// <summary>Fits distributions to pasted times and hands the chosen one to the editor that opened it.</summary>
public partial class DistributionFitWindow : Window
{
    private readonly DistributionFitViewModel _viewModel;

    public DistributionFitWindow(DistributionFitViewModel viewModel)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        DataContext = viewModel;
        InitializeComponent();
        // Wide enough for the whole table, but never past the screen.
        Width = Math.Max(MinWidth, Math.Min(Width, SystemParameters.WorkArea.Width - 40));
        Height = Math.Max(MinHeight, Math.Min(Height, SystemParameters.WorkArea.Height - 40));
        Loaded += (_, _) => DataBox.Focus();
    }

    private void UseClick(object sender, RoutedEventArgs e)
    {
        if (_viewModel.Use()) Close();
    }
}
