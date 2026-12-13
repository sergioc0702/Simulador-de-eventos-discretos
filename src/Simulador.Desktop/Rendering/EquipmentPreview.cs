using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Model;

namespace Simulador.Desktop.Rendering;

internal static class EquipmentPreview
{
    private static readonly Dictionary<(FlowNodeKind, MachinePreset), BitmapSource> Cache = [];

    internal static Model3DGroup Lights()
    {
        var lights = new Model3DGroup();
        lights.Children.Add(new AmbientLight(Color.FromRgb(109, 120, 134)));
        lights.Children.Add(new DirectionalLight(Color.FromRgb(205, 199, 186), new Vector3D(.45, -1, -.65)));
        lights.Children.Add(new DirectionalLight(Color.FromRgb(115, 134, 151), new Vector3D(-.9, -.35, .45)));
        lights.Freeze();
        return lights;
    }

    // Called on the desktop dispatcher. Only frozen pixels survive the offscreen render.
    internal static BitmapSource Get(FlowNodeKind kind, MachinePreset preset)
    {
        if (Cache.TryGetValue((kind, preset), out var image)) return image;
        var editor = EditorDocument.New();
        editor.AddNode(kind, new NodePosition(10, 10), preset);
        var project = editor.Current;
        var builder = new SceneModelBuilder(ModelCatalog.Default);
        var model = new Model3DGroup();
        model.Children.Add(builder.Fixtures(project).Model);
        model.Children.Add(builder.Contents(PlantScene.Contents(project, null, null)).Model);
        var bounds = model.Bounds;
        var center = bounds.Location + new Vector3D(bounds.SizeX, bounds.SizeY, bounds.SizeZ) * .5;
        var look = new Vector3D(-.59, -.62, -1);
        look.Normalize();
        var right = Vector3D.CrossProduct(look, new Vector3D(0, 1, 0));
        right.Normalize();
        var up = Vector3D.CrossProduct(right, look);
        double Span(Vector3D v) => Math.Abs(v.X) * bounds.SizeX + Math.Abs(v.Y) * bounds.SizeY + Math.Abs(v.Z) * bounds.SizeZ;
        const int width = 240, height = 168;
        var scale = Math.Max(Span(right), Span(up) * width / height) * 1.06;
        var view = new Viewport3D { Camera = new OrthographicCamera(center - 30 * look, look, up, scale) };
        view.Children.Add(new ModelVisual3D { Content = Lights() });
        view.Children.Add(new ModelVisual3D { Content = model });
        view.Measure(new Size(width, height));
        view.Arrange(new Rect(0, 0, width, height));
        view.UpdateLayout();
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(view);
        bitmap.Freeze();
        return Cache[(kind, preset)] = bitmap;
    }
}
