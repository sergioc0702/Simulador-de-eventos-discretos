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

    private static NetworkDefinition Line() => new ProductionLineDefinition(
        new(0, 1, 40), new(3), new(new UniformDistribution(1, 3))
        {
            Breakdowns = new(7, 1),
            Shifts = new(10, [new(0, 8)])
        }, new()).ToNetwork();
}
