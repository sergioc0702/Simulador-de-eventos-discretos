using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class LogicValidationTests
{
    private static SourceNodeDefinition Source(string target = "bloque") => new("entrada", new SourceDefinition(0, 1, 5), RoutingDefinition.To(target));
    private static SinkNodeDefinition Sink() => new("salida");
    private static ResourceNodeDefinition Cards(int count = 2) => new("tarjetas", new ResourceDefinition(count));

    private static string Invalid(params FlowNodeDefinition[] nodes) =>
        Assert.Throws<ArgumentException>(() => new NetworkDefinition(nodes).Validate()).Message;

    private static void Valid(params FlowNodeDefinition[] nodes) => new NetworkDefinition(nodes).Validate();

    [Fact]
    public void Acquire_and_release_name_an_existing_resource()
    {
        Valid(Source(), new AcquireNodeDefinition("bloque", new AcquireDefinition("tarjetas", 2), RoutingDefinition.To("soltar")),
            new ReleaseNodeDefinition("soltar", new ReleaseDefinition("tarjetas"), RoutingDefinition.To("salida")), Cards(), Sink());
        Assert.Contains("'bloque'", Invalid(Source(), new AcquireNodeDefinition("bloque", new AcquireDefinition("palés"), RoutingDefinition.To("salida")), Sink()));
        Assert.Contains("'bloque'", Invalid(Source(), new ReleaseNodeDefinition("bloque", new ReleaseDefinition("salida"), RoutingDefinition.To("salida")), Sink()));
        Assert.Throws<ArgumentOutOfRangeException>(() => new NetworkDefinition(Source(),
            new AcquireNodeDefinition("bloque", new AcquireDefinition("tarjetas", 3), RoutingDefinition.To("salida")), Cards(), Sink()).Validate());
    }

    [Fact]
    public void Acquire_does_not_send_with_transporters()
    {
        var message = Invalid(Source(), new AcquireNodeDefinition("bloque", new AcquireDefinition("tarjetas"), new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("salida")) { TransporterId = "carros" }),
            new TransporterPoolNodeDefinition("carros", new TransporterPoolDefinition(1, 1)), Cards(), Sink());
        Assert.Contains("transporter", message);
    }

    [Fact]
    public void A_resource_neither_sends_nor_receives_parts()
    {
        Invalid(Source("salida"), new ResourceNodeDefinition("bloque", new ResourceDefinition(1)) with { Routing = RoutingDefinition.To("salida") }, Sink());
        Invalid(Source("tarjetas"), Cards(), Sink());
        Assert.Throws<ArgumentOutOfRangeException>(() => Valid(Source("salida"), Cards(0), Sink()));
    }

    [Fact]
    public void Wait_watches_an_element_that_holds_parts()
    {
        Valid(Source(), new WaitNodeDefinition("bloque", new WaitDefinition(WaitRule.UntilBelow, 2, "cola"), RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("salida")), Sink());
        Assert.Contains("'bloque'", Invalid(Source(), new WaitNodeDefinition("bloque", new WaitDefinition(WaitRule.UntilBelow, 2, "salida"), RoutingDefinition.To("salida")), Sink()));
        Assert.Contains("'bloque'", Invalid(Source(), new WaitNodeDefinition("bloque", new WaitDefinition(WaitRule.UntilBelow, 2, "nada"), RoutingDefinition.To("salida")), Sink()));
        Assert.Contains("'bloque'", Invalid(Source(), new WaitNodeDefinition("bloque", new WaitDefinition(WaitRule.UntilBelow, 2, "bloque"), RoutingDefinition.To("salida")), Sink()));
        Assert.Throws<ArgumentOutOfRangeException>(() => Valid(Source(), new WaitNodeDefinition("bloque", new WaitDefinition(WaitRule.Batch, 0), RoutingDefinition.To("salida")), Sink()));
        Assert.Throws<ArgumentException>(() => Valid(Source(), new WaitNodeDefinition("bloque", new WaitDefinition(WaitRule.Batch, 4, Capacity: 3), RoutingDefinition.To("salida")), Sink()));
    }

    [Fact]
    public void Synchronize_needs_two_inputs_and_a_given_attribute()
    {
        SourceNodeDefinition Second(string? attribute = null) => new("segunda", new SourceDefinition(0, 1, 5)
        { Attributes = attribute is null ? null : [new AttributeAssignment(attribute, 1)] }, RoutingDefinition.To("bloque"));
        Valid(Source(), Second("orden"), new SynchronizeNodeDefinition("bloque", new SynchronizeDefinition("orden"), RoutingDefinition.To("salida")), Sink());
        Assert.Contains("two", Invalid(Source(), new SynchronizeNodeDefinition("bloque", new SynchronizeDefinition(), RoutingDefinition.To("salida")), Sink()));
        Assert.Contains("'orden'", Invalid(Source(), Second(), new SynchronizeNodeDefinition("bloque", new SynchronizeDefinition("orden"), RoutingDefinition.To("salida")), Sink()));
    }

    [Fact]
    public void Attributes_set_by_an_assign_block_count_as_given()
    {
        var assign = new AssignNodeDefinition("bloque", new AssignDefinition { Changes = [new AttributeChange("peso", ChangeOperation.Set, 3)] }, RoutingDefinition.To("maquina"));
        var machine = new ProcessorNodeDefinition("maquina", new ProcessorDefinition(2) { TimeAttribute = "peso" }, RoutingDefinition.To("salida"));
        var network = new NetworkDefinition(Source(), assign, machine, Sink());
        network.Validate();
        Assert.Equal(["peso"], network.AttributeNames);
        Assert.Contains("'largo'", Invalid(Source(), assign, machine with { Processor = machine.Processor with { TimeAttribute = "largo" } }, Sink()));
        Assert.Throws<ArgumentException>(() => Valid(Source(), new AssignNodeDefinition("bloque", new AssignDefinition { Changes = [new AttributeChange("1x", ChangeOperation.Add, 1)] },
            RoutingDefinition.To("salida")), Sink()));
    }

    [Fact]
    public void Logic_definitions_compare_by_value()
    {
        Assert.Equal(new AssignDefinition { Changes = [new AttributeChange("peso", ChangeOperation.Add, 1)], NewType = 2 },
            new AssignDefinition { Changes = [new AttributeChange("peso", ChangeOperation.Add, 1)], NewType = 2 });
        Assert.NotEqual(new AssignDefinition(), new AssignDefinition { NewType = 2 });
    }
}
