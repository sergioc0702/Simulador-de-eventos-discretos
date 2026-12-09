using System.Windows;
using System.Windows.Threading;

namespace Simulador.Desktop.Tests;

public sealed class DesktopDispatcher : IDisposable
{
    private readonly TaskCompletionSource<Dispatcher> _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Thread _thread;

    public DesktopDispatcher()
    {
        _thread = new Thread(Run) { IsBackground = true };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
    }

    private void Run()
    {
        try
        {
            var app = new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("/Simulador.Desktop;component/Themes/Workspace.xaml", UriKind.Relative)
            });
            _ready.SetResult(app.Dispatcher);
            Dispatcher.Run();
        }
        catch (Exception error) { _ready.TrySetException(error); }
    }

    internal async Task InvokeAsync(Action check)
    {
        var dispatcher = await _ready.Task;
        await dispatcher.InvokeAsync(check);
    }

    public void Dispose()
    {
        if (_ready.Task.IsCompletedSuccessfully)
            _ready.Task.Result.BeginInvokeShutdown(DispatcherPriority.Normal);
        _thread.Join();
    }
}
