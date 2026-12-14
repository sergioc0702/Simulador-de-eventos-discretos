using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Simulador.Application;
using Simulador.Desktop.Controls;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed partial class WorkspaceLayoutTests
{
    [Fact]
    public Task ViewportOnlyPicksGeometryOnExplicitRequest() => OnDesktop(() =>
    {
        var view = new PlantView3D();
        var viewport = Assert.Single(view.Children.OfType<System.Windows.Controls.Viewport3D>());
        Assert.False(viewport.IsHitTestVisible);
        Assert.NotNull(view.Background);
        var host = new Window { Content = view, ShowActivated = false, Left = -10000, Width = 800, Height = 480 };
        try
        {
            host.Show();
            ((System.Windows.Interop.HwndSource)PresentationSource.FromVisual(host)).CompositionTarget.RenderMode =
                System.Windows.Interop.RenderMode.SoftwareOnly;
            view.Visibility = Visibility.Collapsed;
            view.Visibility = Visibility.Visible;
            view.Project = TeachingPlant(10);
            view.FitToContent();
            Assert.Null(viewport.CacheMode);
            Assert.False(view.UsingOverview);
            view.Project = TeachingPlant(25);
            view.FitToContent();
            Assert.False(view.UsingOverview);
            Assert.NotNull(viewport.CacheMode);
            view.Project = TeachingPlant(100);
            view.FitToContent();
            view.Orbit(5, 0);
            Assert.True(view.UsingOverview);
            view.FitTo(new(1, 1, 5, 5));
            Assert.False(view.UsingOverview);
            Assert.Null(viewport.CacheMode);
            view.FitToContent();
            Assert.InRange(Assert.IsType<BitmapCache>(viewport.CacheMode).RenderAtScale, .5, .9);
            var frame = new System.Windows.Threading.DispatcherFrame();
            var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
            timer.Start();
            System.Windows.Threading.Dispatcher.PushFrame(frame);
            Assert.False(view.UsingOverview);
            Assert.Null(viewport.CacheMode);
            view.Orbit(5, 0);
            Assert.True(view.UsingOverview);
            view.Visibility = Visibility.Collapsed;
            Assert.Null(viewport.CacheMode);
        }
        finally { host.Close(); }
    });

    [Fact]
    public Task ReuseUnchangedPlanDrawingsUntilAppearanceChanges() => OnDesktop(() =>
    {
        var graph = new GraphSurface { Project = new SimulationProject("Planta", new NetworkDefinition(
            new SourceNodeDefinition("s", new(0, 1, 1), RoutingDefinition.To("out")),
            new SinkNodeDefinition("out")), new RunSettings()) };
        graph.Measure(new Size(800, 400));
        graph.Arrange(new Rect(0, 0, 800, 400));
        graph.FitToContent();
        int[] Render()
        {
            graph.InvalidateVisual();
            graph.UpdateLayout();
            var image = new RenderTargetBitmap(800, 400, 96, 96, PixelFormats.Pbgra32);
            image.Render(graph);
            var pixels = new int[800 * 400];
            image.CopyPixels(pixels, 3200, 0);
            return pixels;
        }
        var light = Render();
        var initial = graph.PlanDrawingCount;
        Assert.True(initial >= 2);
        Assert.True(light.SequenceEqual(Render()));
        Assert.Equal(initial, graph.PlanDrawingCount);
        var saved = graph.CapturePlanView("Vista");
        graph.RestorePlanView(saved with { Center = new(saved.Center.X + 1, saved.Center.Y) });
        Assert.False(light.SequenceEqual(Render()));
        Assert.Equal(initial, graph.PlanDrawingCount);
        graph.RestorePlanView(saved);
        Assert.True(light.SequenceEqual(Render()));
        graph.ShowGrid = false;
        Assert.False(light.SequenceEqual(Render()));
        graph.ShowGrid = true;
        Assert.True(light.SequenceEqual(Render()));
        graph.DarkCanvas = true;
        Assert.False(light.SequenceEqual(Render()));
        Assert.True(graph.PlanDrawingCount > initial);
    });

    [Theory]
    [InlineData(10)]
    [InlineData(100)]
    [InlineData(500)]
    [InlineData(1000)]
    public Task LargePlantBothViewsRenderAtSameSize(int size) => OnDesktop(() =>
    {
        var nodes = new List<FlowNodeDefinition>();
        var positions = new Dictionary<string, NodePosition>();
        for (int i = 0; i < size; i += 2)
        {
            nodes.Add(new SourceNodeDefinition($"s{i}", new(0, 10, 1), RoutingDefinition.To($"e{i}")));
            nodes.Add(new SinkNodeDefinition($"e{i}"));
            positions[$"s{i}"] = new(i % 40 * 5, i / 40 * 6);
            positions[$"e{i}"] = new(i % 40 * 5 + 5, i / 40 * 6);
        }
        var model = new SimulationProject("Planta", new NetworkDefinition([.. nodes]), new RunSettings(40), new(positions));
        var graph = new GraphSurface { Project = model };
        var scene = new PlantView3D { Project = model };
        foreach (var element in new FrameworkElement[] { graph, scene })
        {
            element.Measure(new Size(1000, 620));
            element.Arrange(new Rect(0, 0, 1000, 620));
            if (element == graph) graph.FitToContent();
            else
            {
                scene.FitToContent();
                scene.RebuildNow();
            }
            element.UpdateLayout();
            var image = new RenderTargetBitmap(1000, 620, 96, 96, PixelFormats.Pbgra32);
            image.Render(element);
            var pixels = new int[1000 * 620];
            image.CopyPixels(pixels, 4000, 0);
            Assert.True(pixels.Distinct().Take(10).Count() == 10, element.GetType().Name);
        }
        Assert.Same(graph.Project, scene.Project);
        Assert.Equal(size, model.Network.Nodes.Count);
    });
}
