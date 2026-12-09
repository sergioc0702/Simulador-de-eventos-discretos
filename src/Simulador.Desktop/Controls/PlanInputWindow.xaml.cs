using System.Windows;
using System.Windows.Controls;

namespace Simulador.Desktop.Controls;

public partial class PlanInputWindow : Window
{
    private readonly Action<string> apply;

    internal PlanInputWindow(Window owner, string title, string label, int maxLength, Action<string> apply)
    {
        InitializeComponent();
        Owner = owner;
        Title = title;
        InputLabel.Content = label;
        Input.MaxLength = maxLength;
        this.apply = apply;
        Loaded += (_, _) => Input.Focus();
    }

    private void InputChanged(object sender, TextChangedEventArgs e)
    {
        ErrorText.Text = "";
        ApplyButton.IsEnabled = !string.IsNullOrWhiteSpace(Input.Text);
    }

    private void Apply(object sender, RoutedEventArgs e)
    {
        try
        {
            apply(Input.Text.Trim());
            DialogResult = true;
        }
        catch (ArgumentException error)
        {
            ErrorText.Text = error.Message;
            Input.Focus();
        }
    }
}
