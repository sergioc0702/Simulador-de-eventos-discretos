using Simulador.Application.Editing;
using Xunit;

namespace Simulador.Application.Tests;

public sealed class CalibratedPlanTests
{
    [Fact]
    public void Calibration_matches_a_second_known_distance_without_moving_nodes()
    {
        var editor = EditorDocument.New();
        var layout = editor.Current.Layout;
        var background = new PlanBackground([1, 2, 3], 1000, 600, .02);
        editor.SetPlan(new PlantPlan(background));
        var calibrated = background.Calibrate(new(2, 2), new(6, 5), 10);
        editor.SetPlan(new PlantPlan(calibrated));
        Assert.Equal(.04, calibrated.MetresPerPixel, 10);
        Assert.Equal(20, PlantPlan.Distance(new(0, 0), new(500 * calibrated.MetresPerPixel, 0)));
        Assert.Same(layout, editor.Current.Layout);
        Assert.True(editor.Undo());
        Assert.Same(background, editor.Current.Plan?.Background);
        Assert.True(editor.Redo());
        Assert.Same(calibrated, editor.Current.Plan?.Background);
        Assert.Throws<ArgumentException>(() => calibrated.Calibrate(new(1, 1), new(1, 1), 10));
        Assert.Throws<ArgumentException>(() => calibrated.Calibrate(new(1, 1), new(99, 1), 10));
    }
}
