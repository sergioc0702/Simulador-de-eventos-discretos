using Simulador.Application.Editing;
using Simulador.Model;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class ProcessResourceEditsTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Editing_a_resource_protects_the_units_required_by_tokens(bool remove)
    {
        var resource = new ResourceNodeDefinition("molde", new ResourceDefinition(3));
        var project = new SimulationProject("Molde", new NetworkDefinition(resource), new RunSettings())
        {
            ProcessFlows = [new("turno", 0, [new TakeResource("molde", 2), new ReturnResource("molde")])]
        };
        var editor = new EditorDocument(project);
        var old = editor.Current;
        var error = Assert.Throws<ArgumentException>(() =>
        {
            if (remove) editor.RemoveNode("molde");
            else editor.ReplaceNode(resource with { Resource = new ResourceDefinition(1) });
        });
        Assert.Contains("turno", error.Message);
        Assert.Same(old, editor.Current);
        Assert.False(editor.CanUndo);
        editor.ReplaceNode(resource with { Resource = new ResourceDefinition(2) });
        editor.Current.Validate();
        editor.SetProcessFlows([]);
        editor.RemoveNode("molde");
        Assert.Empty(editor.Current.Network.Nodes);
    }
}
