using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class PlantGeometryTests
{
    private static readonly RoutingDefinition Out = RoutingDefinition.To("x");

    [Fact]
    public void Each_kind_has_its_real_footprint()
    {
        Assert.Equal((2d, 2d), PlantGeometry.Footprint(new SourceNodeDefinition("a", new SourceDefinition(0, 1, 1), Out)));
        Assert.Equal((3d, 1.5), PlantGeometry.Footprint(new QueueNodeDefinition("a", new QueueDefinition(), Out)));
        Assert.Equal((2.5, 2d), PlantGeometry.Footprint(new ProcessorNodeDefinition("a", new ProcessorDefinition(1), Out)));
        Assert.Equal((2d, 2d), PlantGeometry.Footprint(new SinkNodeDefinition("a")));
        Assert.Equal((3.5, 1.5), PlantGeometry.Footprint(new OperatorPoolNodeDefinition("a", new OperatorPoolDefinition(1))));
        Assert.Equal((8d, 1d), PlantGeometry.Footprint(new ConveyorNodeDefinition("a", new ConveyorDefinition(8, 1, 1), Out)));
        Assert.Equal((100d, 1d), PlantGeometry.Footprint(new ConveyorNodeDefinition("a", new ConveyorDefinition(100, 1, 1), Out)));
        Assert.Equal((0.5, 1d), PlantGeometry.Footprint(new ConveyorNodeDefinition("a", new ConveyorDefinition(0.5, 1, 0.5), Out)));
    }

    [Fact]
    public void Old_pixel_positions_become_centres_in_metres()
    {
        Assert.Equal(new NodePosition(3.8, 2.1), PlantGeometry.FromLegacyPixels(new NodePosition(0, 0)));
        Assert.Equal(new NodePosition(13.8, 9.3), PlantGeometry.FromLegacyPixels(new NodePosition(200, 144)));
    }

    [Fact]
    public void The_gap_is_the_free_distance_between_footprints()
    {
        var queue = new QueueNodeDefinition("cola", new QueueDefinition(), Out);
        var belt = new ConveyorNodeDefinition("cinta", new ConveyorDefinition(8, 1, 1), Out);
        // Queue spans x 3,5–6,5; the belt 10–18.
        Assert.Equal(3.5, PlantGeometry.Gap(queue, new(5, 4), belt, new(14, 4)), 12);
        Assert.Equal(3.5, PlantGeometry.Gap(belt, new(14, 4), queue, new(5, 4)), 12);
        // Diagonal: 3,5 m across and 2 m down between the closest corners (queue y 3,25–4,75; belt y 6,75–7,75).
        Assert.Equal(Math.Sqrt(3.5 * 3.5 + 2 * 2), PlantGeometry.Gap(queue, new(5, 4), belt, new(14, 7.25)), 12);
        Assert.Equal(0, PlantGeometry.Gap(queue, new(5, 4), belt, new(9, 4)), 12);
    }

    [Theory]
    [InlineData(3.24, 3)]
    [InlineData(3.26, 3.5)]
    [InlineData(-0.2, 0)]
    [InlineData(10, 10)]
    public void Positions_snap_to_half_metres(double value, double expected) => Assert.Equal(expected, PlantGeometry.Snap(value));
}
