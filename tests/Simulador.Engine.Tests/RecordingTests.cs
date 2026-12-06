using Simulador.Engine.Recording;
using Simulador.Model;
using Simulador.Testing;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class RecordingTests
{
    [Fact]
    public void RecordingMustStartBeforeTheFirstEvent()
    {
        var run = new NetworkRun(Line());
        Assert.True(run.Step());
        Assert.Throws<InvalidOperationException>(() => run.StartRecording());
    }

    [Fact]
    public void RecordingDoesNotChangeResults()
    {
        var baseline = new NetworkRun(Line(), seed: 42);
        var observed = new NetworkRun(Line(), seed: 42);
        observed.StartRecording();
        baseline.RunUntil(120);
        observed.RunUntil(120);
        Assert.Equal(baseline.GetSnapshot().Nodes.ToArray(), observed.GetSnapshot().Nodes.ToArray());
        Assert.Equal(baseline.GetStatistics(), observed.GetStatistics());
        Assert.Equal(baseline.EventCount, observed.EventCount);
    }

    [Fact]
    public void ActivitySpansAreContiguous()
    {
        var run = new NetworkRun(Line());
        run.StartRecording();
        run.RunUntil(53);
        var spans = run.Recording!.Activity("processor");
        Assert.Equal(0, spans[0].Start);
        Assert.Equal(run.Now, spans[^1].End);
        Assert.All(spans.Zip(spans.Skip(1)), pair =>
        {
            Assert.Equal(pair.First.End, pair.Second.Start);
            Assert.NotEqual(pair.First.Activity, pair.Second.Activity);
        });
    }

    [Fact]
    public void SpansStopAtTheLimit()
    {
        var run = new NetworkRun(Line());
        run.StartRecording(new(MaxSpans: 10));
        run.RunUntil(120);
        var recording = run.Recording!;
        Assert.Equal(10, recording.Activity("processor").Count);
        Assert.Equal(recording.Activity("processor")[^1].End, recording.SpansCutAt);
        Assert.InRange(recording.SpansCutAt!.Value, 0.001, run.Now);
        Assert.True(run.CompletedCount > 0);
    }

    [Fact]
    public void PassagesFollowTheRouting()
    {
        var run = new NetworkRun(TypedLine());
        run.StartRecording();
        run.RunUntil(20);
        var recording = run.Recording!;
        foreach (var completion in recording.Completions)
        {
            var steps = recording.Passages.Where(step => step.EntityId == completion.EntityId).ToArray();
            Assert.Equal(new[] { "entrada", "cola", "maquina", "salida" + completion.Type }, steps.Select(step => step.NodeId));
            Assert.All(steps, step => Assert.True(step.Entered <= step.Left));
        }
        Assert.Equal(4, recording.Completions.Count);
    }

    [Fact]
    public void CompletionsMatchTheStatistics()
    {
        var run = new NetworkRun(TypedLine());
        run.StartRecording();
        run.RunUntil(3);
        var before = run.GetSnapshot();
        run.RunUntil(20);
        var after = run.GetSnapshot();
        var completions = run.Recording!.Completions;
        Assert.Equal(after.CompletedCount, completions.Count);
        var window = completions.Where(item => item.Completed >= 3).ToArray();
        Assert.Equal(after.CompletedCount - before.CompletedCount, window.Length);
        var total = after.Statistics.MeanCompletedTimeInSystem * after.CompletedCount
            - before.Statistics.MeanCompletedTimeInSystem * before.CompletedCount;
        Assert.Equal(total / window.Length, window.Average(item => item.Completed - item.Created), 9);
    }

    [Fact]
    public void FlowsAddUpToWhatEachElementReceived()
    {
        var run = new NetworkRun(TypedLine());
        run.StartRecording();
        run.RunUntil(20);
        foreach (var node in run.GetSnapshot().Nodes.Where(node => node.Kind != FlowNodeKind.Source))
            Assert.Equal(node.ReceivedCount, run.Recording!.Flows.Where(flow => flow.To == node.Id).Sum(flow => flow.Count));
    }

    [Fact]
    public void TransportAndAssemblyKeepPassagesAndCompletionDistinct()
    {
        var run = new NetworkRun(new NetworkDefinition(
            new SourceNodeDefinition("entrada", new(0, 1, 2), RoutingDefinition.To("armar")),
            new ProcessorNodeDefinition("armar", new(1) { Assembly = new(1, new PartCount(1, 2)) }, RoutingDefinition.To("separar")),
            new ProcessorNodeDefinition("separar", new(1) { Split = new(3) },
                new RoutingDefinition(RoutingRule.Fixed, new RouteDefinition("salida")) { TransporterId = "carros" }),
            new TransporterPoolNodeDefinition("carros", new(1, 1)),
            new SinkNodeDefinition("salida")), positions: new Dictionary<string, PlantPoint>
        {
            ["separar"] = new(0, 0), ["salida"] = new(2, 0), ["carros"] = new(0, 0)
        });
        run.StartRecording();
        run.RunUntil(25);
        var recording = run.Recording!;
        Assert.Equal(3, recording.Completions.Count);
        Assert.DoesNotContain(recording.Completions, item => item.EntityId is 1 or 2);
        Assert.All(recording.Passages, step => Assert.True(step.Entered <= step.Left));
        Assert.Equal(3, recording.Flows.Single(flow => flow.From == "separar" && flow.To == "salida").Count);
        Assert.Equal(3, recording.Passages.Count(step => step.NodeId == "carros"));
    }

    [Fact]
    public void PassageAndCompletionLimitsDoNotChangeFlows()
    {
        var run = new NetworkRun(TypedLine());
        run.StartRecording(new(MaxPassages: 3, MaxCompletions: 2));
        run.RunUntil(20);
        var recording = run.Recording!;
        Assert.Equal(3, recording.Passages.Count);
        Assert.Equal(2, recording.Completions.Count);
        Assert.NotNull(recording.PassagesCutAt);
        Assert.NotNull(recording.CompletionsCutAt);
        Assert.Equal(4, recording.Flows.Single(flow => flow.From == "entrada").Count);
    }

    private static NetworkDefinition TypedLine() => new(
        new SourceNodeDefinition("entrada", new(0, 0.5, 4)
        {
            Table = new([new(0, 1, 1), new(1, 1, 2), new(2, 1, 1), new(3, 1, 2)])
        }, RoutingDefinition.To("cola")),
        new QueueNodeDefinition("cola", new(), RoutingDefinition.To("maquina")),
        new ProcessorNodeDefinition("maquina", new(2), new(RoutingRule.ByType,
            new RouteDefinition("salida1", Type: 1), new RouteDefinition("salida2", Type: 2))),
        new SinkNodeDefinition("salida1"), new SinkNodeDefinition("salida2"));

    private static NetworkDefinition Line() => new ProductionLineDefinition(
        new(0, 1, 40), new(3), new(new UniformDistribution(1, 3))
        {
            Breakdowns = new(7, 1),
            Shifts = new(10, [new(0, 8)])
        }, new()).ToNetwork();
}
