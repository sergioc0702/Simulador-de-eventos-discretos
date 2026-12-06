using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Simulador.Desktop.ViewModels;

namespace Simulador.Desktop.Controls;

public partial class CourseChartsPanel : UserControl
{
    public CourseChartsPanel() => InitializeComponent();
}

public sealed class CourseTableView : DataGrid
{
    public static readonly DependencyProperty TableProperty = DependencyProperty.Register(nameof(Table),
        typeof(CourseTable), typeof(CourseTableView), new PropertyMetadata(null,
            (target, _) => ((CourseTableView)target).ShowTable()));

    public CourseTable? Table { get => (CourseTable?)GetValue(TableProperty); set => SetValue(TableProperty, value); }

    private void ShowTable()
    {
        ItemsSource = null;
        Columns.Clear();
        if (Table is not { } table) return;
        for (var index = 0; index < table.Headers.Count; index++)
        {
            Columns.Add(new DataGridTextColumn
            {
                Header = table.Headers[index], Binding = new Binding($"[{index}]"),
                Width = new DataGridLength(index == 0 ? 1.2 : 1, DataGridLengthUnitType.Star), MinWidth = 90,
                CanUserSort = false
            });
        }
        ItemsSource = table.Rows;
    }
}
