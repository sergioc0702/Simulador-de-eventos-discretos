using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace Simulador.Desktop.Rendering;

/// <summary>What a model can stand for in the 3D view.</summary>
public enum ModelSlot { Source, Queue, Machine, Sink, Conveyor, Vehicle, Assembly, Split, Pack, Unpack, Parallel, Batch, Inspection, Sorting, Stages, Crane, Press, Parcel, Robot, Elevator }

/// <summary>
/// A model file for a slot. <paramref name="Turn"/>: degrees it is turned (anticlockwise seen from above) so
/// that its length runs along the plan's x axis. <paramref name="Repeat"/>: a stretch repeated along a belt.
/// </summary>
public sealed record ModelEntry(string File, double Turn = 0, bool Repeat = false);

/// <summary>
/// A loaded model ready to place: its pieces stand on the floor centred on the origin, already turned.
/// <see cref="Width"/> runs along x, <see cref="Depth"/> along the plan's y and <see cref="Height"/> up.
/// </summary>
public sealed record PlacedModel(IReadOnlyList<GeometryModel3D> Pieces, double Width, double Depth, double Height, bool Repeat);

/// <summary>
/// The OBJ models of the 3D view, read once and kept. A slot without a model, a missing file or one that
/// cannot be read gives null: the view draws the simple shape, and <see cref="Problems"/> says why.
/// </summary>
public sealed class ModelCatalog(string folder, IReadOnlyDictionary<ModelSlot, ModelEntry> entries)
{
    /// <summary>The models that come with the application, in the Models folder beside it. Credits in Models/CREDITOS.txt.</summary>
    public static IReadOnlyDictionary<ModelSlot, ModelEntry> Bundled { get; } = new Dictionary<ModelSlot, ModelEntry>
    {
        [ModelSlot.Crane] = new("crane.obj"),
        [ModelSlot.Press] = new("piston-square.obj"),
        [ModelSlot.Parcel] = new("box-small.obj"),
        [ModelSlot.Source] = new("hopper-square.obj"),
        [ModelSlot.Assembly] = new("robot-arm-a.obj"),
        [ModelSlot.Split] = new("robot-arm-b.obj"),
        [ModelSlot.Pack] = new("hopper-high-square.obj"),
        [ModelSlot.Unpack] = new("hopper-high-round.obj"),
        [ModelSlot.Parallel] = new("machine-window-bar.obj"),
        [ModelSlot.Batch] = new("machine-fortified.obj"),
        [ModelSlot.Inspection] = new("scanner-high.obj"),
        [ModelSlot.Sorting] = new("conveyor-stripe-junction-t.obj"),
        [ModelSlot.Stages] = new("machine-bed.obj"),
        [ModelSlot.Machine] = new("machine-window.obj"),
        [ModelSlot.Sink] = new("box-large.obj"),
        [ModelSlot.Conveyor] = new("conveyor-long-sides.obj", Repeat: true)
    };

    private static readonly Lazy<ModelCatalog> _default = new(() => new ModelCatalog(Path.Combine(AppContext.BaseDirectory, "Models"), Bundled));
    public static ModelCatalog Default => _default.Value;

    private readonly Dictionary<ModelSlot, PlacedModel?> _loaded = [];
    private readonly List<string> _problems = [];

    public IReadOnlyList<string> Problems => _problems;

    public PlacedModel? For(ModelSlot slot)
    {
        if (_loaded.TryGetValue(slot, out var known)) return known;
        PlacedModel? placed = null;
        if (entries.TryGetValue(slot, out var entry))
        {
            var path = Path.Combine(folder, entry.File);
            try
            {
                if (!File.Exists(path)) _problems.Add($"Falta el modelo {entry.File}; se dibuja la forma simple.");
                else placed = Place(ObjReader.Load(path), entry);
            }
            catch (Exception error) when (error is ObjFormatException or IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or InvalidOperationException)
            {
                _problems.Add($"No se pudo leer el modelo {entry.File} ({error.Message}); se dibuja la forma simple.");
            }
        }
        _loaded[slot] = placed;
        return placed;
    }

    private static PlacedModel? Place(ObjModel model, ModelEntry entry)
    {
        var turn = new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), entry.Turn));
        var bounds = Rect3D.Empty;
        foreach (var mesh in model.Meshes)
            foreach (var point in mesh.Positions) bounds.Union(turn.Transform(point));
        if (bounds.IsEmpty || bounds.SizeX <= 0 || bounds.SizeY <= 0 || bounds.SizeZ <= 0) return null;
        var normalise = new Transform3DGroup();
        normalise.Children.Add(turn);
        normalise.Children.Add(new TranslateTransform3D(-(bounds.X + bounds.SizeX / 2), -bounds.Y, -(bounds.Z + bounds.SizeZ / 2)));
        normalise.Freeze();
        var textures = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
        var pieces = new List<GeometryModel3D>();
        foreach (var mesh in model.Meshes)
        {
            var geometry = new MeshGeometry3D
            {
                Positions = new Point3DCollection(mesh.Positions),
                Normals = new Vector3DCollection(mesh.Normals),
                TextureCoordinates = new PointCollection(mesh.TextureCoordinates),
                TriangleIndices = new Int32Collection(mesh.Indices)
            };
            geometry.Freeze();
            var piece = new GeometryModel3D(geometry, MaterialOf(mesh, textures)) { Transform = normalise };
            piece.Freeze();
            pieces.Add(piece);
        }
        return new PlacedModel(pieces, bounds.SizeX, bounds.SizeZ, bounds.SizeY, entry.Repeat);
    }

    /// <summary>The material's image when it has one and it exists (palette images keep their sharp colours), else its colour.</summary>
    private static Material MaterialOf(ObjMesh mesh, Dictionary<string, Material> textures)
    {
        if (mesh.Material.Texture is { } file && mesh.TextureCoordinates.Count > 0 && File.Exists(file))
        {
            if (textures.TryGetValue(file, out var known)) return known;
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(file);
            image.EndInit();
            image.Freeze();
            // Absolute: the coordinates point into the image as they are, not stretched to each mesh's range.
            var brush = new ImageBrush(image) { ViewportUnits = BrushMappingMode.Absolute, Viewport = new System.Windows.Rect(0, 0, 1, 1), TileMode = TileMode.Tile };
            RenderOptions.SetBitmapScalingMode(brush, BitmapScalingMode.NearestNeighbor);
            brush.Freeze();
            var material = new DiffuseMaterial(brush);
            material.Freeze();
            return textures[file] = material;
        }
        var colour = new DiffuseMaterial(new SolidColorBrush(mesh.Material.Diffuse));
        colour.Freeze();
        return colour;
    }
}
