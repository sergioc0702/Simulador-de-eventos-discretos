using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class AttributeTests
{
    private static RouteDefinition When(string target, string attribute, Comparison comparison, double value) =>
        new(target) { Condition = new AttributeCondition(attribute, comparison, value) };

    private static RoutingDefinition ByAttribute(params RouteDefinition[] routes) => new(RoutingRule.ByAttribute, routes);

    private static NodeSnapshot Sink(NetworkRun run, string id) => run.GetNodeSnapshot(id);

    [Fact]
    public void Each_part_draws_its_attributes_and_goes_by_the_first_condition_that_holds()
    {
        // Weight uniform 5–10 for every part, length 3 only for type 2. Heavier than 7.5 → «pesadas»;
        // length 3 → «largas»; the rest → «resto».
        var source = new SourceDefinition(0, 1, 1000)
        {
            Types = [new TypeShare(1, 1), new TypeShare(2, 1)],
            Attributes = [new AttributeAssignment("peso", new UniformDistribution(5, 10)), new AttributeAssignment("largo", 3) { Type = 2 }]
        };
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("fuente", source, ByAttribute(
                When("pesadas", "peso", Comparison.Greater, 7.5), When("largas", "largo", Comparison.Equal, 3), new RouteDefinition("resto"))),
            new SinkNodeDefinition("pesadas"), new SinkNodeDefinition("largas"), new SinkNodeDefinition("resto")));
        run.RunUntil(2000);
        var heavy = Sink(run, "pesadas").ReceivedCount;
        var longOnes = Sink(run, "largas").ReceivedCount;
        var rest = Sink(run, "resto").ReceivedCount;
        Assert.Equal(1000, heavy + longOnes + rest);
        Assert.InRange(heavy, 430, 570);
        // About half of the light ones are type 2, which go to «largas»; type 1 light ones go to «resto».
        Assert.InRange(longOnes, 180, 320);
        Assert.InRange(rest, 180, 320);

        // The same seed gives the same parts.
        var again = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("fuente", source, ByAttribute(
                When("pesadas", "peso", Comparison.Greater, 7.5), When("largas", "largo", Comparison.Equal, 3), new RouteDefinition("resto"))),
            new SinkNodeDefinition("pesadas"), new SinkNodeDefinition("largas"), new SinkNodeDefinition("resto")));
        again.RunUntil(2000);
        Assert.Equal(heavy, Sink(again, "pesadas").ReceivedCount);
    }

    [Theory]
    [InlineData(Comparison.Less, 5, false)]
    [InlineData(Comparison.LessOrEqual, 5, true)]
    [InlineData(Comparison.Greater, 4.5, true)]
    [InlineData(Comparison.GreaterOrEqual, 5.5, false)]
    [InlineData(Comparison.Equal, 5, true)]
    [InlineData(Comparison.NotEqual, 5, false)]
    public void Conditions_compare_the_value(Comparison comparison, double value, bool holds) =>
        Assert.Equal(holds, new AttributeCondition("peso", comparison, value).Holds(5));

    [Fact]
    public void A_part_without_a_matching_route_stops_the_run_and_an_unset_attribute_is_zero()
    {
        var source = new SourceDefinition(0, 1, 1) { Attributes = [new AttributeAssignment("peso", 3) { Type = 2 }] };
        // The part is type 1: it gets no weight, which is 0.
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("fuente", source, ByAttribute(When("cero", "peso", Comparison.Equal, 0), new RouteDefinition("otra"))),
            new SinkNodeDefinition("cero"), new SinkNodeDefinition("otra")));
        run.RunUntil(10);
        Assert.Equal(1, Sink(run, "cero").ReceivedCount);

        run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("fuente", source, ByAttribute(When("salida", "peso", Comparison.Greater, 100))),
            new SinkNodeDefinition("salida")));
        var error = Assert.Throws<InvalidOperationException>(() => run.RunUntil(10));
        Assert.Contains("ninguna condición", error.Message);
        Assert.Contains("fuente", error.Message);
        Assert.True(run.IsFaulted);
    }

    [Fact]
    public void The_machine_time_can_be_multiplied_by_an_attribute()
    {
        // 2 s per kg and parts of 5 kg: 10 s each.
        var source = new SourceDefinition(0, 0, 2) { Attributes = [new AttributeAssignment("peso", 5)] };
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("fuente", source, RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("m")),
            new ProcessorNodeDefinition("m", new ProcessorDefinition(2) { TimeAttribute = "peso" }, RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")));
        run.RunUntil(100);
        Assert.Equal((10 + 20) / 2d, run.GetStatistics().MeanCompletedTimeInSystem, 12);
    }

    [Fact]
    public void Split_pieces_keep_the_attributes_and_an_assembly_takes_those_of_its_oldest_part()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("fuente", new SourceDefinition(0, 0, 1) { Attributes = [new AttributeAssignment("peso", 5)] }, RoutingDefinition.To("partir")),
            new ProcessorNodeDefinition("partir", new ProcessorDefinition(1) { Split = new SplitDefinition(3) },
                ByAttribute(When("cinco", "peso", Comparison.Equal, 5), new RouteDefinition("otra"))),
            new SinkNodeDefinition("cinco"), new SinkNodeDefinition("otra")));
        run.RunUntil(10);
        Assert.Equal(3, Sink(run, "cinco").ReceivedCount);

        // A type 1 part of 4 kg at 0 and a type 2 part of 9 kg at 1 make a type 3 product of 4 kg,
        // which takes 2 s × 4 in the machine that assembles it.
        run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("a", new SourceDefinition(0, 0, 1) { Attributes = [new AttributeAssignment("peso", 4)] }, RoutingDefinition.To("juntar")),
            new SourceNodeDefinition("b", new SourceDefinition(1, 0, 1) { Types = [new TypeShare(2, 1)], Attributes = [new AttributeAssignment("peso", 9)] },
                RoutingDefinition.To("juntar")),
            new ProcessorNodeDefinition("juntar", new ProcessorDefinition(2)
            {
                Assembly = new AssemblyDefinition(3, new PartCount(1, 1), new PartCount(2, 1)),
                TimeAttribute = "peso"
            }, ByAttribute(When("liviano", "peso", Comparison.Less, 5), new RouteDefinition("otra"))),
            new SinkNodeDefinition("liviano"), new SinkNodeDefinition("otra")));
        run.RunUntil(100);
        Assert.Equal(1, Sink(run, "liviano").ReceivedCount);
        Assert.Equal(1 + 8, run.GetStatistics().MeanCompletedTimeInSystem, 12);
    }

    [Fact]
    public void Attributes_and_conditions_are_validated()
    {
        static void Check(SourceDefinition source, RoutingDefinition routing, ProcessorDefinition? machine = null) => new NetworkDefinition(
            new SourceNodeDefinition("fuente", source, routing),
            new ProcessorNodeDefinition("m", machine ?? new ProcessorDefinition(1), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")).Validate();
        var weighed = new SourceDefinition(0, 1, 1) { Attributes = [new AttributeAssignment("peso", 1)] };
        var toMachine = RoutingDefinition.To("m");
        foreach (var name in new[] { "", "1peso", "pe so", "peso-neto", new string('p', AttributeAssignment.MaxName + 1) })
            Assert.ThrowsAny<ArgumentException>(() => Check(new SourceDefinition(0, 1, 1) { Attributes = [new AttributeAssignment(name, 1)] }, toMachine));
        // The same attribute twice for the same parts.
        Assert.ThrowsAny<ArgumentException>(() => Check(weighed with { Attributes = [new AttributeAssignment("peso", 1), new AttributeAssignment("peso", 2)] }, toMachine));
        Check(weighed with { Attributes = [new AttributeAssignment("peso", 1), new AttributeAssignment("peso", 2) { Type = 2 }, new AttributeAssignment("tamaño_2", 1)] }, toMachine);
        // An attribute no source sets, in a route or in a machine.
        var error = Assert.ThrowsAny<ArgumentException>(() => Check(weighed, ByAttribute(When("m", "pso", Comparison.Less, 1))));
        Assert.Contains("pso", error.Message);
        Assert.ThrowsAny<ArgumentException>(() => Check(weighed, toMachine, new ProcessorDefinition(1) { TimeAttribute = "largo" }));
        // Two routes without a condition, a condition outside by-attribute routing, a value that is not finite.
        Assert.ThrowsAny<ArgumentException>(() => Check(weighed, ByAttribute(new RouteDefinition("m"), new RouteDefinition("salida"))));
        Assert.ThrowsAny<ArgumentException>(() => Check(weighed, new RoutingDefinition(RoutingRule.Fixed, When("m", "peso", Comparison.Less, 1))));
        Assert.ThrowsAny<ArgumentException>(() => Check(weighed, ByAttribute(When("m", "peso", Comparison.Less, double.NaN))));
        Assert.ThrowsAny<ArgumentException>(() => Check(weighed, ByAttribute(When("m", "peso", (Comparison)99, 1))));
        // At most 32 distinct attributes.
        var many = Enumerable.Range(0, NetworkDefinition.MaxAttributes + 1).Select(i => new AttributeAssignment($"a{i}", 1)).ToArray();
        Assert.ThrowsAny<ArgumentException>(() => Check(new SourceDefinition(0, 1, 1) { Attributes = many }, toMachine));
        Check(weighed, ByAttribute(When("m", "peso", Comparison.GreaterOrEqual, 1), new RouteDefinition("salida")));
    }
}
