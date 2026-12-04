using Simulador.Application.Editing;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class AttributeTextTests
{
    [Fact]
    public void Types_are_a_number_a_name_and_an_optional_colour_and_priority()
    {
        Assert.Equal(
            [
                new EntityTypeDefinition(1, "Tornillo") { Color = TypeCatalogText.Palette["rojo"] },
                new EntityTypeDefinition(2, "Tuerca grande") { Color = "#1F6FB2", Priority = -1 },
                new EntityTypeDefinition(3, "Arandela") { Priority = 4 },
                new EntityTypeDefinition(4, "Verde")
            ],
            TypeCatalogText.Parse("2  Tuerca grande #1F6FB2 PRIORIDAD -1\r\n1 Tornillo Rojo\n\n3 Arandela prioridad 4; 4 Verde"));
        Assert.Empty(TypeCatalogText.Parse("  \n "));
    }

    [Fact]
    public void A_catalog_is_written_back_with_palette_names_where_they_fit()
    {
        var types = new[]
        {
            new EntityTypeDefinition(1, "Tornillo") { Color = TypeCatalogText.Palette["azul"].ToLowerInvariant(), Priority = 2 },
            new EntityTypeDefinition(5, "Tapa") { Color = "#123456" },
            new EntityTypeDefinition(7, "Caja")
        };
        var text = TypeCatalogText.Format(types);
        Assert.Equal(string.Join(Environment.NewLine, "1 Tornillo azul prioridad 2", "5 Tapa #123456", "7 Caja"), text);
        Assert.Equal(["Tornillo", "Tapa", "Caja"], TypeCatalogText.Parse(text).Select(type => type.Name));
        Assert.Equal(8, TypeCatalogText.Palette.Count);
        Assert.All(TypeCatalogText.Palette.Values, color => Assert.True(EntityTypeDefinition.IsColor(color)));
    }

    [Theory]
    [InlineData("Tornillo", "empieza con su número")]
    [InlineData("0 Tornillo", "empieza con su número")]
    [InlineData("1", "falta el nombre")]
    [InlineData("1 prioridad 2", "falta el nombre")]
    [InlineData("1 #123456", "falta el nombre")]
    [InlineData("1 Tornillo prioridad", "la prioridad es un entero")]
    [InlineData("1 Tornillo prioridad alta", "la prioridad es un entero")]
    [InlineData("1 Tornillo #12345G", "«#12345G» no es un color")]
    [InlineData("1 A; 1 B", "el tipo 1 está dos veces")]
    [InlineData("1 Tornillo; 2 TORNILLO", "dos tipos se llaman «TORNILLO»")]
    public void Catalog_mistakes_are_explained_with_the_field_label(string text, string expected)
    {
        var message = Assert.Throws<ArgumentException>(() => TypeCatalogText.Parse(text)).Message;
        Assert.StartsWith("Tipos de producto: ", message);
        Assert.Contains(expected, message);
    }

    [Fact]
    public void A_name_is_at_most_40_characters()
    {
        var message = Assert.Throws<ArgumentException>(() => TypeCatalogText.Parse("1 " + new string('x', 41))).Message;
        Assert.Contains("hasta 40 caracteres", message);
    }

    [Theory]
    [InlineData("peso > 10", "peso", Comparison.Greater, 10)]
    [InlineData("peso>=7,5", "peso", Comparison.GreaterOrEqual, 7.5)]
    [InlineData("largo ≥ 7.5", "largo", Comparison.GreaterOrEqual, 7.5)]
    [InlineData("largo <= 2", "largo", Comparison.LessOrEqual, 2)]
    [InlineData("largo ≤ 2", "largo", Comparison.LessOrEqual, 2)]
    [InlineData("lote < -1", "lote", Comparison.Less, -1)]
    [InlineData(" lote = 3 ", "lote", Comparison.Equal, 3)]
    [InlineData("lote == 3", "lote", Comparison.Equal, 3)]
    [InlineData("lote != 3", "lote", Comparison.NotEqual, 3)]
    [InlineData("lote <> 3", "lote", Comparison.NotEqual, 3)]
    [InlineData("lote ≠ 3", "lote", Comparison.NotEqual, 3)]
    [InlineData("tamaño_2 < 0.25", "tamaño_2", Comparison.Less, 0.25)]
    public void A_condition_is_an_attribute_an_operator_and_a_number(string text, string attribute, Comparison comparison, double value) =>
        Assert.Equal(new AttributeCondition(attribute, comparison, value), ConditionText.Parse(text));

    [Fact]
    public void An_empty_condition_means_otherwise_and_conditions_are_written_back()
    {
        Assert.Null(ConditionText.Parse("  "));
        Assert.Null(ConditionText.Format(null));
        Assert.Equal("peso ≥ 7.5", ConditionText.Format(new AttributeCondition("peso", Comparison.GreaterOrEqual, 7.5)));
        foreach (var comparison in Enum.GetValues<Comparison>())
        {
            var condition = new AttributeCondition("peso", comparison, 1.25);
            Assert.Equal(condition, ConditionText.Parse(ConditionText.Format(condition)!));
        }
    }

    [Theory]
    [InlineData("peso", "atributo, operador y número")]
    [InlineData("peso 10", "atributo, operador y número")]
    [InlineData("> 10", "atributo, operador y número")]
    [InlineData("1peso > 10", "«1peso» no es un nombre de atributo")]
    [InlineData("peso > diez", "«diez» no es un número")]
    [InlineData("peso > 1.000,5", "«1.000,5» no es un número")]
    [InlineData("peso >> 1", "«>>» no es un operador")]
    public void Condition_mistakes_are_explained(string text, string expected)
    {
        var message = Assert.Throws<ArgumentException>(() => ConditionText.Parse(text)).Message;
        Assert.StartsWith("Condición: ", message);
        Assert.Contains(expected, message);
    }

    [Fact]
    public void The_editor_keeps_the_catalog_through_other_changes_and_can_undo_it()
    {
        var editor = EditorDocument.New();
        var id = editor.AddNode(FlowNodeKind.Sink, new(10, 20));
        var types = new[] { new EntityTypeDefinition(1, "Tornillo") { Color = "#B03A2E" } };
        editor.SetTypes(types);
        Assert.Equal(types, editor.Current.Network.Types);
        editor.AddNode(FlowNodeKind.Queue, new(20, 20));
        editor.MoveNode(id, new(12, 20));
        editor.RemoveNode(id);
        Assert.Equal(types, editor.Current.Network.Types);
        var undos = editor.UndoCount;
        editor.SetTypes([.. types]);
        Assert.Equal(undos, editor.UndoCount);
        editor.Undo();
        editor.Undo();
        editor.Undo();
        Assert.Equal(types, editor.Current.Network.Types);
        editor.Undo();
        Assert.Empty(editor.Current.Network.Types);
        editor.Redo();
        Assert.Equal(types, editor.Current.Network.Types);
        Assert.ThrowsAny<ArgumentException>(() => editor.SetTypes([new EntityTypeDefinition(1, "A"), new EntityTypeDefinition(1, "B")]));
    }

    [Fact]
    public void The_editor_names_attributes_that_no_source_sets_in_Spanish()
    {
        var editor = EditorDocument.New();
        var source = editor.AddNode(FlowNodeKind.Source, new(0, 0));
        var machine = editor.AddNode(FlowNodeKind.Processor, new(10, 0));
        var sink = editor.AddNode(FlowNodeKind.Sink, new(20, 0));
        editor.Connect(source, machine);
        editor.Connect(source, sink);
        editor.Connect(machine, sink);
        var node = (SourceNodeDefinition)editor.Current.Network.Nodes.Single(item => item.Id == source);
        editor.ReplaceNode(node with
        {
            Source = node.Source with { Attributes = [new AttributeAssignment("peso", 1)] },
            Routing = new RoutingDefinition(RoutingRule.ByAttribute,
                new RouteDefinition(machine) { Condition = new AttributeCondition("pso", Comparison.Less, 2) }, new RouteDefinition(sink))
        });
        var processor = (ProcessorNodeDefinition)editor.Current.Network.Nodes.Single(item => item.Id == machine);
        editor.ReplaceNode(processor with { Processor = processor.Processor with { TimeAttribute = "largo" } });
        var errors = editor.Validate();
        Assert.Contains($"{source}: ninguna entrada ni bloque Asignar fija el atributo «pso».", errors);
        Assert.Contains($"{machine}: ninguna entrada ni bloque Asignar fija el atributo «largo».", errors);

        var routed = (SourceNodeDefinition)editor.Current.Network.Nodes.Single(item => item.Id == source);
        editor.ReplaceNode(routed with { Routing = new RoutingDefinition(RoutingRule.ByAttribute, new RouteDefinition(machine), new RouteDefinition(sink)) });
        Assert.Contains($"{source}: según atributo, solo una conexión puede quedar sin condición («en otro caso»).", editor.Validate());
    }
}
