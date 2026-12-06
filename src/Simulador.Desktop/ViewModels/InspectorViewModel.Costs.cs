using Simulador.Application.Editing;
using Simulador.Model;

namespace Simulador.Desktop.ViewModels;

public sealed class CostFieldViewModel : ObservableObject
{
    private readonly Action _changed;
    private string _text;

    internal CostFieldViewModel(CostRate rate, string label, string text, Action changed) =>
        (Rate, Label, _text, _changed) = (rate, label, text, changed);

    internal CostRate Rate { get; }
    public string Label { get; }
    public string Text { get => _text; set { if (Set(ref _text, value)) _changed(); } }
}

public sealed partial class InspectorViewModel
{
    public IReadOnlyList<CostFieldViewModel> CostFields { get; private set; } = [];
    public bool ShowsCosts => CostFields.Count > 0;

    private void LoadCosts(FlowNodeDefinition? node)
    {
        var rates = CostDefinition.RatesOf(node);
        var fields = new List<CostFieldViewModel>();
        void Add(CostRate rate, string label)
        {
            if ((rates & rate) != 0)
                fields.Add(new(rate, label, Format(node?.Cost?.Rate(rate) ?? 0), MarkDirty));
        }

        var worker = node is OperatorPoolNodeDefinition ? "operario" : "vehículo";
        Add(CostRate.WorkingHour, node is ProcessorNodeDefinition ? "Por hora trabajando" : $"Por hora por {worker} ocupado");
        Add(CostRate.IdleHour, node is ProcessorNodeDefinition ? "Por hora libre" : $"Por hora por {worker} libre");
        Add(CostRate.Part, node switch
        {
            SourceNodeDefinition => "Por pieza creada",
            SinkNodeDefinition => "Por pieza terminada",
            _ => "Por pieza procesada"
        });
        Add(CostRate.PartHour, "Por pieza·hora");
        Add(CostRate.Metre, "Por metro");
        CostFields = fields.AsReadOnly();
        Raise(nameof(CostFields));
        Raise(nameof(ShowsCosts));
    }

    private CostDefinition? BuildCosts()
    {
        var costs = new CostDefinition();
        foreach (var field in CostFields)
        {
            var amount = string.IsNullOrWhiteSpace(field.Text) ? 0 : EditorNumber.Time(field.Text, field.Label);
            costs = field.Rate switch
            {
                CostRate.WorkingHour => costs with { PerHourWorking = amount },
                CostRate.IdleHour => costs with { PerHourIdle = amount },
                CostRate.Part => costs with { PerPart = amount },
                CostRate.PartHour => costs with { PerPartHour = amount },
                CostRate.Metre => costs with { PerMetre = amount },
                _ => throw new InvalidOperationException("El campo de costo no está configurado.")
            };
        }
        return costs == new CostDefinition() ? null : costs;
    }
}
