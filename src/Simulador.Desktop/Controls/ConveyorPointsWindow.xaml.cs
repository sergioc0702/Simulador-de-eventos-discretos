using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Simulador.Application.Editing;
using Simulador.Model;

namespace Simulador.Desktop.Controls;

public partial class ConveyorPointsWindow : Window
{
    private readonly ObservableCollection<PointDraft> drafts;
    private readonly double length;

    internal ConveyorPointsWindow(double length, IReadOnlyList<ConveyorCheckpoint> points)
    {
        InitializeComponent();
        this.length = length;
        drafts = new(points.Select(point => new PointDraft
        {
            Name = point.Name,
            Position = point.Position.ToString("R", CultureInfo.CurrentCulture),
            Dwell = point.Dwell.ToString("R", CultureInfo.CurrentCulture)
        }));
        Points.ItemsSource = drafts;
    }

    internal IReadOnlyList<ConveyorCheckpoint> Checkpoints { get; private set; } = [];

    private void Add(object sender, RoutedEventArgs e)
    {
        var row = new PointDraft();
        drafts.Add(row);
        Points.SelectedItem = row;
        Points.ScrollIntoView(row);
        Points.CurrentCell = new DataGridCellInfo(row, Points.Columns[0]);
        Points.Focus();
        Points.BeginEdit();
    }

    private void Remove(object sender, RoutedEventArgs e)
    {
        if (Points.SelectedItem is PointDraft row)
        {
            Points.CancelEdit(DataGridEditingUnit.Cell);
            Points.CancelEdit(DataGridEditingUnit.Row);
            drafts.Remove(row);
        }
    }

    private void Apply(object sender, RoutedEventArgs e)
    {
        if (!Points.CommitEdit(DataGridEditingUnit.Cell, true) || !Points.CommitEdit(DataGridEditingUnit.Row, true)) return;
        try
        {
            var belt = new ConveyorDefinition(length, 1, 1)
            {
                Checkpoints = [.. drafts.Select(row => new ConveyorCheckpoint(row.Name.Trim(),
                    EditorNumber.Real(row.Position, "Distancia del punto"), EditorNumber.Duration(row.Dwell, "Espera")))]
            };
            belt.ValidateCheckpoints();
            Checkpoints = belt.Checkpoints;
            DialogResult = true;
        }
        catch (ArgumentException error) { ErrorMessage.Text = error.Message; }
    }

    private sealed class PointDraft
    {
        public string Name { get; set; } = "";
        public string Position { get; set; } = "";
        public string Dwell { get; set; } = "0";
    }
}
