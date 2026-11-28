namespace Simulador.Application.Editing;

internal sealed class EditorHistory
{
    private sealed record Entry(EditorChange Change, long BeforeRevision, long AfterRevision);
    private readonly int _capacity;
    private readonly LinkedList<Entry> _undo = new();
    private readonly LinkedList<Entry> _redo = new();
    private long _revision, _nextRevision, _savedRevision;

    public EditorHistory(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _capacity = capacity;
    }

    public int UndoCount => _undo.Count;
    public int RedoCount => _redo.Count;
    public bool IsDirty => _revision != _savedRevision;
    public void MarkSaved() => _savedRevision = _revision;

    public SimulationProject Execute(SimulationProject current, EditorChange change)
    {
        var next = change.Apply(current, forward: true);
        var revision = checked(_nextRevision + 1);
        _undo.AddLast(new Entry(change, _revision, revision));
        if (_undo.Count > _capacity) _undo.RemoveFirst();
        _redo.Clear();
        _revision = _nextRevision = revision;
        return next;
    }

    public SimulationProject Undo(SimulationProject current)
    {
        if (_undo.Last is not { } entry) return current;
        var previous = entry.Value.Change.Apply(current, forward: false);
        _undo.RemoveLast();
        _redo.AddLast(entry);
        _revision = entry.Value.BeforeRevision;
        return previous;
    }

    public SimulationProject Redo(SimulationProject current)
    {
        if (_redo.Last is not { } entry) return current;
        var next = entry.Value.Change.Apply(current, forward: true);
        _redo.RemoveLast();
        _undo.AddLast(entry);
        _revision = entry.Value.AfterRevision;
        return next;
    }
}
