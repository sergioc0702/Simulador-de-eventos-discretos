using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Model;

// Headless editing workload; this does not measure WPF drawing or simulation events.
Exercise(CreateEditor(200));
var editor = CreateEditor(5000);
var baseline = GC.GetTotalMemory(forceFullCollection: true);
var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
var clock = Stopwatch.StartNew();
Exercise(editor);
clock.Stop();
var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
var retained = GC.GetTotalMemory(forceFullCollection: true);
GC.KeepAlive(editor);
Console.WriteLine(JsonSerializer.Serialize(new
{
    Scenario = "G1: copy/paste/move/delete group, undo/redo",
    Nodes = 5000,
    GroupSize = 2500,
    Mutations = 12,
    ElapsedMilliseconds = clock.Elapsed.TotalMilliseconds,
    AllocatedBytesOnThread = allocated,
    ManagedBytesBefore = baseline,
    ManagedBytesAfter = retained,
    ManagedBytesDifference = retained - baseline,
    UndoCount = editor.UndoCount,
    RedoCount = editor.RedoCount,
    Framework = RuntimeInformation.FrameworkDescription,
    OS = RuntimeInformation.OSDescription,
    Architecture = RuntimeInformation.ProcessArchitecture.ToString(),
    Processor = Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER"),
    Notes = "Release; 200-node warmup; 5000-node initial model; retains three redo entries at end. GC samples are approximate managed memory, not working set or a maximum."
}));

static EditorDocument CreateEditor(int count) => new(new("Group benchmark", new NetworkDefinition(
    Enumerable.Range(0, count).Select(index => (FlowNodeDefinition)new SinkNodeDefinition($"out_{index}")).ToArray()), new RunSettings(1)));

static void Exercise(EditorDocument editor)
{
    var originalIds = editor.Current.Network.Nodes.Select(node => node.Id).ToArray();
    var fragment = editor.CopyNodes(originalIds.Where((_, index) => index % 2 == 0));
    var pasted = editor.Paste(fragment, new(20, 20));
    editor.MoveNodes(pasted.ToDictionary(id => id, id => new NodePosition(editor.Current.Layout!.Positions[id].X + 10, editor.Current.Layout.Positions[id].Y + 10)));
    editor.RemoveNodes(pasted);
    for (var i = 0; i < 3; i++) if (!editor.Undo()) throw new InvalidOperationException("Undo incompleto.");
    for (var i = 0; i < 3; i++) if (!editor.Redo()) throw new InvalidOperationException("Redo incompleto.");
    for (var i = 0; i < 3; i++) if (!editor.Undo()) throw new InvalidOperationException("Undo final incompleto.");
    if (editor.IsDirty || editor.UndoCount != 0 || editor.RedoCount != 3 || !originalIds.SequenceEqual(editor.Current.Network.Nodes.Select(node => node.Id)))
        throw new InvalidOperationException("El escenario no restauró el modelo original.");
}
