using Simulador.Application.Editing;
using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class ModelScenarioTests
{
    [Theory]
    [InlineData(2, 4, 1, new[] { 2d, 3, 4 })]
    [InlineData(0.1, 0.3, 0.1, new[] { 0.1, 0.2, 0.3 })]
    [InlineData(2, 5, 2, new[] { 2d, 4 })]
    [InlineData(3, 3, 1e-10, new[] { 3d })]
    public void SweepCreatesExpectedValues(double from, double to, double step, double[] expected)
    {
        var editor = Line();
        var names = editor.GenerateSweep("Ciclo", from, to, step);
        Assert.Equal(expected.Select(value => FormattableString.Invariant($"Ciclo = {value:G}")), names);
        Assert.Equal(expected, editor.Current.Variants.Select(variant => variant.Values["Ciclo"]));
        Assert.True(editor.Undo());
        Assert.Empty(editor.Current.Variants);
    }

    [Fact]
    public void SweepRejectsTooManyValuesAndExistingNamesWithoutCreatingAny()
    {
        var editor = Line();
        Assert.Contains("máximo es 20", Assert.Throws<ArgumentException>(() => editor.GenerateSweep("Ciclo", 1, 21, 1)).Message);
        editor.SaveVariant(null, new ModelScenario("Ciclo = 3", new Dictionary<string, double> { ["Ciclo"] = 3 }));
        Assert.Throws<ArgumentException>(() => editor.GenerateSweep("Ciclo", 2, 4, 1));
        Assert.Single(editor.Current.Variants);
    }

    [Fact]
    public void SweepRejectsAnInvalidOperatorCountWithoutKeepingAnyVariants()
    {
        var editor = LineWithOperators();
        Assert.Throws<ArgumentException>(() => editor.GenerateSweep("Operarios", 1, 3, 1));
        Assert.Empty(editor.Current.Variants);
    }

    [Fact]
    public void SaveVariantRejectsFewerOperatorsThanAMachineRequests()
    {
        var editor = LineWithOperators();
        var error = Assert.Throws<ArgumentException>(() =>
            editor.SaveVariant(null, new ModelScenario("Reducido", new Dictionary<string, double> { ["Operarios"] = 1 })));
        Assert.Contains("«maquina» necesita 2 operarios de «op»", error.Message);
        Assert.Contains("«Reducido»", error.Message);
        Assert.Empty(editor.Current.Variants);
    }

    [Fact]
    public void SaveVariantAcceptsEnoughOperators()
    {
        var editor = LineWithOperators();
        editor.SaveVariant(null, new ModelScenario("Justo", new Dictionary<string, double> { ["Operarios"] = 2 }));
        Assert.Single(editor.Current.Variants);
    }

    [Fact]
    public void MachineCannotRequestMoreOperatorsThanAVariantLeaves()
    {
        var editor = LineWithOperators();
        editor.SaveVariant(null, new ModelScenario("Justo", new Dictionary<string, double> { ["Operarios"] = 2 }));
        var machine = Machine(editor);
        var greedy = machine with { Processor = machine.Processor with { Operators = new OperatorUse("op", 3) } };
        var error = Assert.Throws<ArgumentException>(() => editor.ReplaceNode(greedy));
        Assert.Contains("«Justo»", error.Message);
        Assert.Same(machine, Machine(editor));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MachinesWithoutABoundGroupIgnoreVariants(bool noRequest)
    {
        var editor = LineWithOperators();
        editor.SaveVariant(null, new ModelScenario("Justo", new Dictionary<string, double> { ["Operarios"] = 2 }));
        if (!noRequest) editor.RemoveParameter("Operarios");
        var machine = Machine(editor);
        var request = noRequest ? null : new OperatorUse("op", 3);
        editor.ReplaceNode(machine with { Processor = machine.Processor with { Operators = request } });
        Assert.Equal(request, Machine(editor).Processor.Operators);
    }

    private static EditorDocument LineWithOperators()
    {
        var network = new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 10, 4), RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
            new ProcessorNodeDefinition("maquina", new ProcessorDefinition(4) { Operators = new OperatorUse("op", 2) }, RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida"), new OperatorPoolNodeDefinition("op", new OperatorPoolDefinition(3)));
        var editor = new EditorDocument(new SimulationProject("Línea", network, new RunSettings(40)));
        editor.ExposeParameter("Operarios", "op", ModelParameterField.OperatorCount);
        return editor;
    }

    private static ProcessorNodeDefinition Machine(EditorDocument editor) =>
        (ProcessorNodeDefinition)editor.Current.Network.Nodes.Single(node => node.Id == "maquina");

    [Fact]
    public async Task VariantRunsWithOverridesWhileUnspecifiedValuesFollowTheBase()
    {
        var editor = Line();
        editor.SaveVariant(null, new ModelScenario("Congestión", new Dictionary<string, double> { ["Ciclo"] = 16 }));
        var baseline = editor.Current;
        var variant = baseline.Variants.Single().Materialize(baseline);
        var runner = new ProjectRunner();

        Assert.Equal(4, (await runner.RunAsync(baseline)).Snapshot.CompletedCount);
        Assert.Equal(2, (await runner.RunAsync(variant)).Snapshot.CompletedCount);
        Assert.Same(baseline, editor.Current);
        Assert.Equal(4, baseline.GetParameterValue("Ciclo"));
        Assert.Equal(16, variant.GetParameterValue("Ciclo"));

        editor.SaveVariant(null, new ModelScenario("Heredado", new Dictionary<string, double>()));
        editor.SetParameterValue("Ciclo", 8);
        Assert.Equal(8, editor.Current.Variants[1].Materialize(editor.Current).GetParameterValue("Ciclo"));
        Assert.Equal(16, editor.Current.Variants[0].Materialize(editor.Current).GetParameterValue("Ciclo"));
    }

    [Fact]
    public void RemovingABindingCleansOverridesAndUndoRestoresBoth()
    {
        var editor = Line();
        var values = new Dictionary<string, double> { ["ciclo"] = 16 };
        editor.SaveVariant(null, new ModelScenario("Congestión", values));
        values["ciclo"] = 99;
        Assert.Equal(16, editor.Current.Variants[0].Values["Ciclo"]);
        Assert.ThrowsAny<ArgumentException>(() => editor.SaveVariant(null, new ModelScenario("Errónea",
            new Dictionary<string, double> { ["inexistente"] = 1 })));

        editor.RemoveParameter("Ciclo");
        Assert.Empty(editor.Current.Variants[0].Values);
        Assert.True(editor.Undo());
        Assert.Equal(16, editor.Current.Variants[0].Values["Ciclo"]);
        Assert.Equal(4, editor.Current.GetParameterValue("Ciclo"));
    }

    private static EditorDocument Line()
    {
        var editor = EditorDocument.New();
        var source = editor.AddNode(FlowNodeKind.Source, new(1, 1));
        var machine = editor.AddNode(FlowNodeKind.Processor, new(5, 1));
        var sink = editor.AddNode(FlowNodeKind.Sink, new(9, 1));
        editor.Connect(source, machine);
        editor.Connect(machine, sink);
        editor.ExposeParameter("Ciclo", machine, ModelParameterField.ProcessingTime);
        return editor;
    }

    [Fact]
    public void RenamingAParameterMovesItsOverridesAndUndoRestoresThePreviousName()
    {
        var editor = Line();
        editor.SaveVariant(null, new ModelScenario("Lenta", new Dictionary<string, double> { ["ciclo"] = 16 }));
        editor.UpdateParameter("Ciclo", "Tiempo de empaque", "Duración base", "Empaque");

        var parameter = Assert.Single(editor.Current.Parameters);
        Assert.Equal("Empaque", parameter.Group);
        Assert.Equal("Duración base", parameter.Description);
        var variant = Assert.Single(editor.Current.Variants);
        Assert.False(variant.Values.ContainsKey("Ciclo"));
        Assert.Equal(16, variant.Materialize(editor.Current).GetParameterValue("Tiempo de empaque"));

        Assert.True(editor.Undo());
        Assert.Equal(16, editor.Current.Variants[0].Values["Ciclo"]);
        Assert.True(editor.Redo());
        Assert.Equal(16, editor.Current.Variants[0].Values["Tiempo de empaque"]);
    }
}
