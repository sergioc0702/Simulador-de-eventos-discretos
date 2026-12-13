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
