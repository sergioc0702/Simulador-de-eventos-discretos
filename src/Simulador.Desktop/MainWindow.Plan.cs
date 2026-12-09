using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Microsoft.Win32;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Desktop.Controls;
using Simulador.Desktop.Rendering;

namespace Simulador.Desktop;

public partial class MainWindow
{
    private PlantPlan CurrentPlan => _viewModel.Project.Plan ?? new PlantPlan();

    internal void OpenPlanMenu(Button button)
    {
        if (!_viewModel.PreparePlanEdit()) return;
        var plan = CurrentPlan;
        var menu = new ContextMenu { PlacementTarget = button, Placement = PlacementMode.Bottom };
        Add(menu, "Importar imagen…", ImportPlanImage);
        Add(menu, "Calibrar con dos puntos…", CalibratePlanImage, plan.Background is not null);
        Add(menu, "Quitar imagen", () => ApplyPlan(new(null, plan.Walls, plan.Labels, plan.Views), "Imagen retirada."), plan.Background is not null);
        menu.Items.Add(new Separator());
        Add(menu, "Medir distancia", () => PickPlanPair("medir", (first, second) =>
        {
            Surface.ShowMeasurement(first, second);
            _viewModel.Inform($"Distancia: {PlantPlan.Distance(first, second):0.###} m. Escape limpia la medición.");
        }));
        Add(menu, "Dibujar muro", () => PickPlanPair("dibujar el muro", (first, second) =>
            ApplyPlan(new(plan.Background, plan.Walls.Add(new(first, second)), plan.Labels, plan.Views), "Muro agregado.")));
        Add(menu, "Añadir texto…", () => Surface.BeginPlanPick("Marca el lugar donde irá el texto. Escape cancela.", point =>
            Prompt("Añadir texto", "Texto que aparecerá en el punto marcado", 120, value =>
                ApplyPlan(new(plan.Background, plan.Walls, plan.Labels.Add(new(point, value)), plan.Views), "Texto agregado."))));
        Add(menu, "Quitar último muro", () => ApplyPlan(new(plan.Background, plan.Walls.RemoveAt(plan.Walls.Length - 1), plan.Labels, plan.Views),
            "Muro retirado."), !plan.Walls.IsEmpty);
        Add(menu, "Quitar último texto", () => ApplyPlan(new(plan.Background, plan.Walls, plan.Labels.RemoveAt(plan.Labels.Length - 1), plan.Views),
            "Texto retirado."), !plan.Labels.IsEmpty);
        menu.Items.Add(new Separator());
        Add(menu, "Guardar vista actual…", () => Prompt("Guardar vista", "Nombre de la vista actual", 60,
            name => ApplyPlan(new(plan.Background, plan.Walls, plan.Labels, plan.Views.Add(Surface.CapturePlanView(name))), "Vista guardada.")));
        var open = new MenuItem { Header = "Abrir vista", IsEnabled = !plan.Views.IsEmpty };
        var remove = new MenuItem { Header = "Quitar vista", IsEnabled = !plan.Views.IsEmpty };
        foreach (var view in plan.Views)
        {
            Add(open, view.Name, () =>
            {
                Surface.RestorePlanView(view);
                _viewModel.Inform($"Vista «{view.Name}» restaurada.");
            });
            Add(remove, view.Name, () => ApplyPlan(new(plan.Background, plan.Walls, plan.Labels, plan.Views.Remove(view)), "Vista retirada."));
        }
        menu.Items.Add(open);
        menu.Items.Add(remove);
        menu.IsOpen = true;
    }

    private void ImportPlanImage()
    {
        var dialog = new OpenFileDialog { Title = "Importar imagen del plano", Filter = "Imágenes PNG o JPEG|*.png;*.jpg;*.jpeg" };
        if (dialog.ShowDialog(this) != true) return;
        var background = PlanBitmap.Import(dialog.FileName);
        var plan = CurrentPlan;
        ApplyPlan(new(background, plan.Walls, plan.Labels, plan.Views), "Imagen importada. Usa Plano 2D → Calibrar con dos puntos.");
        Dispatcher.BeginInvoke(() => Surface.FitToContent(), System.Windows.Threading.DispatcherPriority.Loaded);
    }

    private void CalibratePlanImage()
    {
        var plan = CurrentPlan;
        if (plan.Background is not { } background) return;
        PickPlanPair("calibrar la imagen", (first, second) =>
        {
            if (!background.Contains(first) || !background.Contains(second))
                throw new ArgumentException("Marca los dos puntos dentro de la imagen. Abre Plano 2D para volver a calibrar.");
            Prompt("Calibrar imagen", "Distancia real entre los puntos (m)", 24, value =>
            {
                var calibrated = background.Calibrate(first, second, EditorNumber.Real(value, "Distancia"));
                ApplyPlan(new(calibrated, plan.Walls, plan.Labels, plan.Views), "Imagen calibrada. Usa Medir distancia para comprobar otra referencia.");
                Dispatcher.BeginInvoke(() => Surface.FitToContent(), System.Windows.Threading.DispatcherPriority.Loaded);
            });
        });
    }

    private void PickPlanPair(string action, Action<NodePosition, NodePosition> use)
    {
        Surface.BeginPlanPick($"Marca el primer punto para {action}. Escape cancela.", first =>
            Surface.BeginPlanPick("Marca el segundo punto. Escape cancela.", second => RunPlanAction(() => use(first, second)), first));
    }

    private void ApplyPlan(PlantPlan plan, string message)
    {
        Surface.CancelPlanPick();
        _viewModel.SetPlan(plan, message);
    }

    private void Prompt(string title, string label, int maxLength, Action<string> apply)
    {
        if (new PlanInputWindow(this, title, label, maxLength, apply).ShowDialog() != true)
            _viewModel.Inform("Operación de plano cancelada.");
    }

    private void Add(ItemsControl menu, string text, Action action, bool enabled = true)
    {
        var item = new MenuItem { Header = text.Replace("_", "__", StringComparison.Ordinal), IsEnabled = enabled };
        item.Click += (_, _) => RunPlanAction(action);
        menu.Items.Add(item);
    }

    private void RunPlanAction(Action action)
    {
        try { action(); }
        catch (Exception error) when (error is ArgumentException or IOException or UnauthorizedAccessException)
        {
            _viewModel.ShowError(error);
        }
        catch (Exception error) when (error is FormatException or NotSupportedException or COMException)
        {
            _viewModel.Inform("No se pudo leer la imagen. Elige un archivo PNG o JPEG válido.", true);
        }
    }
}
