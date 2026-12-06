namespace Simulador.Engine.Statistics;

/// <summary>Accumulates intervals in one state. Reads include the unfinished tail without mutation.</summary>
internal struct StateDuration
{
    private double _startedAt;
    private double _completedTime;
    internal bool IsActive { get; private set; }
    internal readonly double StartedAt => _startedAt;

    internal StateDuration(bool initiallyActive)
    {
        IsActive = initiallyActive;
        _startedAt = 0;
        _completedTime = 0;
    }

    internal void Set(double time, bool active)
    {
        if (active == IsActive) return;
        if (IsActive) _completedTime += time - _startedAt;
        IsActive = active;
        _startedAt = time;
    }

    internal readonly double TimeAt(double time) => _completedTime + (IsActive ? time - _startedAt : 0);
}
