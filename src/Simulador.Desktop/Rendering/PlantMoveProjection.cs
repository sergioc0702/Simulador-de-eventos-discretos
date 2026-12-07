using System.Windows;
using System.Windows.Media.Media3D;
using Simulador.Application;

namespace Simulador.Desktop.Rendering;

internal static class PlantMoveProjection
{
    internal static NodePosition? Intersect(PerspectiveCamera camera, Size viewport, Point screen, double height)
    {
        if (viewport.Width <= 0 || viewport.Height <= 0 || !new Rect(viewport).Contains(screen)) return null;

        var forward = camera.LookDirection;
        forward.Normalize();
        var right = Vector3D.CrossProduct(forward, camera.UpDirection);
        right.Normalize();
        var up = Vector3D.CrossProduct(right, forward);

        // WPF measures the perspective field of view horizontally. The ray has unit depth along forward.
        var scale = 2 * Math.Tan(camera.FieldOfView * Math.PI / 360) / viewport.Width;
        var ray = forward + (screen.X - viewport.Width / 2) * scale * right
            + (viewport.Height / 2 - screen.Y) * scale * up;
        if (Math.Abs(ray.Y) < 1e-9) return null;
        var depth = (height - camera.Position.Y) / ray.Y;
        if (depth < camera.NearPlaneDistance || depth > camera.FarPlaneDistance || !double.IsFinite(depth)) return null;

        var world = camera.Position + depth * ray;
        return new(world.X, world.Z);
    }
}
