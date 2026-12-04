using Simulador.Application.Analysis;
using Simulador.Application.Execution;
using Simulador.Engine;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class MachineStatesTests
{
    [Fact]
    public void UsesTheElapsedTimeAndShowsTheRemainingTimeAsIdle()
    {
        var snapshot = new NetworkSnapshot(10, 0, 0, [
            new NodeSnapshot("maquina", FlowNodeKind.Processor, 0, true, false, 0, 0, null, null, null,
                BusyTime: 4, BlockedTime: 1) { SetupTime = 2, DownTime = 1, OffShiftTime = 1 },
            new NodeSnapshot("salida", FlowNodeKind.Sink, 0, false, false, 0, 0, null, null, null)
        ], false);

        var states = Assert.Single(MachineStates.From(snapshot));
        Assert.Equal("maquina", states.Id);
        Assert.Equal([.4, .2, .1, .1, .1, .1],
            states.Slices.Select(slice => Math.Round(slice.Fraction, 8)));
    }

    [Fact]
    public void UsesTheMeanOfCompletedReplicationsAndKeepsTheBarAtOneHundredPercent()
    {
        var first = new NodeWindow("maquina", FlowNodeKind.Processor, 3, 1, .6, .3, .2)
            { BlockedFraction = .5, OffShiftFraction = .4 };
        var second = first with { Utilization = .2, DownFraction = 0, SetupFraction = 0, BlockedFraction = 0, OffShiftFraction = 0 };
        var result = new ExperimentResult(0, 60, 2, [
            new ReplicationResult(1, 0, Window(first), false), new ReplicationResult(2, 1, Window(second), false)
        ]);

        var states = Assert.Single(MachineStates.From(result));
        Assert.Equal(1, states.Slices.Sum(slice => slice.Fraction), 9);
        Assert.Equal(.25, states.Slices.Single(slice => slice.Key.State == MachineLight.Working).Fraction, 9);
        Assert.Equal(.4, states.Slices.Single(slice => slice.Key.State == MachineLight.Idle).Fraction, 9);
    }

    private static WindowStatistics Window(NodeWindow node) => new(0, 60, 3, 1, 0, 0, [node], []);
}
