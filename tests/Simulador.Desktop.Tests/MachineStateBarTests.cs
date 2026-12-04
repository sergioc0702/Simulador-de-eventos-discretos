using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Simulador.Application;
using Simulador.Application.Analysis;
using Simulador.Desktop.Controls;
using Simulador.Desktop.Rendering;
using Xunit;

namespace Simulador.Desktop.Tests;

public sealed class MachineStateBarTests
{
    [Fact]
    public async Task DrawsTheSameColorsAsTheMachineBeacon()
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var bar = new MachineStateBar
                {
                    Slices = [new(MachineStates.Keys[0], .5), new(MachineStates.Keys[1], .5)]
                };
                bar.Measure(new Size(100, 20));
                bar.Arrange(new Rect(0, 0, 100, 20));
                var bitmap = new RenderTargetBitmap(100, 20, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(bar);
                Assert.Equal(ScenePalette.Light(MachineLight.Working), Pixel(bitmap, 25));
                Assert.Equal(ScenePalette.Light(MachineLight.SettingUp), Pixel(bitmap, 75));
                completion.SetResult();
            }
            catch (Exception error) { completion.SetException(error); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        await completion.Task;
    }

    private static Color Pixel(BitmapSource bitmap, int x)
    {
        var sample = new byte[4];
        bitmap.CopyPixels(new Int32Rect(x, 10, 1, 1), sample, 4, 0);
        return Color.FromRgb(sample[2], sample[1], sample[0]);
    }
}
