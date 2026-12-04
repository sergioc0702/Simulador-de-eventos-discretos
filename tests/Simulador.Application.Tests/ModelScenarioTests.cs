using Simulador.Application.Editing;
using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class ModelScenarioTests
{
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
