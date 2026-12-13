using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Model;

namespace Simulador.Desktop.Controls;

public partial class ConveyorPointsWindow : Window
{
    private readonly ObservableCollection<PointDraft> drafts;
    private readonly double length;

    private readonly DurationUnit _unit;
    internal ConveyorPointsWindow(double length, IReadOnlyList<ConveyorCheckpoint> points, DurationUnit unit = DurationUnit.Seconds)
    {
        InitializeComponent();
        _unit = unit;
        Points.Columns[2].Header = $"Espera ({unit.Symbol()})";
        this.length = length;
        LengthHint.Text = $"Mide desde la entrada y usa una distancia mayor que 0 y menor que {length:G} m. Con espera cero, el punto solo detecta el paso.";
        drafts = new(points.Select(point => new PointDraft
        {
            Name = point.Name,
            Position = point.Position.ToString("R", CultureInfo.CurrentCulture),
            Dwell = (point.Dwell / unit.Scale()).ToString("R", CultureInfo.CurrentCulture)
        }));
        Points.ItemsSource = drafts;
    }

    internal IReadOnlyList<ConveyorCheckpoint> Checkpoints { get; private set; } = [];

    private void Add(object sender, RoutedEventArgs e)
    {
        ErrorMessage.Text = "";
        var row = new PointDraft();
        drafts.Add(row);
        DraftTable.EditCell(Points, row, 0);
    }

    private void Remove(object sender, RoutedEventArgs e)
    {
        if (Points.SelectedItem is PointDraft row)
        {
            Points.CancelEdit(DataGridEditingUnit.Cell);
            Points.CancelEdit(DataGridEditingUnit.Row);
            drafts.Remove(row);
            ErrorMessage.Text = "";
            if (drafts.Count == 0) AddButton.Focus();
        }
    }

    private void Apply(object sender, RoutedEventArgs e)
    {
        if (!Points.CommitEdit(DataGridEditingUnit.Cell, true) || !Points.CommitEdit(DataGridEditingUnit.Row, true))
        {
            ErrorMessage.Text = "Corrige la celda en edición y vuelve a aceptar los puntos.";
            return;
        }
        try
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var positions = new HashSet<double>();
            var belt = new ConveyorDefinition(length, 1, 1)
            {
                Checkpoints = [.. drafts.Select(row => new ConveyorCheckpoint(DraftTable.ReadName(Points, row, row.Name, names),
                    DraftTable.ReadCell(Points, row, 1, () => ReadPosition(row.Position, positions)),
                    DraftTable.ReadCell(Points, row, 2, () => EditorNumber.DurationIn(row.Dwell, "Espera", _unit))))]
            };
            belt.ValidateCheckpoints();
            Checkpoints = belt.Checkpoints;
            DialogResult = true;
        }
        catch (ArgumentException error) { ErrorMessage.Text = error.Message; }
    }

    private double ReadPosition(string text, HashSet<double> positions)
    {
        var value = EditorNumber.Real(text, "Distancia del punto");
        if (value <= 0 || value >= length)
            throw new ArgumentException($"Escribe una distancia mayor que 0 y menor que {length:G} m.");
        if (!positions.Add(value))
            throw new ArgumentException($"Ya hay un punto a {value:G} m. Escribe otra distancia.");
        return value;
    }

    private void ClearError(object sender, DataGridCellEditEndingEventArgs e) => ErrorMessage.Text = "";

    private sealed class PointDraft
    {
        public string Name { get; set; } = "";
        public string Position { get; set; } = "";
        public string Dwell { get; set; } = "0";
    }
}
