using Simulador.Application.Editing;

namespace Simulador.Desktop.ViewModels;

internal sealed partial class MainViewModel
{
    private ModelParametersViewModel? _modelParameters;
    private ObservationsViewModel? _observations;
    public ModelParametersViewModel ModelParameters => _modelParameters ??= new(this);
    /// <summary>The «Medidas» tab: project measures and milestones.</summary>
    public ObservationsViewModel Observations => _observations ??= new(this);
    internal event Action<string>? ParameterFocusRequested;

    internal void FocusParameterElement(string id)
    {
        if (SelectNode(id)) ParameterFocusRequested?.Invoke(id);
    }

    internal bool EditProjectFromPanel(Action<EditorDocument> edit, string message) =>
        EditProjectFromPanel(edit, message, out _);

    internal bool EditProjectFromPanel(Action<EditorDocument> edit, string message, out string? editError)
    {
        editError = null;
        if (IsBusy || !TryApplyInspector()) return false;
        try
        {
            var before = Project;
            var selectedBefore = before.Network.Nodes.FirstOrDefault(node => node.Id == SelectedNodeId);
            edit(_editor);
            if (!ReferenceEquals(before, Project))
            {
                DocumentChanged();
                var selectedAfter = Project.Network.Nodes.FirstOrDefault(node => node.Id == SelectedNodeId);
                if (!ReferenceEquals(selectedBefore, selectedAfter)) ReloadInspector();
            }
            Inform(message);
            return true;
        }
        catch (ArgumentException error)
        {
            editError = error.Message;
            ShowError(error);
            return false;
        }
    }
}
