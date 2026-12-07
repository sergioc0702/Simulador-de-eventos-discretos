using System.Globalization;
using System.Windows.Input;
using Simulador.Application.Execution;
using Simulador.Desktop.Commands;

namespace Simulador.Desktop.ViewModels;

internal sealed class SavedExperimentsViewModel : ObservableObject
{
    private readonly MainViewModel _owner;
    private SavedExperiment? _selected, _detailedExperiment;
    private ResultsViewModel? _resultDetails;
    private string _name = "", _error = "";
    private bool _refreshing, _isRunning;

    public SavedExperimentsViewModel(MainViewModel owner)
    {
        _owner = owner;
        SaveCommand = new RelayCommand(Save, () => !owner.IsBusy && !string.IsNullOrWhiteSpace(Name));
        RemoveCommand = new RelayCommand(() => owner.RemoveExperiment(Selected!.Name), () => !owner.IsBusy && Selected is not null);
        RunCommand = new AsyncCommand(RunAsync, () => !owner.IsBusy && Selected is not null, owner.ShowError);
        Refresh(reset: true);
    }

    public ICommand SaveCommand { get; }
    public ICommand RunCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand CancelCommand => _owner.PauseCommand;
    public IReadOnlyList<SavedExperiment> Items { get; private set; } = [];
    public IReadOnlyList<SavedReplicationRow> Rows { get; private set; } = [];

    public SavedExperiment? Selected
    {
        get => _selected;
        set
        {
            if (_refreshing || (value is not null && !Items.Contains(value)) || !Set(ref _selected, value)) return;
            Rows = value?.Results.Select(row => new SavedReplicationRow(row)).ToArray() ?? [];
            Raise(nameof(Rows));
            Raise(nameof(Details));
            RaiseResultDetails();
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public string Name
    {
        get => _name;
        set { if (Set(ref _name, value ?? "")) CommandManager.InvalidateRequerySuggested(); }
    }

    public string Error { get => _error; private set => Set(ref _error, value); }
    public bool IsRunning { get => _isRunning; private set => Set(ref _isRunning, value); }

    public ResultsViewModel? ResultDetails => ReferenceEquals(Selected, _detailedExperiment) ? _resultDetails : null;
    public bool HasResultDetails => ResultDetails is not null;

    public string Details => Selected is { } item
        ? $"Horizonte {item.Design.Run.Horizon:G} s · Calentamiento {item.Design.Run.WarmUp:G} s · Semilla inicial {item.Design.Run.Seed} · "
            + DescribeReplications(item)
        : "Guarda un diseño con nombre para repetir la misma corrida desde este proyecto.";

    private static string DescribeReplications(SavedExperiment item) => item.Results.Count switch
    {
        0 => item.Design.Run.Replications == 1 ? "1 réplica pendiente" : $"{item.Design.Run.Replications:N0} réplicas pendientes",
        1 => "1 réplica guardada",
        _ => $"{item.Results.Count:N0} réplicas guardadas"
    };

    internal void ShowDetails(SavedExperiment experiment, ExecutionResult result)
    {
        var details = new ResultsViewModel { Catalog = experiment.Design.Network.Types };
        details.Show(result.Snapshot, result.Experiment);
        details.ShowSeries(result.Experiment?.Series, experiment.Design.Run.WarmUp);
        _detailedExperiment = experiment;
        _resultDetails = details;
        RaiseResultDetails();
    }

    private void RaiseResultDetails()
    {
        Raise(nameof(ResultDetails));
        Raise(nameof(HasResultDetails));
    }

    internal void Refresh(bool reset = false)
    {
        var items = _owner.Project.Experiments;
        if (reset)
        {
            Name = Error = "";
            _detailedExperiment = null;
            _resultDetails = null;
            Selected = null;
        }
        if (ReferenceEquals(items, Items)) return;
        var name = Selected?.Name;
        _refreshing = true;
        Items = items;
        Raise(nameof(Items));
        _refreshing = false;
        var next = items.FirstOrDefault(item => item.Name == name) ?? items.FirstOrDefault();
        if (ReferenceEquals(next, Selected)) Raise(nameof(Selected));
        else Selected = next;
    }

    private void Save()
    {
        Error = "";
        try
        {
            var name = Name.Trim();
            if (!_owner.SaveExperiment(name)) return;
            Selected = Items.Single(item => item.Name == name);
            Name = "";
        }
        catch (ArgumentException error) { Error = error.Message; }
    }

    internal async Task RunAsync()
    {
        if (_owner.IsBusy || Selected is not { } experiment) return;
        Error = "";
        IsRunning = true;
        try { await _owner.RunSavedExperimentAsync(experiment); }
        finally { IsRunning = false; }
    }
}

internal sealed class SavedReplicationRow(SavedReplication row)
{
    public int Number => row.Number;
    public int Seed => row.Seed;
    public long Completed => row.Completed;
    public string Status => row.Stalled ? "Estancada" : "Completa";
    public string WorkInProcess => Format(row.MeanWorkInProcess);
    public string WaitingTime => Format(row.MeanWaitingTime);
    public string TimeInSystem => Format(row.MeanTimeInSystem);
    public string Cost => Format(row.Cost);
    public string CostPerPart => Format(row.CostPerPart);
    public string Measures => string.Join(" · ", row.Measures.Select(measure =>
        $"{measure.Key} = {(measure.Value is null ? "sin valor" : Format(measure.Value))}"));

    private static string Format(double? value) => value?.ToString("G6", CultureInfo.CurrentCulture) ?? "";
}
