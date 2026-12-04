using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Simulador.Desktop.Rendering;

/// <summary>A material of an OBJ model: its colour and, when it has one, the image painted on it.</summary>
public sealed record ObjMaterial(string Name, Color Diffuse, string? Texture)
{
    public static ObjMaterial Default { get; } = new("", Color.FromRgb(204, 204, 204), null);
}

/// <summary>The triangles of one material, ready for a <see cref="MeshGeometry3D"/>. Empty normals or texture coordinates: the file had none.</summary>
public sealed record ObjMesh(ObjMaterial Material, IReadOnlyList<Point3D> Positions, IReadOnlyList<Vector3D> Normals,
    IReadOnlyList<Point> TextureCoordinates, IReadOnlyList<int> Indices);

public sealed record ObjModel(IReadOnlyList<ObjMesh> Meshes)
{
    public Rect3D Bounds { get; } = BoundsOf(Meshes);

    private static Rect3D BoundsOf(IReadOnlyList<ObjMesh> meshes)
    {
        var bounds = Rect3D.Empty;
        foreach (var mesh in meshes)
            foreach (var point in mesh.Positions) bounds.Union(point);
        return bounds;
    }
}

public sealed class ObjFormatException(int line, string reason) : Exception($"Línea {line}: {reason}")
{
    public int Line { get; } = line;
}

/// <summary>
/// Reads Wavefront OBJ models with their MTL materials: points, texture coordinates, normals and faces
/// (polygons become triangles), the diffuse colour and its image. Groups, smoothing and other statements are ignored.
/// </summary>
public static class ObjReader
{
    /// <summary>A model file; its material libraries and their images are looked up beside the files that name them.</summary>
    public static ObjModel Load(string path)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(path)) ?? "";
        using var reader = new StreamReader(path);
        return Read(reader, name => File.Exists(Path.Combine(folder, name)) ? new StreamReader(Path.Combine(folder, name)) : null,
            texture => Path.GetFullPath(Path.Combine(folder, texture)));
    }

    public static ObjModel Read(TextReader obj, Func<string, TextReader?>? openMaterials = null, Func<string, string>? resolveTexture = null)
    {
        var positions = new List<Point3D>();
        var textures = new List<Point>();
        var normals = new List<Vector3D>();
        var materials = new Dictionary<string, ObjMaterial>(StringComparer.Ordinal);
        var meshes = new Dictionary<string, MeshBuilder>(StringComparer.Ordinal);
        var current = ObjMaterial.Default;
        var number = 0;
        while (obj.ReadLine() is { } text)
        {
            number++;
            var line = text.Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            switch (parts[0])
            {
                case "v":
                    if (parts.Length < 4) throw new ObjFormatException(number, "un vértice necesita x, y y z.");
                    positions.Add(new Point3D(Number(parts[1], number), Number(parts[2], number), Number(parts[3], number)));
                    break;
                case "vt":
                    if (parts.Length < 2) throw new ObjFormatException(number, "una coordenada de textura necesita u.");
                    textures.Add(new Point(Number(parts[1], number), 1 - (parts.Length > 2 ? Number(parts[2], number) : 0)));
                    break;
                case "vn":
                    if (parts.Length < 4) throw new ObjFormatException(number, "una normal necesita x, y y z.");
                    normals.Add(new Vector3D(Number(parts[1], number), Number(parts[2], number), Number(parts[3], number)));
                    break;
                case "f":
                    if (parts.Length < 4) throw new ObjFormatException(number, "una cara necesita al menos tres vértices.");
                    if (!meshes.TryGetValue(current.Name, out var mesh)) meshes[current.Name] = mesh = new MeshBuilder(current);
                    var corners = new int[parts.Length - 1];
                    for (var i = 1; i < parts.Length; i++)
                        corners[i - 1] = mesh.Corner(Corner(parts[i], number, positions, textures, normals), positions, textures, normals);
                    for (var i = 1; i + 1 < corners.Length; i++) mesh.Triangle(corners[0], corners[i], corners[i + 1]);
                    break;
                case "usemtl":
                    var name = parts.Length > 1 ? line[6..].Trim() : "";
                    current = materials.TryGetValue(name, out var known) ? known : ObjMaterial.Default with { Name = name };
                    break;
                case "mtllib":
                    using (var library = parts.Length > 1 ? openMaterials?.Invoke(line[6..].Trim()) : null)
                        if (library is not null)
                            foreach (var material in ReadMaterials(library, resolveTexture)) materials[material.Name] = material;
                    break;
            }
        }
        return new ObjModel(meshes.Values.Select(builder => builder.Build()).ToArray());
    }

    private static IEnumerable<ObjMaterial> ReadMaterials(TextReader mtl, Func<string, string>? resolveTexture)
    {
        ObjMaterial? material = null;
        while (mtl.ReadLine() is { } text)
        {
            var line = text.Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            switch (parts[0])
            {
                case "newmtl":
                    if (material is not null) yield return material;
                    material = ObjMaterial.Default with { Name = line[6..].Trim() };
                    break;
                case "Kd" when material is not null && parts.Length >= 4
                    && TryNumber(parts[1], out var r) && TryNumber(parts[2], out var g) && TryNumber(parts[3], out var b):
                    material = material with { Diffuse = Color.FromRgb(Channel(r), Channel(g), Channel(b)) };
                    break;
                case "map_Kd" when material is not null && parts.Length > 1:
                    // Options such as -s come before the file name; the name is what is left at the end.
                    var file = parts[1].StartsWith('-') ? parts[^1] : line[6..].Trim();
                    material = material with { Texture = resolveTexture?.Invoke(file) ?? file };
                    break;
            }
        }
        if (material is not null) yield return material;
    }

    private static (int Position, int Texture, int Normal) Corner(string token, int line, List<Point3D> positions, List<Point> textures, List<Vector3D> normals)
    {
        var pieces = token.Split('/');
        var position = Index(pieces[0], positions.Count, line);
        var texture = pieces.Length > 1 && pieces[1].Length > 0 ? Index(pieces[1], textures.Count, line) : -1;
        var normal = pieces.Length > 2 && pieces[2].Length > 0 ? Index(pieces[2], normals.Count, line) : -1;
        return (position, texture, normal);
    }

    /// <summary>1 is the first element read so far, -1 the last one.</summary>
    private static int Index(string text, int count, int line)
    {
        if (!int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var index))
            throw new ObjFormatException(line, $"«{text}» no es un número de vértice.");
        var resolved = index > 0 ? index - 1 : count + index;
        if (index == 0 || resolved < 0 || resolved >= count)
            throw new ObjFormatException(line, $"el vértice {text} no existe (hay {count}).");
        return resolved;
    }

    private static double Number(string text, int line) =>
        TryNumber(text, out var value) ? value : throw new ObjFormatException(line, $"«{text}» no es un número.");

    private static bool TryNumber(string text, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value);

    private static byte Channel(double value) => (byte)Math.Round(Math.Clamp(value, 0, 1) * 255);

    private sealed class MeshBuilder(ObjMaterial material)
    {
        private readonly Dictionary<(int, int, int), int> _corners = [];
        private readonly List<Point3D> _positions = [];
        private readonly List<Vector3D> _normals = [];
        private readonly List<Point> _textures = [];
        private readonly List<int> _indices = [];
        private bool _missingNormal, _missingTexture;

        public int Corner((int Position, int Texture, int Normal) corner, List<Point3D> positions, List<Point> textures, List<Vector3D> normals)
        {
            if (_corners.TryGetValue(corner, out var index)) return index;
            index = _positions.Count;
            _corners[corner] = index;
            _positions.Add(positions[corner.Position]);
            if (corner.Normal >= 0) _normals.Add(normals[corner.Normal]); else { _normals.Add(default); _missingNormal = true; }
            if (corner.Texture >= 0) _textures.Add(textures[corner.Texture]); else { _textures.Add(default); _missingTexture = true; }
            return index;
        }

        public void Triangle(int a, int b, int c) => _indices.AddRange([a, b, c]);

        public ObjMesh Build() => new(material, _positions.ToArray(), _missingNormal ? [] : _normals.ToArray(),
            _missingTexture ? [] : _textures.ToArray(), _indices.ToArray());
    }
}
