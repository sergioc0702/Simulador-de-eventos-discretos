using System.Windows.Media;
using Simulador.Application;

namespace Simulador.Desktop.Rendering;

public sealed partial class SceneModelBuilder
{
    private static readonly Color Steel = Color.FromRgb(67, 83, 96), Frame = Color.FromRgb(31, 47, 58),
        Turquoise = Color.FromRgb(0, 151, 150), Safety = Color.FromRgb(255, 178, 24),
        Enamel = Color.FromRgb(234, 241, 242), Glass = Color.FromRgb(63, 124, 143),
        Timber = Color.FromRgb(177, 119, 67), Cardboard = Color.FromRgb(217, 159, 98);

    // Horizontal dimensions are fractions of the simulation footprint. Heights are in metres.
    private static double IndustrialStation(Builder b, ModelSlot slot, string id, NodePosition at, double width, double depth)
    {
        void Block(Color color, double x, double y, double z, double w, double d, double h) =>
            b.Box(Paint(color), id, at.X + x * width, at.Y + y * depth, z, w * width, d * depth, h, 0);
        if (slot == ModelSlot.Sink)
        {
            foreach (double y in new[] { -.38, 0, .38 }) Block(Timber, 0, y, 0, .98, .12, .14);
            for (int i = -3; i <= 3; i++) Block(Cardboard, i * .14, 0, .14, .12, .98, .06);
            for (int row = 0; row < 2; row++)
                for (int col = -1; col <= 1; col++)
                {
                    var x = col * .31;
                    var y = row * .46 - .23;
                    Block(Cardboard, x, y, .2, .298, .448, .56);
                    Block(Timber, x, y, .76, .042, .448, .012);
                    if (row == 1) Block(Enamel, x + .06, .456, .39, .094, .008, .17);
                }
            return .772;
        }
        foreach (var side in new[] { -1, 1 })
        {
            foreach (var end in new[] { -1, 1 })
            {
                Block(Frame, end * .395, side * .385, 0, .078, .09, .08);
                Block(Steel, end * .395, side * .385, .08, .046, .06, .58);
            }
            Block(Steel, 0, side * .435, .61, .99, .06, .18);
            Block(Safety, 0, side * .468, .7, .97, .012, .045);
        }
        if (slot == ModelSlot.Queue)
        {
            for (int i = 0; i < 16; i++)
            {
                var x = (i - 7.5) * .061;
                Block(ScenePalette.Leg, x, 0, .68, .053, .81, .105);
                Block(ScenePalette.Shelf, x, 0, .785, .037, .81, .025);
            }
            return .81;
        }
        Block(Frame, 0, 0, .67, .99, .81, .14);
        if (slot == ModelSlot.Source)
        {
            // Stepped feeder with open throat and a safety rim.
            for (int i = 0; i < 4; i++)
            {
                var span = .34 + i * .12;
                Block(i == 3 ? Turquoise : Steel, -.12, 0, .81 + .15 * i, span, span, .15);
            }
            Block(Frame, -.12, 0, 1.41, .61, .61, .01);
            foreach (var sign in new[] { -1, 1 })
            {
                Block(Safety, -.12, .34 * sign, 1.41, .72, .04, .08);
                Block(Safety, -.12 + .34 * sign, 0, 1.41, .04, .64, .08);
            }
            return 1.49;
        }
        Block(Enamel, 0, 0, .09, .85, .85, .56);
        Block(Turquoise, 0, .43, .15, .77, .015, .35);
        Block(Enamel, 0, 0, .81, .84, .86, 1.05);
        Block(Frame, 0, 0, 1.86, .88, .9, .055);
        Block(Enamel, 0, 0, 1.915, .9, .92, .085);
        foreach (var side in new[] { -1, 1 })
        {
            Block(Frame, -.08, .436 * side, .92, .58, .02, .83);
            foreach (var pane in new[] { -.22, .06 })
            {
                Block(Glass, pane, .451 * side, .98, .251, .013, .71);
                Block(ScenePalette.Leg, pane, .46 * side, 1.56, .25, .006, .045);
            }
            Block(Frame, side * .425, 0, .81, .014, .65, .72);
            Block(Glass, side * .435, 0, 1.18, .01, .57, .29);
        }
        Block(Steel, .311, .46, 1.05, .14, .06, .56);
        Block(Turquoise, .311, .493, 1.27, .11, .008, .27);
        Block(Safety, .29, .493, 1.12, .042, .01, .09);
        return 2;
    }

    private static void MobileUnit(Builder b, SceneObject unit)
    {
        var radians = unit.Angle * Math.PI / 180;
        var (sin, cos) = Math.SinCos(radians);
        void Part(Color color, double x, double y, double z, double w, double d, double h) =>
            b.Box(Paint(color), unit.NodeId, unit.X + cos * x - sin * y, unit.Y + sin * x + cos * y, unit.Z + z, w, d, h, unit.Angle);
        if (unit.Kind == SceneKind.Vehicle)
        {
            Part(Frame, 0, 0, .06, 1.14, .76, .22);
            Part(Safety, 0, 0, .2, 1.2, .8, .19);
            Part(Steel, 0, 0, .39, .91, .66, .06);
            Part(Turquoise, .598, 0, .22, .016, .36, .1);
            foreach (var y in new[] { -.39, .39 })
                foreach (var x in new[] { -.36, .36 }) Part(Frame, x, y, 0, .19, .05, .17);
            return;
        }
        foreach (var y in new[] { -.105, .105 })
        {
            Part(Frame, .04, y, 0, .29, .155, .13);
            Part(Steel, 0, y, .13, .19, .155, .66);
            Part(Steel, 0, y * 2, .81, .16, .105, .55);
        }
        Part(Safety, 0, 0, .79, .29, .32, .6);
        Part(Enamel, 0, 0, .99, .3, .33, .065);
        Part(Timber, 0, 0, 1.39, .21, .22, .21);
        Part(Enamel, .015, 0, 1.59, .29, .28, .11);
    }
}
