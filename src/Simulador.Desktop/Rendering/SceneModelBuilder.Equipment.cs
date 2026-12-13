using System.Windows.Media;
using Simulador.Application;
using Simulador.Model;

namespace Simulador.Desktop.Rendering;

public sealed partial class SceneModelBuilder
{
    // Static detail is batched by material. Every component keeps the station owner for picking.
    private static double? AddEquipment(Builder builder, FlowNodeDefinition node, NodePosition at)
    {
        var kit = new Equipment(builder, node.Id, at);
        if (node.Profile is { } profile)
        {
            kit.Flow(profile, node is ConveyorNodeDefinition c ? c.Conveyor.Length : 2, node.ValveClosed);
            return kit.Top;
        }
        switch (node)
        {
            case ProcessorNodeDefinition machine when MachineCatalog.Of(machine) is not MachinePreset.Simple:
                kit.Station(MachineCatalog.Of(machine));
                break;
            case OperatorPoolNodeDefinition or TransporterPoolNodeDefinition:
                kit.Base(node is TransporterPoolNodeDefinition);
                return PlantScene.Height(node);
            case ConveyorNodeDefinition belt:
                kit.Conveyor(belt.Conveyor.Length);
                break;
            case StorageNodeDefinition rack:
                kit.Rack(rack.Storage.Bays, rack.Storage.Levels);
                return PlantScene.Height(node);
            case AssignNodeDefinition or AcquireNodeDefinition or ReleaseNodeDefinition or SynchronizeNodeDefinition
                or WaitNodeDefinition or ResourceNodeDefinition or WaypointNodeDefinition:
                kit.Logic(NodeKinds.Of(node));
                // Waiting pieces rest on the deck, not on top of the gate or clock.
                return node is ResourceNodeDefinition or WaypointNodeDefinition ? kit.Top : .55;
            default:
                return null;
        }
        return kit.Top;
    }

    private sealed class Equipment(Builder builder, string id, NodePosition at)
    {
        // Dimensions in metres, relative to the footprint centre.
        private static readonly Color Orange = Color.FromRgb(245, 101, 24), Silver = Color.FromRgb(164, 187, 197),
            Blue = Color.FromRgb(35, 87, 151), Green = Color.FromRgb(34, 181, 105), Red = Color.FromRgb(211, 56, 52);
        public double Top { get; private set; }

        private void B(Color c, double x, double y, double z, double w, double d, double h, double angle = 0)
        {
            builder.Box(Paint(c), id, at.X + x, at.Y + y, z, w, d, h, angle);
            Top = Math.Max(Top, z + h);
        }

        public void Flow(FlowProfile profile, double length, bool closed)
        {
            var aqua = Color.FromRgb(24, 171, 218);
            switch (profile)
            {
                case FlowProfile.People:
                    B(Frame, 0, 0, 0, 1.55, 1.65, .08);
                    Portal(0, 1.6, .08, 2.05, Green);
                    B(Green, 0, 0, 2.12, .32, 1.65, .25);
                    B(Silver, .17, 0, 2.2, .04, .6, .08);
                    break;
                case FlowProfile.Walkway:
                    B(Frame, 0, 0, 0, length, 1.45, .08);
                    foreach (int side in new[] { -1, 1 })
                        B(Green, 0, side * .68, .08, length, .08, .025);
                    int marks = (int)Math.Clamp(length, 2, 80);
                    for (int i = 0; i < marks; i++)
                        B(Silver, length * ((i + .5) / marks - .5), 0, .08, length / marks * .32, .09, .01);
                    break;
                case FlowProfile.Tank:
                    B(Frame, 0, 0, 0, 1.9, 1.4, .15);
                    foreach (int side in new[] { -1, 1 })
                    {
                        B(Silver, side * .89, 0, .15, .12, 1.4, 1.72);
                        B(Blue, 0, side * .65, 1.8, 1.9, .1, .12);
                        for (int i = 1; i < 5; i++)
                            B(Frame, -.72, side * .63, .15 + i * .33, .24, .08, .04);
                    }
                    break;
                case FlowProfile.Water:
                    Bench(1.4, 1.25, .45);
                    B(Blue, -.38, 0, .45, .42, .48, 1.35);
                    B(Silver, .02, 0, 1.55, 1.2, .44, .35);
                    B(Blue, .48, 0, 1.33, .34, .38, .32);
                    B(aqua, .48, 0, .45, .16, .19, .88);
                    B(Blue, .36, 0, .45, .72, 1, .14);
                    break;
                case FlowProfile.Pipe:
                    B(Blue, 0, 0, .45, length, .52, .35);
                    foreach (int side in new[] { -1, 1 })
                    {
                        B(Silver, 0, side * .26, .8, length, .07, .18);
                        B(Frame, side * length * .38, 0, 0, .16, .68, .55);
                        B(Silver, side * length * .38, 0, .36, .14, .66, .65);
                    }
                    break;
                case FlowProfile.Valve:
                    Bench(1.6, .9, .46);
                    B(Blue, 0, 0, .46, 1.85, .45, .42);
                    B(Silver, 0, 0, .4, .65, .72, .58);
                    B(Frame, 0, 0, .95, .13, .13, .54);
                    for (int i = 0; i < 8; i++)
                    {
                        double angle = i * Math.PI / 4;
                        B(closed ? Red : Green, .45 * Math.Cos(angle), .45 * Math.Sin(angle), 1.45,
                            .12, .42, .12, i * 45);
                    }
                    B(Frame, 0, 0, 1.45, .93, .09, .09);
                    break;
            }
        }

        private void Bench(double width, double depth, double height)
        {
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    B(Steel, i * (width / 2 - .1), j * (depth / 2 - .1), 0, .12, .12, height);
            B(Frame, 0, 0, height - .14, width, depth, .14);
        }

        private void Portal(double x, double depth, double bottom, double height, Color color)
        {
            foreach (int sign in new[] { -1, 1 })
            {
                B(color, x, sign * (depth / 2 - .08), bottom, .2, .16, height);
                B(Frame, x, sign * (depth / 2 - .08), bottom, .24, .2, .12);
            }
            B(color, x, 0, bottom + height, .22, depth, .15);
        }

        private void BoxLoad(double x, double y, double z)
        {
            B(Cardboard, x, y, z, .48, .44, .36);
            B(Timber, x, y, z + .36, .09, .44, .015);
            B(Enamel, x, y + .224, z + .1, .19, .015, .12);
        }

        public (double X, double Y, double Z) Move(MachinePreset kind, double travel, double lift)
        {
            if (kind == MachinePreset.Elevator)
            {
                var floor = .15 + 1.74 * travel;
                B(Safety, 0, 0, floor, 1.34, 1.22, .14);
                B(Steel, 0, -.55, floor + .14, 1.34, .09, .52);
                foreach (int side in new[] { -1, 1 })
                    B(Safety, side * .61, 0, floor + .14, .09, 1.15, .34);
                return (at.X, at.Y, floor + .14);
            }
            double x, y, z;
            if (kind == MachinePreset.Crane)
            {
                x = 1.48 * travel - .74;
                y = 0;
                z = .13 + .96 * lift;
                B(Safety, x, 0, 2.42, .36, 1.7, .18);
                B(Blue, x, 0, 2.14, .44, .48, .28);
                foreach (int side in new[] { -1, 1 })
                    B(Frame, x, side * .1, z + .54, .035, .035, 1.60 - z);
            }
            else
            {
                var angle = 160 - 140 * travel;
                var rad = angle * Math.PI / 180;
                x = .87 * Math.Cos(rad);
                y = -.19 + .87 * Math.Sin(rad);
                z = .3 + .36 * lift;
                B(Steel, 0, -.19, 1.16, .45, .45, .19, angle);
                B(Orange, x / 2, (y - .19) / 2, 1.35, 1.1, .25, .22, angle);
                B(Frame, x, y, 1.29, .25, .25, .36, angle);
                B(Silver, x, y, z + .54, .09, .09, .75 - z);
            }
            B(Safety, x, y, z + .4, .54, .3, .14);
            foreach (int side in new[] { -1, 1 })
                B(Frame, x + side * .235, y, z + .18, .06, .24, .24);
            return (at.X + x, at.Y + y, z);
        }

        public void Station(MachinePreset preset)
        {
            switch (preset)
            {
                case MachinePreset.Robot:
                    B(Frame, 0, 0, 0, 2.36, 1.76, .1);
                    B(Steel, 0, -.19, .1, .68, .67, .2);
                    B(Orange, 0, -.19, .3, .38, .38, .86);
                    foreach (int side in new[] { -1, 1 })
                    {
                        B(Silver, .82 * side, .1, .1, .63, .66, .2);
                        B(Safety, .82 * side, .42, .29, .63, .045, .04);
                    }
                    break;
                case MachinePreset.Crane:
                    foreach (int side in new[] { -1, 1 })
                    {
                        Portal(1.09 * side, 1.68, 0, 2.12, Safety);
                        B(Frame, 0, side * .72, 2.27, 2.42, .11, .1);
                        B(Steel, 0, side * .72, 2.37, 2.42, .06, .05);
                    }
                    B(Silver, 0, 0, 0, 2.38, 1.15, .13);
                    break;
                case MachinePreset.Elevator:
                    B(Frame, 0, 0, 0, 1.88, 1.72, .12);
                    foreach (int side in new[] { -1, 1 })
                    {
                        Portal(side * .8, 1.55, .12, 2.58, Blue);
                        B(Silver, side * .68, -.68, .12, .07, .08, 2.58);
                    }
                    B(Frame, 0, 0, 2.85, 1.88, 1.7, .14);
                    B(Turquoise, 0, .86, 2.87, 1.4, .04, .09);
                    break;
                case MachinePreset.Assembly:
                    Bench(2.32, 1.5, .54);
                    B(Silver, 0, 0, .54, .7, .68, .22);
                    foreach (int side in new[] { -1, 1 })
                    {
                        B(Frame, side * .83, 0, .54, .46, .52, .22);
                        B(Orange, side * .83, 0, .76, .24, .3, .91);
                        B(Steel, side * .83, 0, 1.45, .34, .37, .33);
                        B(Orange, side * .54, 0, 1.54, .63, .23, .19);
                        B(Frame, side * .22, 0, 1.13, .16, .19, .6);
                        B(Safety, side * .22, 0, 1.04, .24, .22, .1);
                        B(Safety, side * 1.1, -.76, 0, .07, .07, 1.55);
                    }
                    B(Safety, 0, -.76, 1.48, 2.2, .07, .07);
                    break;
                case MachinePreset.Split:
                case MachinePreset.Sorting:
                    var split = preset == MachinePreset.Split;
                    Bench(2.4, 1.82, .61);
                    B(Silver, -.71, 0, .61, .96, .68, .09);
                    foreach (int sign in new[] { -1, 1 })
                    {
                        B(Silver, .44, sign * .4, .61, 1.36, .48, .09, sign * 25);
                        B(split ? Orange : Turquoise, .96, sign * .65, .7, .25, .37, .04, sign * 25);
                    }
                    if (split)
                    {
                        Portal(-.35, 1.54, .61, 1.14, Orange);
                        B(Steel, -.35, 0, 1.23, .37, .35, .55);
                        B(Silver, -.35, 0, .95, .09, .8, .28);
                    }
                    else
                    {
                        B(Blue, .08, 0, .7, .71, .08, .24, -25);
                        B(Safety, -.19, .22, .7, .2, .2, .32);
                    }
                    break;
                case MachinePreset.Stages:
                    Bench(2.4, 1.44, .59);
                    B(Silver, 0, 0, .59, 2.4, .84, .09);
                    for (int i = -1; i <= 1; i++)
                    {
                        double h = 1.55 + i * .25;
                        B(Blue, i * .78, -.48, .59, .5, .33, h - .59);
                        B(Enamel, i * .78, -.13, h, .61, 1.08, .26);
                        B(Steel, i * .78, .11, .95, .18, .18, h - .95);
                        B(Orange, i * .78, .11, .88, .33, .33, .1);
                    }
                    break;
                case MachinePreset.Pack:
                    Bench(2.4, 1.48, .64);
                    B(Silver, 0, 0, .64, 2.4, .86, .1);
                    Portal(0, 1.35, .64, 1.22, Turquoise);
                    B(Enamel, 0, 0, 1.44, .6, .83, .4);
                    B(Safety, 0, 0, 1.22, .19, .71, .22);
                    BoxLoad(.78, 0, .74);
                    BoxLoad(-.77, 0, .74);
                    break;
                case MachinePreset.Unpack:
                    Bench(2.32, 1.45, .5);
                    B(Safety, -.89, -.49, .5, .24, .25, 1.52);
                    B(Safety, -.17, -.49, 2, 1.71, .25, .19);
                    B(Frame, .44, -.21, 1.87, .34, .8, .19);
                    B(Steel, .44, .09, 1.42, .07, .07, .45);
                    B(Turquoise, .44, .09, 1.3, .58, .51, .12);
                    BoxLoad(.44, .09, .925);
                    B(Timber, -.52, .19, .5, .7, .65, .24);
                    B(Cardboard, -.52, .19, .74, .84, .04, .02);
                    break;
                case MachinePreset.Parallel:
                    for (int lane = -1; lane <= 1; lane += 2)
                    {
                        double y = lane * .48;
                        B(Frame, 0, y, 0, 2.36, .77, .55);
                        B(Silver, 0, y, .55, 2.4, .72, .1);
                        B(Blue, 0, y, .65, 1.14, .86, .79);
                        B(Glass, 0, y + .435, .8, .93, .025, .48);
                        B(Enamel, 0, y, 1.44, 1.21, .9, .12);
                        B(Turquoise, 0, y, 1.56, .83, .13, .05);
                    }
                    break;
                case MachinePreset.Batch:
                    Bench(1.68, 1.68, .41);
                    for (int angle = 0; angle < 180; angle += 15)
                    {
                        B(Silver, 0, 0, .41, 1.59, .21, 1.19, angle);
                        B(Turquoise, 0, 0, 1.48, 1.68, .22, .14, angle);
                        B(Steel, 0, 0, 1.62, 1.55, .21, .08, angle);
                    }
                    B(Orange, 0, 0, 1.7, .52, .48, .33);
                    B(Frame, 0, 0, 2.03, .42, .38, .08);
                    break;
                case MachinePreset.Inspection:
                    Bench(2.36, 1.5, .67);
                    B(Silver, 0, 0, .67, 2.35, .88, .08);
                    Portal(0, 1.39, .67, 1.03, Enamel);
                    B(Blue, 0, 0, 1.49, .61, .59, .33);
                    B(Frame, 0, 0, 1.32, .31, .32, .17);
                    B(Turquoise, 0, 0, .75, .057, 1.04, .56);
                    B(Steel, .46, .59, .67, .07, .07, .72);
                    B(Frame, .46, .59, 1.17, .65, .13, .48);
                    B(Green, .46, .66, 1.23, .55, .02, .36);
                    break;
            }
            // The status beacon sits on the rear corner of each 2.5 × 2 m station.
            var mast = Top;
            B(Steel, .95, -.7, 0, .08, .08, mast);
            B(Frame, .95, -.7, mast - .08, .19, .19, .08);
        }

        public void Base(bool fleet)
        {
            var (width, depth) = fleet ? (3d, 2d) : (3.5, 1.5);
            B(Silver, 0, 0, 0, width, depth, .015);
            foreach (var side in new[] { -1, 1 })
            {
                B(Enamel, side * (width / 2 - .06), 0, .015, .08, depth, .005);
                B(fleet ? Safety : Turquoise, 0, side * (depth / 2 - .06), .015, width, .08, .005);
            }
            if (!fleet) return;
            B(Enamel, 0, 0, .015, .06, depth, .005);
            B(Enamel, 0, 0, .015, width, .06, .005);
            B(Steel, 1.38, -.55, 0, .18, .7, .75);
            B(Turquoise, 1.38, -.55, .75, .18, .7, .07);
        }

        public void Conveyor(double length)
        {
            B(Frame, 0, 0, .65, length, .83, .15);
            int supports = Math.Clamp((int)Math.Ceiling(length / 2), 1, 128);
            foreach (int side in new[] { -1, 1 })
            {
                B(Silver, 0, side * .45, .61, length, .07, .18);
                B(Safety, 0, side * .49, .72, length, .018, .04);
                for (int i = 0; i <= supports; i++)
                    B(Steel, (i / (double)supports - .5) * length * .94, side * .42, 0,
                        Math.Min(.08, length * .05), .09, .65);
            }
            int strips = Math.Clamp((int)Math.Ceiling(length / .75), 1, 120);
            for (int i = 0; i < strips; i++)
                B(ScenePalette.Leg, length * ((i + .5) / strips - .5), 0, .795, Math.Min(.03, length / 8), .8, .005);
        }

        public void Rack(int bays, int levels)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i <= bays; i++)
                {
                    double x = i - bays * .5;
                    B(Blue, x, side * .55, 0, .08, .09, levels);
                    B(Safety, x, side * .55, 0, .11, .1, .28);
                }
                for (int j = 0; j < levels; j++)
                    B(Orange, 0, side * .545, j + .05, bays, .1, .1);
                B(Blue, 0, side * .55, levels - .08, bays, .09, .08);
            }
            for (int j = 0; j < levels; j++)
                B(Silver, 0, 0, j + .1, bays, 1, .05);
        }

        public void Logic(FlowNodeKind kind)
        {
            var accent = ScenePalette.Role(kind);
            if (kind == FlowNodeKind.Waypoint)
            {
                B(Frame, 0, 0, 0, .66, .66, .04, 45);
                B(Safety, 0, 0, .04, .57, .57, .02, 45);
                B(Steel, 0, 0, .06, .46, .46, .02, 45);
                B(Enamel, 0, 0, .08, .44, .085, .02);
                B(Enamel, 0, 0, .08, .085, .44, .02);
                return;
            }
            if (kind == FlowNodeKind.Resource)
            {
                B(Steel, 0, 0, 0, 2.82, 1.24, .14);
                for (int i = -1; i <= 1; i++)
                {
                    B(accent, i * .91, 0, .14, .85, 1.14, .79);
                    for (int j = 0; j < 3; j++)
                        B(Silver, i * .91, .58, .27 + .22 * j, .54, .04, .06);
                }
                B(Timber, 0, 0, .93, 2.88, 1.3, .095);
            }
            else
            {
                Bench(1.32, 1.32, .43);
                B(accent, 0, 0, .43, 1.36, 1.36, .11);
                switch (kind)
                {
                    case FlowNodeKind.Assign:
                        B(Steel, -.38, -.26, .54, .32, .34, .75);
                        B(Enamel, -.12, -.2, 1.19, .87, .53, .31);
                        B(Frame, .09, -.2, .99, .29, .32, .2);
                        B(Turquoise, -.12, .074, 1.26, .57, .02, .16);
                        break;
                    case FlowNodeKind.Wait:
                        B(Frame, 0, -.41, .54, .12, .12, .57);
                        B(Steel, 0, -.41, .93, .91, .19, .88);
                        B(Enamel, 0, -.30, 1, .78, .04, .74);
                        B(Frame, 0, -.26, 1.32, .063, .045, .33);
                        B(Red, .14, -.26, 1.32, .3, .045, .067);
                        break;
                    case FlowNodeKind.Acquire:
                        B(Steel, -.54, -.42, .54, .19, .26, .73);
                        B(Red, 0, -.42, 1.13, 1.26, .14, .16);
                        for (int i = -1; i <= 1; i++)
                            B(Enamel, i * .35, -.42, 1.13, .14, .15, .17);
                        break;
                    case FlowNodeKind.Release:
                        B(Steel, .48, -.39, .54, .25, .27, .55);
                        B(Green, .48, -.39, 1.09, .15, .15, .96);
                        for (int i = 0; i < 3; i++)
                            B(Enamel, .48, -.39, 1.19 + .31 * i, .16, .16, .12);
                        break;
                    case FlowNodeKind.Synchronize:
                        foreach (var side in new[] { -1, 1 })
                        {
                            B(Steel, side * .38, -.46, .54, .27, .26, .92);
                            B(Turquoise, side * .38, -.46, 1.46, .29, .28, .21);
                        }
                        B(Silver, 0, -.46, 1.07, .76, .12, .14);
                        break;
                }
            }
            builder.Top(Glyph(kind), id, at.X, at.Y + .17, kind == FlowNodeKind.Resource ? 1.03 : .545, .83);
        }
    }
}
