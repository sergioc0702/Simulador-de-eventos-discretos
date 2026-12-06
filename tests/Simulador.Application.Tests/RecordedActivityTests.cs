using Simulador.Application.Analysis;
using Simulador.Engine;
using Simulador.Engine.Recording;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class RecordedActivityTests
{
    [Fact]
    public void ActivityMatchesThePlantLight()
    {
        var project = Project();
        var run = new NetworkRun(project.Network);
        run.StartRecording();
        while (run.NextEventTime < 30 && run.Step())
        {
            var state = PlantScene.Contents(project, run.GetSnapshot(), run.GetMotion())
                .Single(item => item.NodeId == "maquina" && item.Kind == SceneKind.Light);
            Assert.Equal(state.Light.ToString(), run.Recording!.Activity("maquina")[^1].Activity.ToString());
        }
    }

    [Fact]
    public void ActivityTotalsMatchTheStateBar()
    {
        var project = Project();
        var run = new NetworkRun(project.Network);
        run.StartRecording();
        run.RunUntil(40);
        var spans = run.Recording!.Activity("maquina");
        foreach (var slice in MachineStates.From(run.GetSnapshot()).Single().Slices)
        {
            var total = spans.Where(span => span.Activity.ToString() == slice.Key.State.ToString())
                .Sum(span => span.End - span.Start);
            Assert.InRange(Math.Abs(total / run.Now - slice.Fraction), 0, 1e-9);
        }
    }

    [Fact]
    public async Task ObservedSingleStationBarUsesTheLightWhenWorkFinishesOffShift()
    {
        var network = new NetworkDefinition(
            new SourceNodeDefinition("entrada", new(0, 2, 1), RoutingDefinition.To("maquina")),
            new ProcessorNodeDefinition("maquina", new(10) { Shifts = new(20, [new(0, 5)]) }, RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida"));
        var project = new SimulationProject("Turno", network, new RunSettings(10));
        var session = new Simulador.Application.Execution.RunSession(project);
        await session.RunAsync();
        var result = await session.FinishAsync();
        var bar = MachineStates.From(result.Experiment!, session.Recording, network).Single();
        Assert.Equal(1, bar.Slices.Single(slice => slice.Key.State == MachineLight.Working).Fraction);
        Assert.Equal(0, bar.Slices.Single(slice => slice.Key.State == MachineLight.OffShift).Fraction);
    }

    private static SimulationProject Project() => new("línea", new NetworkDefinition(
        new SourceNodeDefinition("entrada", new(0, 2, 8), RoutingDefinition.To("maquina")),
        new ProcessorNodeDefinition("maquina", new(1) { Setup = new(0.5, SetupMode.Always) }, RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida")), new RunSettings(), new ProjectLayout(
        new Dictionary<string, NodePosition> { ["entrada"] = new(1, 1), ["maquina"] = new(4, 1), ["salida"] = new(7, 1) }));
}
