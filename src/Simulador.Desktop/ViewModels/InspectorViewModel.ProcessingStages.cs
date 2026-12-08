using System.Collections.ObjectModel;
using System.Windows.Input;
using Simulador.Desktop.Commands;
using Simulador.Model;

namespace Simulador.Desktop.ViewModels;

public sealed class ProcessingStageDraft(string name, Action remove) : ObservableObject
{
    private string _name = name;
    public string Name { get => _name; set => Set(ref _name, value); }
    public DistributionEditorViewModel Time { get; } = new();
    public ICommand RemoveCommand { get; } = new RelayCommand(remove);
}

public sealed partial class InspectorViewModel
{
    private bool _packIntoContainer, _unpackContainer;

    public bool PackIntoContainer { get => _packIntoContainer; set => Edit(ref _packIntoContainer, value); }
    public bool UnpackContainer
    {
        get => _unpackContainer;
        set
        {
            Edit(ref _unpackContainer, value);
            Raise(nameof(ShowsSplitSettings));
        }
    }
    public bool ShowsSplitSettings => !UnpackContainer;
    public ObservableCollection<ProcessingStageDraft> Stages { get; } = [];
    public ICommand AddStageCommand { get; }

    private void AddStage() => AddStage(new ProcessingStage($"Etapa {Stages.Count + 1}", new ConstantDistribution(1)));

    private void AddStage(ProcessingStage stage)
    {
        ProcessingStageDraft? draft = null;
        draft = new ProcessingStageDraft(stage.Name, () => { if (Stages.Remove(draft!)) MarkDirty(); });
        draft.Time.Load(stage.Time);
        draft.PropertyChanged += (_, _) => MarkDirty();
        draft.Time.PropertyChanged += (_, _) => MarkDirty();
        Stages.Add(draft);
        MarkDirty();
    }

    private ProcessingStage[] BuildStages() => Stages.Select(stage =>
    {
        var name = stage.Name?.Trim();
        if (string.IsNullOrEmpty(name)) throw new ArgumentException("Escribe el nombre de cada etapa de proceso.");
        return new ProcessingStage(name, stage.Time.Build($"Tiempo de «{name}»"));
    }).ToArray();
}
