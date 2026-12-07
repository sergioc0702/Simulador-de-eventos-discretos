using Simulador.Application.Editing;
using Simulador.Desktop.ViewModels;
using Simulador.Model;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class ProcessCanvasTests
{
    [Fact]
    public void Editing_and_reordering_cards_applies_one_undoable_change()
    {
        var editor = EditorDocument.New();
        var draft = new ProcessCanvasDraft(editor.Current);
        var flow = draft.AddFlow();
        flow.Name = "Turno";
        var first = flow.Add(new ProcessDelay(2));
        flow.Add(new ProcessDelay(3));
        flow.Cards.Move(0, 1);
        first.Value = "2,5";
        editor.SetProcessFlows(draft.Build());
        Assert.Equal(new ProcessActivity[] { new ProcessDelay(3), new ProcessDelay(2.5) }, editor.Current.ProcessFlows[0].Activities);
        Assert.True(editor.Undo());
        Assert.Empty(editor.Current.ProcessFlows);
        Assert.True(editor.Redo());
        var reopened = new ProcessCanvasDraft(editor.Current);
        Assert.Equal("Turno", Assert.Single(reopened.Flows).Name);
        reopened.Flows[0].Add(new CallProcess("ausente"));
        Assert.Throws<ArgumentException>(() => editor.SetProcessFlows(reopened.Build()));
        Assert.Equal(2, Assert.Single(editor.Current.ProcessFlows).Activities.Count);
    }
}
