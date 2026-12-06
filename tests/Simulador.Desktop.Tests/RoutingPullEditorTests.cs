using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Simulador.Engine;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class RoutingPullEditorTests
{
    [Fact]
    public void ShowsNewRulesAndSavesAnExpressionEdit()
    {
        var view = Machine();
        Assert.Equal(new[] { "Primer destino libre", "Al azar entre los libres", "Según expresión" },
            view.Inspector.RoutingOptions.TakeLast(3).Select(option => option.Label));
        SetRouting(view, RoutingRule.ByExpression);
        view.ApplyCommand.Execute(null);
        Assert.True(view.IsError);
        Assert.Contains("Número de conexión: escribe una expresión que dé un número entre 1 y 1.", view.Status);
        view.Inspector.RoutingExpression = "1";
        view.ApplyCommand.Execute(null);
        Assert.False(view.IsError, view.Status);
        view.Inspector.RoutingExpression = "pieza.tipo";
        view.ApplyCommand.Execute(null);
        Assert.False(view.IsError, view.Status);
        Assert.Equal("pieza.tipo", Saved(view).Routing.Expression?.Text);
    }

    [Fact]
    public void PullCanBeEnabledDisabledAndUndone()
    {
        var view = Machine();
        SetRouting(view, RoutingRule.FirstAvailable);
        view.Inspector.Pulls = true;
        SetPull(view, PullRule.HighestPriority);
        view.ApplyCommand.Execute(null);
        Assert.False(view.IsError, view.Status);
        Assert.Equal(PullRule.HighestPriority, Saved(view).Pull?.Rule);
        SetRouting(view, RoutingRule.RandomAvailable);
        view.Inspector.Pulls = false;
        view.ApplyCommand.Execute(null);
        Assert.Null(Saved(view).Pull);
        view.UndoCommand.Execute(null);
        Assert.Equal(RoutingRule.FirstAvailable, Saved(view).Routing.Rule);
        Assert.Equal(PullRule.HighestPriority, Saved(view).Pull?.Rule);
    }

    [Fact]
    public void PullExpressionRequiresAValue()
    {
        var view = Machine();
        view.Inspector.Pulls = true;
        SetPull(view, PullRule.ByExpression);
        Assert.True(view.Inspector.ShowPullValue);
        view.ApplyCommand.Execute(null);
        Assert.True(view.IsError);
        Assert.Contains("Valor para jalar", view.Status);
        view.Inspector.PullValue = "pieza.tipo";
        view.Inspector.PullRequirement = "pieza.tipo = 1";
        view.ApplyCommand.Execute(null);
        Assert.False(view.IsError, view.Status);
        Assert.Equal("pieza.tipo", Saved(view).Pull?.Value?.Text);
        Assert.Equal("pieza.tipo = 1", Saved(view).Pull?.Requirement?.Text);
    }

    [Theory]
    [InlineData(FlowNodeKind.Source, false)]
    [InlineData(FlowNodeKind.Sink, false)]
    [InlineData(FlowNodeKind.Assign, false)]
    [InlineData(FlowNodeKind.Queue, true)]
    [InlineData(FlowNodeKind.Processor, true)]
    [InlineData(FlowNodeKind.Storage, true)]
    public void OnlyReceivingEquipmentShowsPull(FlowNodeKind kind, bool shown)
    {
        var view = Machine();
        view.AddNode(kind, new(15, 10));
        Assert.False(view.IsError, view.Status);
        Assert.Equal(shown, view.Inspector.ShowPull);
    }

    [Fact]
    public void RemovingAConnectionRenumbersTheRemainingConnections()
    {
        var view = Machine();
        view.AddNode(FlowNodeKind.Sink, new(25, 20));
        var extra = view.SelectedNodeId!;
        view.Connect("maquina", extra);
        Assert.True(view.SelectNode("maquina"));
        SetRouting(view, RoutingRule.ByExpression);
        view.Inspector.RoutingExpression = "2";
        view.ApplyCommand.Execute(null);
        Assert.Equal(new[] { 1, 2 }, view.Inspector.Routes.Select(route => route.Number));
        view.Inspector.SelectedRoute = view.Inspector.Routes[0];
        view.Inspector.RemoveSelectedRoute();
        Assert.Equal(1, Assert.Single(view.Inspector.Routes).Number);
        view.ApplyCommand.Execute(null);
        Assert.False(view.IsError, view.Status);
        Assert.Equal(extra, Assert.Single(Saved(view).Routing.Routes).TargetId);
        var run = new NetworkRun(view.Project.Network);
        var error = Assert.Throws<InvalidOperationException>(() => run.RunUntil(10));
        Assert.Contains("debe ser un número de conexión entero entre 1 y 1", error.Message);
    }

    private static MainViewModel Machine()
    {
        var view = new MainViewModel(new Dialogs(), TestServices.Projects());
        Assert.True(view.SelectNode("maquina"));
        return view;
    }

    private static FlowNodeDefinition Saved(MainViewModel view) => view.Project.Network.Nodes.Single(node => node.Id == "maquina");
    private static void SetRouting(MainViewModel view, RoutingRule rule) => view.Inspector.RoutingChoice = view.Inspector.RoutingOptions.Single(option => option.Value == rule);
    private static void SetPull(MainViewModel view, PullRule rule) => view.Inspector.PullChoice = view.Inspector.PullOptions.Single(option => option.Value == rule);

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Discard;
    }
}
