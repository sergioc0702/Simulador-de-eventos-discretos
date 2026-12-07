using Simulador.Model;
using Xunit;

namespace Simulador.Engine.Tests;

public sealed class ProcessTokenTests
{
    private static NetworkDefinition Plant(double first) => new(
        new SourceNodeDefinition("entrada", new SourceDefinition(first, 10, 1), RoutingDefinition.To("tomar")),
        new AcquireNodeDefinition("tomar", new AcquireDefinition("molde", 1), RoutingDefinition.To("prensa")),
        new ProcessorNodeDefinition("prensa", new ProcessorDefinition(2), RoutingDefinition.To("salida")),
        new ResourceNodeDefinition("molde", new ResourceDefinition(1)), new SinkNodeDefinition("salida"));

    private static ProcessFlowDefinition[] Flows(double start) =>
    [
        new("turno", start, [new TakeResource("molde", 1), new CallProcess("pausa"), new ReturnResource("molde")]),
        new("pausa", null, [new ProcessDelay(4)])
    ];

    [Fact]
    public void Token_holds_a_real_resource_across_a_subflow_without_becoming_a_part()
    {
        var run = new NetworkRun(Plant(1), processFlows: Flows(0));
        run.RunUntil(0.5);
        Assert.Equal(1, run.GetNodeSnapshot("molde").Content);
        Assert.Equal(0, run.CreatedCount);
        Assert.Equal(0, run.WorkInProcess);
        run.RunUntil(3);
        Assert.Equal(1, run.GetNodeSnapshot("molde").WaitingRequests);
        Assert.Equal(0, run.CompletedCount);
        run.RunUntil(7);
        Assert.Equal(1, run.CompletedCount);
        Assert.Equal(1, run.CompletedTokenCount);
        Assert.Equal(6, run.GetNodeSnapshot("molde").BusyTime, 8);
        Assert.Equal(0, run.WorkInProcess);
    }

    [Fact]
    public void Token_waits_for_a_part_then_resumes_at_the_release_time()
    {
        var run = new NetworkRun(Plant(0), processFlows: Flows(1));
        run.RunUntil(1.5);
        Assert.Equal(1, run.GetNodeSnapshot("molde").WaitingRequests);
        run.RunUntil(5.5);
        Assert.Equal(1, run.CompletedCount);
        Assert.Equal(0, run.CompletedTokenCount);
        Assert.Equal(1, run.GetNodeSnapshot("molde").Content);
        run.RunUntil(7);
        Assert.Equal(1, run.CompletedTokenCount);
        Assert.Equal(0, run.GetNodeSnapshot("molde").Content);
    }

    [Fact]
    public void Invalid_activities_and_recursive_calls_are_rejected_before_running()
    {
        void Reject(params ProcessActivity[] activities) => Assert.Throws<ArgumentException>(() =>
            new NetworkRun(Plant(0), processFlows: [new("turno", 0, activities)]));
        Reject(new TakeResource("otro", 1));
        Reject(new TakeResource("molde", 2));
        Reject(new TakeResource("molde", 1));
        Reject(new ReturnResource("molde"));
        Reject(new ProcessDelay(double.NaN));
        Reject(new CallProcess("ausente"));
        Assert.Throws<ArgumentException>(() => new NetworkRun(Plant(0), processFlows:
            [new("a", null, [new CallProcess("b")]), new("b", null, [new CallProcess("a")])]));
    }
}
