using System.Windows.Input;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Application.Execution;
using Simulador.Desktop.Commands;
using Simulador.Model;

namespace Simulador.Desktop.ViewModels;

internal sealed partial class MainViewModel
{
    private static readonly (FlowNodeKind Kind, string Name, string Hint)[] FirstLine =
    [
        (FlowNodeKind.Source, "entrada", "La entrada crea las piezas que recorrerán tu línea."),
        (FlowNodeKind.Queue, "cola", "La cola guarda las piezas mientras esperan su turno."),
        (FlowNodeKind.Processor, "máquina", "La máquina procesa una pieza a la vez. Empieza con 4 segundos por pieza."),
        (FlowNodeKind.Sink, "salida", "La salida cuenta las piezas que terminan el recorrido.")
    ];

    private bool _learning, _welcome;
    public bool LessonVisible => _learning || _welcome;
    public string LessonTitle { get; private set; } = "";
    public string LessonText { get; private set; } = "";
    public string LessonAction { get; private set; } = "";
    public ICommand WelcomeCommand => new RelayCommand(ShowWelcome, () => !IsBusy);
    public ICommand DismissLesson => new RelayCommand(CloseLesson);
    public ICommand LessonCommand => new AsyncCommand(AdvanceLessonAsync, () => !IsBusy, ShowError);

    internal void ShowWelcome()
    {
        if (_learning) return;
        _welcome = true;
        _learning = false;
        RefreshLesson();
    }

    private void CloseLesson()
    {
        _welcome = _learning = false;
        Raise(nameof(LessonVisible));
    }

    internal async Task BeginLessonAsync()
    {
        if (!await ConfirmAbandonAsync()) return;
        await EndRecoveryAsync();
        Adopt(EditorDocument.New(), null);
        ShowMode(EditorMode.Build);
        Is3D = false;
        StopAt = "";
        Speed = Speeds.Single(s => s.Factor == 5);
        _learning = true;
        RefreshLesson();
        Inform("Usa la guía o agrega los objetos desde la biblioteca. Puedes deshacer con Ctrl+Z.");
    }

    // Match the current network instead of keeping an independent step counter.
    private int LessonStep()
    {
        var nodes = Project.Network.Nodes;
        if (nodes.Count > FirstLine.Length) return -1;
        int link = 3;
        for (int i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i];
            if (NodeKinds.Of(node) != FirstLine[i].Kind || MachineCatalog.Of(node) != MachinePreset.Simple) return -1;
            var routes = node.Routing.Routes;
            if (routes.Count > 0 && (routes.Count != 1 || i + 1 >= nodes.Count || routes[0].TargetId != nodes[i + 1].Id)) return -1;
            if (routes.Count == 0) link = Math.Min(i, link);
        }
        return nodes.Count < 4 ? nodes.Count : 4 + link;
    }

    private void RefreshLesson()
    {
        if (!LessonVisible) return;
        int step = _welcome ? 0 : LessonStep();
        (LessonTitle, LessonText, LessonAction) = _welcome
            ? ("Tu primera simulación", "Construye una línea paso a paso o cierra esta guía para explorar la planta actual.", "Empezar guía")
            : step switch
            {
                -1 => ("Tu propio diseño", "La planta cambió. Deshaz el último cambio para retomar la guía o sigue por tu cuenta.", "Seguir sin guía"),
                < 4 => ($"Paso {step + 1} de 8", FirstLine[step].Hint, $"Agregar {FirstLine[step].Name}"),
                < 7 => ($"Paso {step + 1} de 8", $"Une la {FirstLine[step - 4].Name} con la {FirstLine[step - 3].Name}. La flecha indica hacia dónde van las piezas.", "Conectar"),
                _ when IsRunning => ("En marcha", "Observa cómo las piezas pasan por la máquina hasta llegar a la salida.", "Ejecutando"),
                _ when IsPaused => ("En pausa", "Puedes inspeccionar las piezas antes de continuar el recorrido.", "Continuar"),
                _ when _session?.State == RunSessionState.Finished && PlantSnapshot is { } result =>
                    ("Resultado", $"Salidas: {result.CompletedCount}. Siguen en la planta: {result.CreatedCount - result.CompletedCount}. En Analizar puedes consultar cuánto tiempo tardaron.", "Terminar"),
                _ => ("Paso 8 de 8", "Ejecuta la línea. ¿Cuántas piezas llegarán a la salida antes de que termine el tiempo?", "Ejecutar")
            };
        Raise(nameof(LessonTitle));
        Raise(nameof(LessonText));
        Raise(nameof(LessonAction));
        Raise(nameof(LessonVisible));
    }

    internal async Task AdvanceLessonAsync()
    {
        if (IsBusy) return;
        if (_welcome) { await BeginLessonAsync(); return; }
        if (!_learning) return;
        int step = LessonStep();
        if (step < 0 || _session?.State == RunSessionState.Finished) { CloseLesson(); return; }
        if (step == 7) { await RunAsync(); RefreshLesson(); return; }
        ShowMode(EditorMode.Build);
        IsConnecting = false;
        if (step < 4) AddNode(FirstLine[step].Kind, new NodePosition(4 + step * 6, 6));
        else
        {
            var nodes = Project.Network.Nodes;
            Connect(nodes[step - 4].Id, nodes[step - 3].Id);
        }
        FitRequested?.Invoke();
    }
}
