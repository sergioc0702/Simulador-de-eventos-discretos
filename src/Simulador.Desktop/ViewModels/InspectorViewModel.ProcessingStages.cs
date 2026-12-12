using System.Collections.ObjectModel;
using System.Windows.Input;
using Simulador.Desktop.Commands;
using Simulador.Model;
using Simulador.Application.Editing;

namespace Simulador.Desktop.ViewModels;

public sealed class ProcessingStageDraft(string name, Action remove, Action<int> move, Func<int, bool> canMove) : ObservableObject
{
    private string _name = name, _count = "1", _priority = "0";
    private string _start = "", _finish = "";
    public string Start { get => _start; set => Set(ref _start, value); }
    public string Finish { get => _finish; set => Set(ref _finish, value); }
    private string? _team;
    private bool _automatic;
    public string? Team { get => _team; set => Set(ref _team, value); }
    public bool Automatic { get => _automatic; set => Set(ref _automatic, value); }
    public string Count { get => _count; set => Set(ref _count, value); }
    public string Priority { get => _priority; set => Set(ref _priority, value); }
    public string Name { get => _name; set => Set(ref _name, value); }
    public DistributionEditorViewModel Time { get; } = new();
    public ICommand MoveUp { get; } = new RelayCommand(() => move(-1), () => canMove(-1));
    public ICommand MoveDown { get; } = new RelayCommand(() => move(1), () => canMove(1));
    public ICommand RemoveCommand { get; } = new RelayCommand(remove);
}

public sealed partial class InspectorViewModel
{
    private bool _packIntoContainer, _unpackContainer;

    public bool PackIntoContainer { get => _packIntoContainer; set { if (value) KeepParts = false; Edit(ref _packIntoContainer, value); } }
    public bool UnpackContainer
    {
        get => _unpackContainer;
        set
        {
            Edit(ref _unpackContainer, value);
            Raise(nameof(ShowsSplitSettings));
            Raise(nameof(OutputSummary));
        }
    }
    public bool ShowsSplitSettings => !UnpackContainer;
    public ObservableCollection<ProcessingStageDraft> Stages { get; } = [];
    public ICommand AddStageCommand { get; }

    private void AddStage() => AddStage(new ProcessingStage($"Etapa {Stages.Count + 1}", new ConstantDistribution(1)));

    private void AddStage(ProcessingStage stage)
    {
        ProcessingStageDraft? draft = null;
        draft = new ProcessingStageDraft(stage.Name, () => { if (Stages.Remove(draft!)) MarkDirty(); },
            offset =>
            {
                var index = Stages.IndexOf(draft!);
                Stages.Move(index, index + offset);
                MarkDirty();
            }, offset => Stages.IndexOf(draft!) is var i && i >= 0 && i + offset >= 0 && i + offset < Stages.Count);
        draft.Start = stage.OnStart ?? "";
        draft.Finish = stage.OnFinish ?? "";
        draft.Automatic = stage.Automatic;
        draft.Team = stage.Team?.PoolId ?? "";
        draft.Count = (stage.Team?.Count ?? 1).ToString();
        draft.Priority = stage.Priority.ToString();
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
        OperatorUse? team = null;
        if (!stage.Automatic && !string.IsNullOrWhiteSpace(stage.Team))
        {
            var count = EditorNumber.Int(stage.Count, "Operarios");
            if (!_groupSizes.TryGetValue(stage.Team.Trim(), out var size) || count < 1 || count > size)
                throw new ArgumentException($"Revisa el grupo y los operarios de «{name}».");
            team = new OperatorUse(stage.Team.Trim(), count);
        }
        return new ProcessingStage(name, stage.Time.Build($"Tiempo de «{name}»"))
        {
            OnStart = string.IsNullOrWhiteSpace(stage.Start) ? null : stage.Start.Trim(),
            OnFinish = string.IsNullOrWhiteSpace(stage.Finish) ? null : stage.Finish.Trim(),
            Automatic = stage.Automatic, Team = team, Priority = EditorNumber.Int(stage.Priority, "Prioridad de etapa")
        };
    }).ToArray();
}
