using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;

namespace Simulador.Desktop;

public partial class PreferencesWindow : Window
{
    private static readonly string[] Themes = ["Light", "Dark", "System"];

    internal PreferencesWindow(PersonalSettings settings, IReadOnlyList<SpeedOption> speeds)
    {
        InitializeComponent();
        Speed.ItemsSource = speeds;
        foreach (var name in new[] { "Claro", "Oscuro", "Sistema" })
        {
            var panel = new StackPanel();
            panel.Children.Add(Preview(name));
            panel.Children.Add(new TextBlock { Text = name, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 2) });
            var choice = new RadioButton { Content = panel, Style = (Style)FindResource("Choice") };
            System.Windows.Automation.AutomationProperties.SetName(choice, name);
            Choices.Children.Add(choice);
        }
        Set(settings);
    }

    private static Grid Preview(string name)
    {
        var light = Color.FromRgb(236, 242, 247);
        var dark = Color.FromRgb(26, 43, 54);
        var split = new LinearGradientBrush(light, dark, 45);
        split.GradientStops[0].Offset = split.GradientStops[1].Offset = .5;
        var grid = new Grid { Height = 84, Background = name == "Sistema" ? split :
            new SolidColorBrush(name == "Claro" ? light : dark) };
        grid.Children.Add(new Border { Height = 14, Background = new SolidColorBrush(Color.FromRgb(0, 52, 67)), VerticalAlignment = VerticalAlignment.Top });
        grid.Children.Add(new Border { Width = 26, Background = Brushes.SlateGray, Opacity = .27, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) });
        grid.Children.Add(new TextBlock { Text = "□──□──□", Foreground = name == "Oscuro" ? Brushes.Turquoise : Brushes.Teal,
            FontSize = 17, Margin = new Thickness(9, 14, 0, 0), VerticalAlignment = VerticalAlignment.Center });
        return grid;
    }

    private void Set(PersonalSettings settings)
    {
        ((RadioButton)Choices.Children[Array.IndexOf(Themes, settings.Theme)]).IsChecked = true;
        Sizes.SelectedIndex = settings.TextSize - 13;
        GridLines.IsChecked = settings.Grid;
        Remember.IsChecked = settings.RememberLayout;
        Surround.IsChecked = settings.DarkSurround;
        Speed.SelectedItem = Speed.Items.Cast<SpeedOption>().FirstOrDefault(item => item.Label == settings.Speed)
            ?? Speed.Items.Cast<SpeedOption>().First(item => item.Label == "Máxima");
    }

    internal PersonalSettings Selection => new(Themes[Choices.Children.IndexOf(Choices.Children.Cast<RadioButton>().Single(c => c.IsChecked == true))],
        Sizes.SelectedIndex + 13, Remember.IsChecked == true, GridLines.IsChecked == true, ((SpeedOption)Speed.SelectedItem).Label, Surround.IsChecked == true);

    internal void Reset() => Set(new());
    private void Restore(object sender, RoutedEventArgs e) => Reset();
    private void Accept(object sender, RoutedEventArgs e) => DialogResult = true;
}
