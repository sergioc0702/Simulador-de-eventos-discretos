using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class MilestoneTests
{
    [Fact]
    public void MeasuresTheTimeBetweenEnteringTwoElements()
    {
        var run = new NetworkRun(Line(new MilestoneDefinition("proceso", "cola", "salida")));
        run.RunUntil(100);
        var milestone = Assert.Single(run.GetSnapshot().Milestones);
        Assert.Equal("proceso", milestone.Name);
        Assert.Equal(4, milestone.Count);
        Assert.Equal(20, milestone.TotalDuration, 9);
        Assert.Equal(5, milestone.MeanDuration, 9);
    }

    [Fact]
    public void FromASourceItMatchesTheTimeInTheSystem()
    {
        var run = new NetworkRun(LineWith(new ExponentialDistribution(7), new MilestoneDefinition("total", "entrada", "salida")), seed: 3);
        run.RunUntil(100);
        var milestone = Assert.Single(run.GetSnapshot().Milestones);
        Assert.Equal(run.CompletedCount, milestone.Count);
        Assert.Equal(run.GetStatistics().MeanCompletedTimeInSystem, milestone.MeanDuration, 9);
    }

    [Fact]
    public void OnlyPartsThatPassedTheStartCount()
    {
        var source = new SourceNodeDefinition("entrada", new SourceDefinition(0, new ConstantDistribution(10), 20)
        {
            Types = [new(1, 1), new(2, 1)]
        }, new RoutingDefinition(RoutingRule.ByType, new RouteDefinition("maquina", Type: 1), new RouteDefinition("salida")));
        var machine = new ProcessorNodeDefinition("maquina", new ProcessorDefinition(3), RoutingDefinition.To("salida"));
        var run = new NetworkRun(new NetworkDefinition(source, machine, new SinkNodeDefinition("salida"))
        {
            Milestones = [new MilestoneDefinition("mecanizado", "maquina", "salida")]
        }, seed: 5);
        run.RunUntil(300);
        var snapshot = run.GetSnapshot();
        var milestone = Assert.Single(snapshot.Milestones);
        Assert.Equal(snapshot.Nodes.Single(node => node.Id == "maquina").ReceivedCount, milestone.Count);
        Assert.InRange(milestone.Count, 1, run.CompletedCount - 1);
        Assert.Equal(3, milestone.MeanDuration, 9);
    }

    [Fact]
    public void EnteringTheStartAgainRenewsTheMark()
    {
        // Every part goes round the loop once: cola → maquina → revision → cola → maquina → salida.
        var source = new SourceNodeDefinition("entrada", new SourceDefinition(0, new ConstantDistribution(100), 1), RoutingDefinition.To("cola"));
        var queue = new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina"));
        var machine = new ProcessorNodeDefinition("maquina", new ProcessorDefinition(2), new RoutingDefinition(RoutingRule.ByType,
            new RouteDefinition("revision", Type: 1), new RouteDefinition("salida")));
        var check = new ProcessorNodeDefinition("revision", new ProcessorDefinition(4), RoutingDefinition.To("cola"))
        {
            Triggers = new([new("pieza.tipo = 2")], [])
        };
        var run = new NetworkRun(new NetworkDefinition(source, queue, machine, check, new SinkNodeDefinition("salida"))
        {
            Types = [new EntityTypeDefinition(1, "A"), new EntityTypeDefinition(2, "B")],
            Milestones = [new MilestoneDefinition("vuelta", "cola", "salida"), new MilestoneDefinition("ciclo", "maquina", "revision")]
        });
        run.RunUntil(50);
        var milestones = run.GetSnapshot().Milestones;
        Assert.Equal(1, milestones[0].Count);
        Assert.Equal(2, milestones[0].MeanDuration, 9);
        Assert.Equal(1, milestones[1].Count);
        Assert.Equal(2, milestones[1].MeanDuration, 9);
    }

    [Fact]
    public void AnEmptyMilestoneHasNoMeanAndOtherMilestonesKeepTheirOrder()
    {
        var run = new NetworkRun(Line(new MilestoneDefinition("b", "maquina", "salida"), new MilestoneDefinition("a", "maquina", "cola")));
        run.RunUntil(100);
        var milestones = run.GetSnapshot().Milestones;
        Assert.Equal(["b", "a"], milestones.Select(milestone => milestone.Name));
        Assert.Equal(4, milestones[0].Count);
        Assert.Equal(0, milestones[1].Count);
        Assert.True(double.IsNaN(milestones[1].MeanDuration));
    }

    [Fact]
    public void AModelWithoutMilestonesReportsNone() =>
        Assert.Empty(new NetworkRun(Line()).GetSnapshot().Milestones);

    [Fact]
    public void MilestonesDoNotChangeTheRun()
    {
        var plain = new NetworkRun(LineWith(new ExponentialDistribution(6)), seed: 9);
        var marked = new NetworkRun(LineWith(new ExponentialDistribution(6), new MilestoneDefinition("total", "entrada", "salida"),
            new MilestoneDefinition("espera", "cola", "maquina")), seed: 9);
        plain.RunUntil(200);
        marked.RunUntil(200);
        Assert.Equal(plain.GetSnapshot().Nodes, marked.GetSnapshot().Nodes);
        Assert.Equal(plain.GetStatistics(), marked.GetStatistics());
    }

    [Theory]
    [InlineData("x", "nada", "salida", "no existe")]
    [InlineData("x", "cola", "cola", "distintos")]
    [InlineData("x", "salida", "maquina", "empezar")]
    [InlineData("x", "cola", "entrada", "terminar")]
    [InlineData("tiempo", "cola", "salida", "nombre de hito")]
    [InlineData("con espacio", "cola", "salida", "nombre de hito")]
    public void InvalidMilestonesAreReported(string name, string from, string to, string reason)
    {
        var error = Assert.Throws<ArgumentException>(() => Line(new MilestoneDefinition(name, from, to)).Validate());
        Assert.Contains(reason, error.Message);
    }

    [Fact]
    public void NamesAreUniqueIgnoringCase()
    {
        var error = Assert.Throws<ArgumentException>(() => Line(new MilestoneDefinition("ciclo", "cola", "salida"),
            new MilestoneDefinition("Ciclo", "maquina", "salida")).Validate());
        Assert.Contains("«Ciclo»", error.Message);
    }

    private static NetworkDefinition Line(params MilestoneDefinition[] milestones) => LineWith(new ConstantDistribution(5), milestones);

    private static NetworkDefinition LineWith(Distribution time, params MilestoneDefinition[] milestones) => new(
        new SourceNodeDefinition("entrada", new SourceDefinition(0, new ConstantDistribution(10), 4), RoutingDefinition.To("cola")),
        new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
        new ProcessorNodeDefinition("maquina", new ProcessorDefinition(time), RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida")) { Milestones = milestones };
}
