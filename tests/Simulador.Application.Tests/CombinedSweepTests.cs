using Simulador.Application.Editing;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class CombinedSweepTests
{
    [Fact]
    public void EveryCombinationBecomesAVariantInOneStep()
    {
        var editor = new EditorDocument(Line());
        var names = editor.GenerateSweep([new SweepRange("ciclo", 1, 2, 1), new SweepRange("puestos", 1, 3, 2), new SweepRange("factor", 0.5, 0.5, 1)]);
        Assert.Equal(["ciclo = 1; puestos = 1; factor = 0.5", "ciclo = 1; puestos = 3; factor = 0.5",
            "ciclo = 2; puestos = 1; factor = 0.5", "ciclo = 2; puestos = 3; factor = 0.5"], names);
        var last = editor.Current.Variants[^1];
        Assert.Equal(2, last.Values["ciclo"]);
        Assert.Equal(3, last.Values["PUESTOS"]);
        Assert.Equal(0.5, last.Values["factor"]);
        Assert.True(editor.Undo());
        Assert.Empty(editor.Current.Variants);
    }

    [Fact]
    public void TheProductMustStayWithinTheLimit()
    {
        var editor = new EditorDocument(Line());
        var error = Assert.Throws<ArgumentException>(() =>
            editor.GenerateSweep([new SweepRange("ciclo", 1, 6, 1), new SweepRange("puestos", 1, 4, 1)]));
        Assert.Contains("24 variantes", error.Message);
        Assert.Empty(editor.Current.Variants);
    }

    [Fact]
    public void ParametersAppearOnceAndAtMostThree()
    {
        var editor = new EditorDocument(Line());
        Assert.Contains("dos veces", Assert.Throws<ArgumentException>(() =>
            editor.GenerateSweep([new SweepRange("ciclo", 1, 2, 1), new SweepRange("CICLO", 1, 2, 1)])).Message);
        Assert.Throws<ArgumentException>(() => editor.GenerateSweep([]));
        var one = new SweepRange("ciclo", 1, 1, 1);
        Assert.Throws<ArgumentException>(() => editor.GenerateSweep([one, new SweepRange("puestos", 1, 1, 1), new SweepRange("factor", 1, 1, 1), one]));
    }

    [Fact]
    public void AnInvalidCombinationStopsTheWholeSweep()
    {
        var editor = new EditorDocument(Line());
        Assert.Throws<ArgumentException>(() => editor.GenerateSweep([new SweepRange("ciclo", 1, 2, 1), new SweepRange("puestos", 0, 1, 1)]));
        Assert.Empty(editor.Current.Variants);
    }

    private static SimulationProject Line() => new("Línea", new NetworkDefinition(
        new SourceNodeDefinition("entrada", new SourceDefinition(0, new ConstantDistribution(2), 10), RoutingDefinition.To("maquina")),
        new ProcessorNodeDefinition("maquina", new ProcessorDefinition(1), RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida")) { Globals = [new GlobalValue("factor", 1)] }, new RunSettings(100))
    {
        Parameters =
        [
            new ModelParameter("ciclo", "maquina", ModelParameterField.ProcessingTime),
            new ModelParameter("puestos", "maquina", ModelParameterField.MachineCapacity),
            ModelParameter.Free("factor")
        ]
    };
}
