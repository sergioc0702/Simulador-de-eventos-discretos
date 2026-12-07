using System.Collections.Immutable;
using Simulador.Model;

namespace Simulador.Desktop.ViewModels;

public sealed partial class InspectorViewModel
{
    private ImmutableArray<ConveyorCheckpoint> _beltCheckpoints = [];
    public IReadOnlyList<ConveyorCheckpoint> BeltCheckpoints => _beltCheckpoints;
    public string BeltPointsCaption => _beltCheckpoints.IsEmpty ? "Puntos en la cinta…" : $"Puntos en la cinta… ({_beltCheckpoints.Length})";

    internal void SetBeltCheckpoints(IEnumerable<ConveyorCheckpoint> points)
    {
        var next = points.ToImmutableArray();
        if (_beltCheckpoints.SequenceEqual(next)) return;
        Edit(ref _beltCheckpoints, next, nameof(BeltCheckpoints));
        Raise(nameof(BeltPointsCaption));
        Raise(nameof(BeltSummary));
    }
}
