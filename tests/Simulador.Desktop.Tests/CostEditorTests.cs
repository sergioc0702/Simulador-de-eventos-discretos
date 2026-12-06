using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class CostEditorTests
{
    [Fact]
    public void InspectorShowsOnlyRelevantRatesAndValidatesTheEditedField()
    {
        var view = new MainViewModel(new Dialogs(), TestServices.Projects());
        Assert.True(view.SelectNode("maquina"));
        Assert.Equal(new[] { "Por hora trabajando", "Por hora libre", "Por pieza procesada" },
            view.Inspector.CostFields.Select(field => field.Label));
        var working = view.Inspector.CostFields[0];
        working.Text = "-7";
        view.ApplyCommand.Execute(null);
        Assert.True(view.IsError);
        Assert.Contains("Por hora trabajando", view.Status);
        working.Text = "7,5";
        view.ApplyCommand.Execute(null);
        Assert.False(view.IsError, view.Status);
        Assert.Equal(7.5, view.Project.Network.Nodes.Single(node => node.Id == "maquina").Cost!.PerHourWorking);
        view.UndoCommand.Execute(null);
        Assert.Null(view.Project.Network.Nodes.Single(node => node.Id == "maquina").Cost);

        Assert.True(view.SelectNode("salida"));
        Assert.Equal("Por pieza terminada", Assert.Single(view.Inspector.CostFields).Label);
        view.AddNode(FlowNodeKind.Assign, new(15, 10));
        Assert.Empty(view.Inspector.CostFields);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Discard;
    }
}
