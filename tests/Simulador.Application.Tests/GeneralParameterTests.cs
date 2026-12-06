using Simulador.Application.Editing;
using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class GeneralParameterTests
{
    [Fact]
    public void ElementsOfferEveryPropertyAParameterMayControl()
    {
        Assert.Equal([ModelParameterField.ProcessingTime, ModelParameterField.MachineCapacity],
            ModelParameter.FieldsFor(new ProcessorNodeDefinition("m", new ProcessorDefinition(4), RoutingDefinition.None)));
        Assert.Equal([ModelParameterField.MachineCapacity], ModelParameter.FieldsFor(new ProcessorNodeDefinition("m",
            new ProcessorDefinition(new ExponentialDistribution(4)), RoutingDefinition.None)));
        Assert.Empty(ModelParameter.FieldsFor(new ProcessorNodeDefinition("m",
            new ProcessorDefinition(new ExponentialDistribution(4)) { Batch = new BatchDefinition(3) }, RoutingDefinition.None)));
        Assert.Equal([ModelParameterField.QueueCapacity],
            ModelParameter.FieldsFor(new QueueNodeDefinition("c", new QueueDefinition(5), RoutingDefinition.None)));
        Assert.Empty(ModelParameter.FieldsFor(new QueueNodeDefinition("c", new QueueDefinition(), RoutingDefinition.None)));
        Assert.Equal([ModelParameterField.TransporterCount],
            ModelParameter.FieldsFor(new TransporterPoolNodeDefinition("t", new TransporterPoolDefinition(2, 1))));
        Assert.Equal([ModelParameterField.ArrivalMean], ModelParameter.FieldsFor(new SourceNodeDefinition("e",
            new SourceDefinition(0, new ExponentialDistribution(5), 10), RoutingDefinition.None)));
        Assert.Empty(ModelParameter.FieldsFor(new SourceNodeDefinition("e",
            new SourceDefinition(0, new UniformDistribution(1, 5), 10), RoutingDefinition.None)));
        // A shifted exponential has a mean of location + mean: "intervalo medio" would be ambiguous.
        Assert.Empty(ModelParameter.FieldsFor(new SourceNodeDefinition("e",
            new SourceDefinition(0, new ExponentialDistribution(5) { Location = 2 }, 10), RoutingDefinition.None)));
        Assert.Empty(ModelParameter.FieldsFor(new SourceNodeDefinition("e",
            new SourceDefinition(0, new ParametricDistribution(DistributionFamily.Gamma, 0, 2, 3), 10), RoutingDefinition.None)));
    }

    [Fact]
    public void ArrivalParameterRefusesAShiftedExponential()
    {
        var project = Line() with { Parameters = [new ModelParameter("llegadas", "entrada", ModelParameterField.ArrivalMean)] };
        var shifted = project.Network.WithNodes(project.Network.Nodes.Select(node => node is SourceNodeDefinition source
            ? source with { Source = source.Source with { ArrivalInterval = new ExponentialDistribution(2) { Location = 1 } } }
            : node));
        var error = Assert.Throws<ArgumentException>(() => (project with { Network = shifted }).Validate());
        Assert.Contains("sin ubicación", error.Message);
    }

    [Fact]
    public void NewPropertiesChangeTheirElementAndVariantsKeepTheDistribution()
    {
        var project = Line() with
        {
            Parameters =
            [
                new ModelParameter("puestos", "maquina", ModelParameterField.MachineCapacity),
                new ModelParameter("hueco", "cola", ModelParameterField.QueueCapacity),
                new ModelParameter("llegadas", "entrada", ModelParameterField.ArrivalMean)
            ]
        };
        project.Validate();
        Assert.Equal(1, project.GetParameterValue("puestos"));
        Assert.Equal(3, project.GetParameterValue("hueco"));
        Assert.Equal(2, project.GetParameterValue("llegadas"));

        var variant = new ModelScenario("Más", new Dictionary<string, double> { ["puestos"] = 3, ["hueco"] = 8, ["llegadas"] = 4 })
            .Materialize(project);
        Assert.Equal(3, ((ProcessorNodeDefinition)variant.Network.Nodes[2]).Processor.Capacity);
        Assert.Equal(8, ((QueueNodeDefinition)variant.Network.Nodes[1]).Queue.Capacity);
        Assert.Equal(new ExponentialDistribution(4), ((SourceNodeDefinition)variant.Network.Nodes[0]).Source.ArrivalInterval);
    }

    [Theory]
    [InlineData(ModelParameterField.MachineCapacity, 1.5)]
    [InlineData(ModelParameterField.MachineCapacity, 0)]
    [InlineData(ModelParameterField.QueueCapacity, 0)]
    [InlineData(ModelParameterField.ArrivalMean, 0)]
    public void WholeAndPositiveValuesAreChecked(ModelParameterField field, double value)
    {
        var node = field switch
        {
            ModelParameterField.QueueCapacity => "cola",
            ModelParameterField.ArrivalMean => "entrada",
            _ => "maquina"
        };
        var project = Line() with { Parameters = [new ModelParameter("p", node, field)] };
        var variant = new ModelScenario("Mala", new Dictionary<string, double> { ["p"] = value });
        Assert.Throws<ArgumentException>(() => (project with { Variants = [variant] }).Validate());
    }

    [Fact]
    public async Task AFreeValueFeedsExpressionsAndVariantsChangeIt()
    {
        var editor = new EditorDocument(Line());
        editor.AddFreeParameter("factor", 2);
        editor.ReplaceNode(((ProcessorNodeDefinition)editor.Current.Network.Nodes[2]) with
        {
            Processor = new ProcessorDefinition(new ExpressionDistribution("parametro.factor"))
        });
        Assert.Equal(2, editor.Current.GetParameterValue("factor"));
        Assert.Equal(new GlobalValue("factor", 2), Assert.Single(editor.Current.Network.Globals));

        editor.SetParameterValue("factor", -1);
        Assert.Equal(-1, editor.Current.GetParameterValue("factor"));
        editor.SetParameterValue("factor", 3);

        var fast = new ModelScenario("Rápida", new Dictionary<string, double> { ["factor"] = 1 }).Materialize(editor.Current);
        Assert.Equal(1, fast.GetParameterValue("factor"));
        var slow = await new ProjectRunner().RunAsync(editor.Current);
        var quick = await new ProjectRunner().RunAsync(fast);
        Assert.True(quick.Snapshot.Statistics.MeanCompletedTimeInSystem < slow.Snapshot.Statistics.MeanCompletedTimeInSystem);
    }

    [Fact]
    public void AFreeValueUsedByAnExpressionCannotBeRemovedOrRenamed()
    {
        var editor = new EditorDocument(Line());
        editor.AddFreeParameter("factor", 2);
        editor.ReplaceNode(((ProcessorNodeDefinition)editor.Current.Network.Nodes[2]) with
        {
            Processor = new ProcessorDefinition(new ExpressionDistribution("parametro.factor * 2"))
        });
        var before = editor.Current;

        var removal = Assert.Throws<ArgumentException>(() => editor.RemoveParameter("factor"));
        Assert.Contains("se usa en una expresión", removal.Message);
        Assert.Contains("maquina", removal.Message);
        Assert.Throws<ArgumentException>(() => editor.UpdateParameter("factor", "otro", null, null));
        Assert.Same(before, editor.Current);

        editor.UpdateParameter("factor", "FACTOR", null, null);
        Assert.Equal("FACTOR", Assert.Single(editor.Current.Network.Globals).Name);
    }

    [Fact]
    public void RemovingAnUnusedFreeValueRemovesItsGlobalAndUndoRestoresIt()
    {
        var editor = new EditorDocument(Line());
        editor.AddFreeParameter("costo", 12.5);
        editor.UpdateParameter("costo", "costo_hora", "Costo por hora", null);
        Assert.Equal("costo_hora", Assert.Single(editor.Current.Network.Globals).Name);
        Assert.Equal("costo_hora", Assert.Single(editor.Current.Parameters).NodeId);

        editor.RemoveParameter("costo_hora");
        Assert.Empty(editor.Current.Network.Globals);
        Assert.Empty(editor.Current.Parameters);
        Assert.True(editor.Undo());
        Assert.Equal(new GlobalValue("costo_hora", 12.5), Assert.Single(editor.Current.Network.Globals));
    }

    [Theory]
    [InlineData("con espacio")]
    [InlineData("tiempo")]
    [InlineData("2x")]
    public void FreeValuesNeedANameExpressionsCanRead(string name)
    {
        var editor = new EditorDocument(Line());
        Assert.Throws<ArgumentException>(() => editor.AddFreeParameter(name, 1));
        Assert.Empty(editor.Current.Network.Globals);
    }

    [Fact]
    public void AFreeValueCannotTakeTheNameOfAnotherParameter()
    {
        var editor = new EditorDocument(Line());
        editor.ExposeParameter("Puestos", "maquina", ModelParameterField.MachineCapacity);
        Assert.Throws<ArgumentException>(() => editor.AddFreeParameter("puestos", 1));
    }

    [Fact]
    public void RemovingTheElementKeepsFreeValuesNamedLikeIt()
    {
        var editor = new EditorDocument(Line());
        editor.AddFreeParameter("salida", 1);
        editor.ExposeParameter("hueco", "cola", ModelParameterField.QueueCapacity);
        editor.RemoveNode("salida");
        Assert.Equal(["salida", "hueco"], editor.Current.Parameters.Select(parameter => parameter.Name));
        editor.RemoveNode("cola");
        Assert.Equal("salida", Assert.Single(editor.Current.Parameters).Name);
    }

    private static SimulationProject Line() => new("Línea", new NetworkDefinition(
        new SourceNodeDefinition("entrada", new SourceDefinition(0, new ExponentialDistribution(2), 20), RoutingDefinition.To("cola")),
        new QueueNodeDefinition("cola", new QueueDefinition(3), RoutingDefinition.To("maquina")),
        new ProcessorNodeDefinition("maquina", new ProcessorDefinition(1.5), RoutingDefinition.To("salida")),
        new SinkNodeDefinition("salida")), new RunSettings(200));
}
