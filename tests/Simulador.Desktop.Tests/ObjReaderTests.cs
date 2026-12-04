using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Simulador.Desktop.Rendering;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class ObjReaderTests
{
    private const string Materials = """
        # colours
        newmtl metal
        Kd 0.5 0.5 0.5
        newmtl paint
        Kd 1 0 0.2
        map_Kd Textures/colormap.png
        """;

    private static ObjModel Read(string obj, string? mtl = Materials) =>
        ObjReader.Read(new StringReader(obj), name => name == "kit.mtl" && mtl is not null ? new StringReader(mtl) : null);

    [Fact]
    public void A_triangle_keeps_its_points_normals_and_flipped_texture_coordinates()
    {
        var model = Read("""
            mtllib kit.mtl
            v 0 0 0
            v 1 0 0
            v 0 1 0.5
            vt 0 0
            vt 1 0.25
            vn 0 0 1
            usemtl paint
            f 1/1/1 2/2/1 3/1/1
            """);
        var mesh = Assert.Single(model.Meshes);
        Assert.Equal(new ObjMaterial("paint", Color.FromRgb(255, 0, 51), "Textures/colormap.png"), mesh.Material);
        Assert.Equal([new Point3D(0, 0, 0), new Point3D(1, 0, 0), new Point3D(0, 1, 0.5)], mesh.Positions);
        Assert.Equal([new Vector3D(0, 0, 1), new Vector3D(0, 0, 1), new Vector3D(0, 0, 1)], mesh.Normals);
        // OBJ counts v from the bottom of the image, WPF from the top.
        Assert.Equal([new Point(0, 1), new Point(1, 0.75), new Point(0, 1)], mesh.TextureCoordinates);
        Assert.Equal([0, 1, 2], mesh.Indices);
        Assert.Equal(new Rect3D(0, 0, 0, 1, 1, 0.5), model.Bounds);
    }

    [Fact]
    public void Polygons_become_triangles_and_negative_indices_count_back()
    {
        var model = Read("""
            v 0 0 0
            v 2 0 0
            v 2 0 2
            v 0 0 2
            f -4 -3 -2 -1
            """, mtl: null);
        var mesh = Assert.Single(model.Meshes);
        Assert.Equal(ObjMaterial.Default, mesh.Material);
        Assert.Equal(4, mesh.Positions.Count);
        Assert.Equal([0, 1, 2, 0, 2, 3], mesh.Indices);
        // Without normals or texture coordinates in the file, WPF works them out.
        Assert.Empty(mesh.Normals);
        Assert.Empty(mesh.TextureCoordinates);
    }

    [Fact]
    public void Faces_are_grouped_by_material_and_shared_corners_are_reused()
    {
        var model = Read("""
            mtllib kit.mtl
            v 0 0 0
            v 1 0 0
            v 1 1 0
            v 0 1 0
            vn 0 0 1
            usemtl metal
            f 1 2 3
            usemtl paint
            f 1//1 3//1 4//1
            usemtl metal
            f 1 3 4
            """);
        Assert.Equal(["metal", "paint"], model.Meshes.Select(mesh => mesh.Material.Name));
        var metal = model.Meshes[0];
        Assert.Equal(4, metal.Positions.Count);
        Assert.Equal([0, 1, 2, 0, 2, 3], metal.Indices);
        Assert.Equal(Color.FromRgb(128, 128, 128), metal.Material.Diffuse);
    }

    [Theory]
    [InlineData("v 0 0\n", 1, "vértice")]
    [InlineData("v 0 0 0\nv 1 0 0\nv x 1 0\n", 3, "número")]
    [InlineData("v 0 0 0\nv 1 0 0\nf 1 2 3\n", 3, "no existe")]
    [InlineData("v 0 0 0\nv 1 0 0\nf 1 2\n", 3, "tres")]
    [InlineData("v 0 0 0\nv 1 0 0\nv 1 1 0\nf 1/7 2 3\n", 4, "no existe")]
    public void Errors_name_the_line(string obj, int line, string reason)
    {
        var error = Assert.Throws<ObjFormatException>(() => Read(obj, mtl: null));
        Assert.Equal(line, error.Line);
        Assert.Contains(reason, error.Message);
        Assert.StartsWith($"Línea {line}: ", error.Message);
    }

    [Fact]
    public void Loading_a_file_finds_its_materials_and_texture_beside_it()
    {
        var folder = Directory.CreateTempSubdirectory("obj-reader-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(folder, "kit.mtl"), Materials);
            File.WriteAllText(Path.Combine(folder, "box.obj"), "mtllib kit.mtl\nv 0 0 0\nv 1 0 0\nv 1 1 0\nvt 0 0\nusemtl paint\nf 1/1 2/1 3/1\n");
            var mesh = Assert.Single(ObjReader.Load(Path.Combine(folder, "box.obj")).Meshes);
            Assert.Equal(Path.Combine(folder, "Textures", "colormap.png"), mesh.Material.Texture);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
