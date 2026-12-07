using System.Collections.Immutable;

namespace Simulador.Application;

public sealed class PlanBackground
{
    public const int MaxBytes = 8 * 1024 * 1024;
    public const long MaxPixels = 16_000_000;

    public PlanBackground(byte[] bytes, int pixelWidth, int pixelHeight, double metresPerPixel)
        : this(ImmutableArray.CreateRange(bytes), pixelWidth, pixelHeight, metresPerPixel)
    {
    }

    private PlanBackground(ImmutableArray<byte> bytes, int pixelWidth, int pixelHeight, double metresPerPixel)
    {
        if (bytes.Length is 0 or > MaxBytes || pixelWidth <= 0 || pixelHeight <= 0 || (long)pixelWidth * pixelHeight > MaxPixels)
            throw new ArgumentException("Usa una imagen de hasta 8 MB y 16 megapíxeles.");
        if (!double.IsFinite(metresPerPixel) || metresPerPixel <= 0 ||
            Math.Max(pixelWidth, pixelHeight) * metresPerPixel > NodePosition.MaxCoordinate)
            throw new ArgumentException("Indica una escala positiva que mantenga el plano dentro de los límites de la planta.");

        Bytes = bytes;
        PixelWidth = pixelWidth;
        PixelHeight = pixelHeight;
        MetresPerPixel = metresPerPixel;
    }

    public ImmutableArray<byte> Bytes { get; }
    public int PixelWidth { get; }
    public int PixelHeight { get; }
    public double MetresPerPixel { get; }
    public double WidthMetres => PixelWidth * MetresPerPixel;
    public double HeightMetres => PixelHeight * MetresPerPixel;

    public bool Contains(NodePosition point) =>
        point.X >= 0 && point.Y >= 0 && point.X <= WidthMetres && point.Y <= HeightMetres;

    public PlanBackground Calibrate(NodePosition first, NodePosition second, double metres)
    {
        if (!Contains(first) || !Contains(second))
            throw new ArgumentException("Marca los dos puntos dentro de la imagen.");
        var currentDistance = PlantPlan.Distance(first, second);
        if (currentDistance / MetresPerPixel < 1 || !double.IsFinite(metres) || metres <= 0)
            throw new ArgumentException("Marca dos puntos distintos e indica una distancia positiva en metros.");
        return new(Bytes, PixelWidth, PixelHeight, MetresPerPixel * metres / currentDistance);
    }
}

public readonly record struct PlanWall(NodePosition Start, NodePosition End);
public readonly record struct PlanLabel(NodePosition Position, string Text);
public readonly record struct SavedPlanView(string Name, NodePosition Center, double Zoom)
{
    public const double MinZoom = .05;
    public const double MaxZoom = 8;
}

public sealed class PlantPlan
{
    public PlantPlan(PlanBackground? background = null, IEnumerable<PlanWall>? walls = null,
        IEnumerable<PlanLabel>? labels = null, IEnumerable<SavedPlanView>? views = null)
    {
        Background = background;
        Walls = [.. walls ?? []];
        Labels = [.. labels ?? []];
        Views = [.. views ?? []];
        foreach (var wall in Walls)
        {
            wall.Start.Validate();
            wall.End.Validate();
            if (wall.Start == wall.End) throw new ArgumentException("Marca un inicio y un final distintos para el muro.");
        }
        foreach (var label in Labels)
        {
            label.Position.Validate();
            if (string.IsNullOrWhiteSpace(label.Text) || label.Text.Length > 120)
                throw new ArgumentException("Escribe un texto de 1 a 120 caracteres.");
        }
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var view in Views)
        {
            if (string.IsNullOrWhiteSpace(view.Name) || view.Name.Length > 60 || !names.Add(view.Name))
                throw new ArgumentException("Usa un nombre distinto de 1 a 60 caracteres para cada vista.");
            if (!double.IsFinite(view.Center.X) || !double.IsFinite(view.Center.Y) ||
                !double.IsFinite(view.Zoom) || view.Zoom is < SavedPlanView.MinZoom or > SavedPlanView.MaxZoom)
                throw new ArgumentException("La vista tiene un centro o un zoom inválido. Guarda una vista nueva.");
        }
    }

    public PlanBackground? Background { get; }
    public ImmutableArray<PlanWall> Walls { get; }
    public ImmutableArray<PlanLabel> Labels { get; }
    public ImmutableArray<SavedPlanView> Views { get; }
    public bool HasContent => Background is not null || !Walls.IsEmpty || !Labels.IsEmpty || !Views.IsEmpty;

    public static double Distance(NodePosition first, NodePosition second) =>
        double.Hypot(second.X - first.X, second.Y - first.Y);
}
