using Simulador.Application;
using Simulador.Engine;

namespace Simulador.Desktop.Rendering;

public sealed partial class SceneModelBuilder
{
    private readonly Dictionary<string, (MachinePreset Kind, NodePosition At)> _handlers = new(StringComparer.Ordinal);

    internal WorkMotion[] HandlerMotion(IReadOnlyList<WorkMotion>? work) =>
        _handlers.Count == 0 || work == null ? [] :
        work.Where(m => !m.SettingUp && _handlers.ContainsKey(m.NodeId)).ToArray();

    private Dictionary<string, (double X, double Y, double Z)> DrawHandlers(Builder builder,
        IReadOnlyList<SceneObject> objects, IReadOnlyList<WorkMotion>? work)
    {
        var loads = new Dictionary<string, (double, double, double)>(StringComparer.Ordinal);
        var occupied = objects.Where(o => o.Kind == SceneKind.Part).Select(o => o.NodeId).ToHashSet();
        var active = new Dictionary<string, WorkMotion>(StringComparer.Ordinal);
        if (work != null)
            foreach (var motion in work)
                if (!motion.SettingUp && _handlers.ContainsKey(motion.NodeId)) active[motion.NodeId] = motion;

        foreach (var (id, (kind, at)) in _handlers)
        {
            // Ease each local motion without introducing a second animation clock.
            var moving = active.TryGetValue(id, out var task);
            var stage = moving ? task.StageIndex : occupied.Contains(id) ? 2 : 0;
            var t = moving ? task.Progress : stage == 2 ? 1d : 0d;
            var progress = t * t * (3 - 2 * t);
            var travel = stage == 1 ? progress : stage == 2 ? 1d : 0d;
            var lift = stage == 0 ? progress : stage == 1 ? 1d : 1 - progress;
            loads[id] = new Equipment(builder, id, at).Move(kind, travel, lift);
        }
        return loads;
    }
}
