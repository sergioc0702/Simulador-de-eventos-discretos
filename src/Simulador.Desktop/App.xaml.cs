using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Simulador.Desktop;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            var capture = e.Args.Length == 2 && e.Args[0] is "--capture" or "--capture-result" or "--capture-group" or "--capture-compact" ? e.Args[1] : null;
            var window = new MainWindow { CaptureMode = capture is not null };
            if (capture is null)
            {
                window.Width = Math.Max(1000, Math.Min(1360, SystemParameters.WorkArea.Width - 48));
                window.Height = Math.Max(620, Math.Min(820, SystemParameters.WorkArea.Height - 48));
            }
            else if (e.Args[0] == "--capture-compact") { window.Width = 1000; window.Height = 620; }
            MainWindow = window;
            window.Show();
            if (capture is not null)
                window.Dispatcher.BeginInvoke(async () =>
                {
                    try
                    {
                        if (e.Args[0] == "--capture-result") await window.PrepareCaptureAsync();
                        if (e.Args[0] is "--capture-group" or "--capture-compact") await window.PrepareGroupCaptureAsync();
                        window.UpdateLayout();
                        var visual = (FrameworkElement)window.Content;
                        var bitmap = new RenderTargetBitmap((int)visual.ActualWidth, (int)visual.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                        bitmap.Render(visual);
                        var encoder = new PngBitmapEncoder();
                        encoder.Frames.Add(BitmapFrame.Create(bitmap));
                        using (var stream = File.Create(Path.GetFullPath(capture))) encoder.Save(stream);
                        window.Close();
                    }
                    catch (Exception error) { File.WriteAllText("artifacts/desktop-capture-error.txt", error.ToString()); Shutdown(1); }
                }, DispatcherPriority.ApplicationIdle);
        }
        catch (Exception error)
        {
            Directory.CreateDirectory("artifacts");
            File.WriteAllText("artifacts/desktop-startup-error.txt", error.ToString());
            Shutdown(1);
        }
    }
}
