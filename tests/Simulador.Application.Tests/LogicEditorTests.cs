using System.Globalization;
using Simulador.Application.Analysis;
using Simulador.Application.Editing;
using Simulador.Application.Execution;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class LogicEditorTests
{
    private static EditorDocument Line() => new(new SimulationProject("Lógica", new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 1, 10), RoutingDefinition.To("salida")),
            new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("salida")),
            new SinkNodeDefinition("salida")),
        new RunSettings(40)));

    private static FlowNodeDefinition Node(EditorDocument editor, string id) => editor.Current.Network.Nodes.Single(node => node.Id == id);

    /// <summary>Two cards between «tomar» and «soltar», arrivals 0–9 and a 3 s machine (see the engine's tests): 0.7 of the cards in use.</summary>
    private static SimulationProject Cards(RunSettings? run = null) => new("Tarjetas", new NetworkDefinition(
            new SourceNodeDefinition("entrada", new SourceDefinition(0, 1, 10), RoutingDefinition.To("tomar")),
            new AcquireNodeDefinition("tomar", new AcquireDefinition("tarjetas"), RoutingDefinition.To("cola")),
            new QueueNodeDefinition("cola", new QueueDefinition(), RoutingDefinition.To("maquina")),
            new ProcessorNodeDefinition("maquina", new ProcessorDefinition(3), RoutingDefinition.To("soltar")),
            new ReleaseNodeDefinition("soltar", new ReleaseDefinition("tarjetas"), RoutingDefinition.To("salida")),
            new ResourceNodeDefinition("tarjetas", new ResourceDefinition(2)),
            new SinkNodeDefinition("salida")),
        run ?? new RunSettings(40));

    [Fact]
    public void New_blocks_get_their_names_and_starting_settings()
    {
        var editor = Line();
        Assert.Equal("asignar_1", editor.AddNode(FlowNodeKind.Assign, new NodePosition(10, 10)));
        Assert.Equal("esperar_1", editor.AddNode(FlowNodeKind.Wait, new NodePosition(12, 10)));
        Assert.Equal("sincronizar_1", editor.AddNode(FlowNodeKind.Synchronize, new NodePosition(14, 10)));
        // Without a resource yet, take and release name none.
        Assert.Equal("tomar_1", editor.AddNode(FlowNodeKind.Acquire, new NodePosition(16, 10)));
        Assert.Equal("recurso_1", editor.AddNode(FlowNodeKind.Resource, new NodePosition(18, 10)));
        Assert.Equal("soltar_1", editor.AddNode(FlowNodeKind.Release, new NodePosition(20, 10)));

        Assert.Equal(new AssignDefinition(), ((AssignNodeDefinition)Node(editor, "asignar_1")).Assign);
        Assert.Equal(new WaitDefinition(WaitRule.UntilBelow, 5), ((WaitNodeDefinition)Node(editor, "esperar_1")).Wait);
        Assert.Equal(new SynchronizeDefinition(), ((SynchronizeNodeDefinition)Node(editor, "sincronizar_1")).Synchronize);
        Assert.Equal(new AcquireDefinition(""), ((AcquireNodeDefinition)Node(editor, "tomar_1")).Acquire);
        Assert.Equal(new ResourceDefinition(1), ((ResourceNodeDefinition)Node(editor, "recurso_1")).Resource);
        // The release block added after the resource uses it.
        Assert.Equal(new ReleaseDefinition("recurso_1"), ((ReleaseNodeDefinition)Node(editor, "soltar_1")).Release);

        Assert.Equal((1.5, 1.5), PlantGeometry.Footprint(Node(editor, "asignar_1")));
        Assert.Equal((1.5, 1.5), PlantGeometry.Footprint(Node(editor, "soltar_1")));
        Assert.Equal((3, 1.5), PlantGeometry.Footprint(Node(editor, "recurso_1")));
    }

    [Fact]
    public void Validation_names_what_each_block_is_missing_in_spanish()
    {
        var editor = Line();
        var wait = editor.AddNode(FlowNodeKind.Wait, new NodePosition(10, 10));
        var take = editor.AddNode(FlowNodeKind.Acquire, new NodePosition(12, 10));
        var meet = editor.AddNode(FlowNodeKind.Synchronize, new NodePosition(14, 10));
        foreach (var id in new[] { wait, take, meet }) editor.Connect(id, "salida");
        editor.Connect("entrada", meet);
        var errors = editor.Validate();
        Assert.Contains($"{wait}: elige qué elemento vigila.", errors);
        Assert.Contains($"{take}: elige el recurso del que toma unidades.", errors);
        Assert.Contains($"{meet}: necesita al menos dos entradas; une otra conexión a él.", errors);

        editor.ReplaceNode((WaitNodeDefinition)Node(editor, wait) with { Wait = new WaitDefinition(WaitRule.UntilBelow, 2, "salida") });
        editor.ReplaceNode((AcquireNodeDefinition)Node(editor, take) with { Acquire = new AcquireDefinition("cola") });
        editor.ReplaceNode((SynchronizeNodeDefinition)Node(editor, meet) with { Synchronize = new SynchronizeDefinition("orden") });
        errors = editor.Validate();
        Assert.Contains($"{wait}: «salida» no guarda piezas; vigila una cola, una máquina u otro elemento que las tenga.", errors);
        Assert.Contains($"{take}: «cola» no es un recurso.", errors);
        Assert.Contains($"{meet}: ninguna entrada ni bloque Asignar fija el atributo «orden».", errors);

        var resource = editor.AddNode(FlowNodeKind.Resource, new NodePosition(16, 10));
        editor.ReplaceNode((AcquireNodeDefinition)Node(editor, take) with { Acquire = new AcquireDefinition(resource, 3) });
        Assert.Contains($"{take}: toma 3 unidades y «{resource}» solo tiene 1.", editor.Validate());
    }

    [Fact]
    public void An_attribute_set_by_an_assign_block_is_given()
    {
        var editor = Line();
        var assign = editor.AddNode(FlowNodeKind.Assign, new NodePosition(10, 10));
        editor.ReplaceNode((SourceNodeDefinition)Node(editor, "entrada") with { Routing = RoutingDefinition.To(assign) });
        editor.ReplaceNode(new AssignNodeDefinition(assign, new AssignDefinition { Changes = [new AttributeChange("peso", ChangeOperation.Set, 2)] },
            new RoutingDefinition(RoutingRule.ByAttribute, new RouteDefinition("cola") { Condition = new AttributeCondition("peso", Comparison.Greater, 1) },
                new RouteDefinition("salida"))));
        Assert.Empty(editor.Validate());
        editor.ReplaceNode((QueueNodeDefinition)Node(editor, "cola") with { Routing = new RoutingDefinition(RoutingRule.ByAttribute,
            new RouteDefinition("salida") { Condition = new AttributeCondition("largo", Comparison.Greater, 1) }) });
        Assert.Contains("cola: ninguna entrada ni bloque Asignar fija el atributo «largo».", editor.Validate());
    }

    [Fact]
    public void Resources_take_no_connections_and_copies_keep_their_resource_when_copied_together()
    {
        var editor = new EditorDocument(Cards());
        var error = Assert.Throws<ArgumentException>(() => editor.Connect("cola", "tarjetas"));
        Assert.Equal("Los recursos no reciben piezas: elígelos en un bloque «Tomar recurso».", error.Message);
        Assert.Throws<ArgumentException>(() => editor.Connect("tarjetas", "cola"));

        var both = editor.Paste(editor.CopyNodes(["tomar", "tarjetas"]), new NodePosition(30, 30));
        Assert.Equal("tarjetas_copia", ((AcquireNodeDefinition)Node(editor, both[0])).Acquire.ResourceId);
        var alone = editor.Paste(editor.CopyNodes(["soltar"]), new NodePosition(30, 40));
        Assert.Equal("tarjetas", ((ReleaseNodeDefinition)Node(editor, alone[0])).Release.ResourceId);
    }

    [Fact]
    public async Task Results_series_csv_and_scenarios_measure_the_blocks()
    {
        var result = await new ProjectRunner().RunAsync(Cards());
        var experiment = result.Experiment!;
        var cards = experiment.Summary.Nodes.Single(node => node.Id == "tarjetas");
        Assert.Equal(0.7, cards.Utilization.Mean, 9);
        Assert.True(double.IsNaN(experiment.Summary.Nodes.Single(node => node.Id == "tomar").Utilization.Mean));

        var measures = experiment.Series!.Measures;
        Assert.Contains(new SeriesMeasure(SeriesKind.Content, "tomar"), measures);
        Assert.Contains(new SeriesMeasure(SeriesKind.Utilization, "tarjetas"), measures);
        Assert.DoesNotContain(new SeriesMeasure(SeriesKind.Content, "soltar"), measures);
        Assert.DoesNotContain(new SeriesMeasure(SeriesKind.Content, "tarjetas"), measures);

        var csv = ResultsCsv.Elements(experiment, CultureInfo.GetCultureInfo("es-ES"));
        Assert.Contains("tomar;Tomar recurso;", csv);
        Assert.Contains("soltar;Soltar recurso;", csv);
        // A resource moves no parts: no outputs.
        Assert.Contains("tarjetas;Recurso;;;", csv);

        var elements = ScenarioComparison.ElementMeasures([new Scenario("Base", experiment)]);
        Assert.Contains(new ScenarioMeasure(ScenarioMeasureKind.Utilization, "tarjetas"), elements);
        Assert.Contains(new ScenarioMeasure(ScenarioMeasureKind.Content, "tomar"), elements);
        Assert.Equal("Recurso", NodeKinds.Name(FlowNodeKind.Resource));
    }
}
