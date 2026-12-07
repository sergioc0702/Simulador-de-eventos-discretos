using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Simulador.Application;
using Simulador.Desktop.Controls;
using Simulador.Desktop.Rendering;
using Simulador.Desktop.Services;
using Simulador.Desktop.ViewModels;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class PlanToolsTests
{
    [Fact]
    public async Task Imported_plan_uses_graph_coordinates_and_restores_its_view()
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try { CheckPlan(); completion.SetResult(); }
            catch (Exception error) { completion.SetException(error); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        await completion.Task;
    }

    private static void CheckPlan()
    {
        var path = Path.Combine(Path.GetTempPath(), $"simulador-plano-{Guid.NewGuid():N}.png");
        try
        {
            var bitmap = BitmapSource.Create(100, 50, 96, 96, PixelFormats.Bgr32, null, new byte[20_000], 400);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bitmap));
            using (var output = File.Create(path)) png.Save(output);
            var background = PlanBitmap.Import(path);
            Assert.Equal(20, background.WidthMetres);
            Assert.Equal(10, background.HeightMetres);

            var model = new MainViewModel(new Dialogs(), TestServices.Projects());
            Assert.True(model.PreparePlanEdit());
            var surface = new GraphSurface();
            surface.Measure(new Size(800, 600));
            surface.Arrange(new Rect(0, 0, 800, 600));

            var saved = new SavedPlanView("Entrada", new(10, 5), 1);
            surface.RestorePlanView(saved);
            var center = new Point((800 + GraphSurface.RulerSize) / 2, (600 + GraphSurface.RulerSize) / 2);
            var first = Pick(surface, center);
            var second = Pick(surface, center + new Vector(5 * GraphSurface.PixelsPerMetre, 0));
            var calibrated = background.Calibrate(first, second, 10);
            Assert.Equal(40, calibrated.WidthMetres, 10);

            model.SetPlan(new PlantPlan(calibrated, [new(first, second)], [new(first, "Recepción")], [saved]), "Plano aplicado.");
            surface.Project = model.Project;
            surface.FitToContent();
            surface.RestorePlanView(Assert.Single(model.Project.Plan!.Views));
            Assert.Equal(saved, surface.CapturePlanView(saved.Name));
            var frame = new RenderTargetBitmap(800, 600, 96, 96, PixelFormats.Pbgra32);
            frame.Render(surface);

            model.UndoCommand.Execute(null);
            Assert.Null(model.Project.Plan);
        }
        finally { File.Delete(path); }
    }

    private static NodePosition Pick(GraphSurface surface, Point screen)
    {
        NodePosition? point = null;
        surface.BeginPlanPick("Marca un punto.", value => point = value);
        Assert.True(surface.PickPlanPoint(screen));
        return Assert.IsType<NodePosition>(point);
    }

    private sealed class Dialogs : IWindowDialogs
    {
        public string? Open() => null;
        public string? Save(string? currentPath) => null;
        public SaveChoice Unsaved() => SaveChoice.Discard;
    }
}
