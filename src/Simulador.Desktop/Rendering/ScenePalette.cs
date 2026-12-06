using System.Windows.Media;
using Simulador.Application;
using Simulador.Application.Analysis;
using Simulador.Desktop.Controls;
using Simulador.Model;

namespace Simulador.Desktop.Rendering;

/// <summary>The colours of the 3D view: the plan's role colours on light grey bodies, parts as in the plan.</summary>
public static class ScenePalette
{
    public static readonly Color Body = Rgb("#F1F4F6"), Belt = Rgb("#5B6670"), Leg = Rgb("#8A96A0"), Shelf = Rgb("#C9D2D9"),
        Aisle = Rgb("#DDE4E9"), Item = Rgb("#735B19"), Staying = Rgb("#C9B88A"), Head = Rgb("#F7F9FA"),
        Paper = Rgb("#FAFBF8"), Surround = Rgb("#E8EEEA"), MinorGrid = Rgb("#E4EBE5"), MajorGrid = Rgb("#C9D8CE"), Selection = Color.FromArgb(0x48, 0x26, 0x58, 0x44);

    public static Color Role(FlowNodeKind kind) => GraphSurface.RoleColor(kind);

    /// <summary>Bases painted on the floor: the role colour, paler, so the parts on them stand out.</summary>
    public static Color Painted(FlowNodeKind kind) => Mix(Role(kind), Colors.White, 0.55);

    private static readonly IReadOnlyDictionary<MachineLight, Color> Lights =
        MachineStates.Keys.ToDictionary(key => key.State, key => Rgb(key.Color));

    public static Color Light(MachineLight light) => Lights.TryGetValue(light, out var color) ? color : Lights[MachineLight.Idle];

    public static Color Mix(Color from, Color to, double amount) => Color.FromRgb(
        (byte)Math.Round(from.R + (to.R - from.R) * amount), (byte)Math.Round(from.G + (to.G - from.G) * amount), (byte)Math.Round(from.B + (to.B - from.B) * amount));

    private static Color Rgb(string text) => (Color)ColorConverter.ConvertFromString(text);
}
