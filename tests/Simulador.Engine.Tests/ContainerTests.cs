using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class ContainerTests
{
    [Fact]
    public void Partial_unpack_keeps_the_rest_inside_the_box()
    {
        var run = new NetworkRun(new NetworkDefinition(Supply("box", 2, 1), Supply("parts", 1, 2),
            Pack(RoutingDefinition.To("abrir")),
            new ProcessorNodeDefinition("abrir", new ProcessorDefinition(1)
            { Split = new SplitDefinition(1) { UnpackContainer = true, UnpackLimit = 1 } }, RoutingDefinition.To("fin")),
            new SinkNodeDefinition("fin")));
        run.RunUntil(10);
        Assert.Equal(2, run.GetNodeSnapshot("fin").ReceivedCount);
        Assert.Equal(3, run.CompletedCount);
    }

    [Fact]
    public void A_transported_container_releases_the_original_parts_and_the_box()
    {
        var carry = new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("unpack")) { TransporterId = "walkers" };
        var route = new RoutingDefinition(RoutingRule.ByType, new RouteDefinition("boxes", Type: 2), new RouteDefinition("pieces"));
        var run = new NetworkRun(new NetworkDefinition(
            Supply("box", 2, 1), Supply("parts", 1, 2), Pack(carry),
            new OperatorPoolNodeDefinition("walkers", new OperatorPoolDefinition(1, 1)),
            new ProcessorNodeDefinition("unpack", new ProcessorDefinition(1) { Split = new SplitDefinition(1) { UnpackContainer = true } }, route),
            new SinkNodeDefinition("boxes"), new SinkNodeDefinition("pieces")), positions: new Dictionary<string, PlantPoint>
        {
            ["walkers"] = new(0, 0), ["pack"] = new(0, 0), ["unpack"] = new(3, 0)
        });

        run.RunUntil(3);
        Assert.Equal(3, run.WorkInProcess);
        Assert.Equal(0, run.GetNodeSnapshot("unpack").ReceivedCount);
        Assert.Equal(0, run.GetNodeSnapshot("pieces").ReceivedCount);
        run.RunUntil(8);
        Assert.Equal(3, run.CompletedCount);
        Assert.Equal(0, run.ConsumedCount);
        Assert.Equal(0, run.GeneratedCount);
        Assert.Equal(0, run.WorkInProcess);
        Assert.Equal(run.GetNodeSnapshot("box").LastDepartedEntityId, run.GetNodeSnapshot("boxes").LastReceivedEntityId);
        Assert.Equal(run.GetNodeSnapshot("parts").LastDepartedEntityId, run.GetNodeSnapshot("pieces").LastReceivedEntityId);
        Assert.Equal(2, run.GetNodeSnapshot("pieces").ReceivedCount);
    }

    [Fact]
    public void Shipping_a_loaded_box_finishes_each_original_piece()
    {
        var run = new NetworkRun(new NetworkDefinition(Supply("box", 2, 1), Supply("parts", 1, 2),
            Pack(RoutingDefinition.To("shipping")), new SinkNodeDefinition("shipping")));

        run.RunUntil(5);
        Assert.Equal(1, run.GetNodeSnapshot("shipping").ReceivedCount);
        Assert.Equal(3, run.CompletedCount);
        Assert.Equal(0, run.WorkInProcess);
    }

    [Fact]
    public void A_packing_recipe_requires_a_separate_box()
    {
        var pack = new ProcessorNodeDefinition("pack", new ProcessorDefinition(1)
            { Assembly = new AssemblyDefinition(2, new PartCount(1, 2)) { PackIntoContainer = true } }, RoutingDefinition.To("out"));
        Assert.Throws<ArgumentException>(() => new NetworkRun(new NetworkDefinition(pack, new SinkNodeDefinition("out"))));
    }

    private static ProcessorNodeDefinition Pack(RoutingDefinition route) => new("pack", new ProcessorDefinition(1)
    {
        Assembly = new AssemblyDefinition(2, new PartCount(2, 1), new PartCount(1, 2)) { PackIntoContainer = true }
    }, route);

    private static SourceNodeDefinition Supply(string id, int type, int count) => new(id,
        new SourceDefinition(0, 1, count) { Types = [new(type, 1)] }, RoutingDefinition.To("pack"));
}
