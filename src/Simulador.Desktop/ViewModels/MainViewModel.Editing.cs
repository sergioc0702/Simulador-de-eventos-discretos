using System.Collections.Frozen;
using System.Windows.Input;
using Simulador.Application;
using Simulador.Application.Editing;
using Simulador.Model;

namespace Simulador.Desktop.ViewModels;

internal sealed partial class MainViewModel
{
    private string? _selectedId;
    private FrozenSet<string> _selectedIds = Array.Empty<string>().ToFrozenSet(StringComparer.Ordinal);
    private EditorFragment? _clipboard;
    private int _pasteNumber;

    public string? SelectedNodeId => _selectedId;
    public IReadOnlySet<string> SelectedNodeIds => _selectedIds;
    public string SelectionTitle => _selectedIds.Count > 1 ? $"{_selectedIds.Count} elementos" : Inspector.Title;
    public string SelectionDescription => _selectedIds.Count > 1 ? "Arrastra para mover el grupo. Puedes copiarlo o eliminarlo." : Inspector.Role;
    public ICommand CopyCommand { get; }
    public ICommand PasteCommand { get; }
    public ICommand SelectAllCommand { get; }

    public bool SelectNode(string? id, bool toggle = false, bool preserveExisting = false)
    {
        if (IsBusy && !(IsRunMode && IsRunning)) return false;
        if (!IsBusy && !TryApplyInspector()) return false;
        if (id is not null && !Project.Network.Nodes.Any(node => node.Id == id)) return false;
        if (preserveExisting && id is not null && _selectedIds.Contains(id)) return true;
        if (toggle && id is not null)
        {
            var ids = _selectedIds.ToHashSet(StringComparer.Ordinal);
            if (!ids.Remove(id)) ids.Add(id);
            UpdateSelection(ids, id);
        }
        else UpdateSelection(id is null ? [] : [id], id);
        return true;
    }

    public bool SetSelectedNodes(IEnumerable<string> ids)
    {
        if (IsBusy || !TryApplyInspector()) return false;
        var selected = ids.ToHashSet(StringComparer.Ordinal);
        var existing = Project.Network.Nodes.Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        if (!selected.IsSubsetOf(existing)) return false;
        UpdateSelection(selected);
        return true;
    }

    private void UpdateSelection(IEnumerable<string> ids, string? primary = null)
    {
        _selectedIds = ids.ToFrozenSet(StringComparer.Ordinal);
        _selectedId = primary is not null && _selectedIds.Contains(primary) ? primary : Project.Network.Nodes.FirstOrDefault(node => _selectedIds.Contains(node.Id))?.Id;
        ReloadInspector();
        RefreshPosition();
        Raise(nameof(SelectedNodeId));
        Raise(nameof(SelectedNodeIds));
        RefreshIndicators();
        RefreshPausedLabels();
        Raise(nameof(CanInspectStorage)); Raise(nameof(ShowStorageRunButton));
        RefreshLiveCharts();
        RefreshTitle();
    }

    internal sealed record PortIssue(string Id, string Message);

    internal IEnumerable<PortIssue> ConnectionIssues()
    {
        var nodes = Project.Network.Nodes.ToDictionary(node => node.Id);
        var missing = ElementsWithoutDestination().ToArray();
        foreach (var id in missing)
            yield return new(id, "Falta una conexión de salida.");
        foreach (var node in nodes.Values)
        {
            if (node is WaypointNodeDefinition) continue;
            var routes = node.Routing.Routes;
            if (routes.Count == 0) continue;
            string? issue = node.Routing.Rule switch
            {
                RoutingRule.ByOutput when routes.Count != 2 => "Conecta dos destinos para separar piezas y original.",
                RoutingRule.Fixed when routes.Count > 1 => "Conserva solo un destino fijo.",
                RoutingRule.ShortestQueue when routes.Any(r => nodes.GetValueOrDefault(r.TargetId) is not QueueNodeDefinition)
                    => "La cola más corta requiere que todos los destinos sean colas.",
                RoutingRule.ByType when routes.GroupBy(r => r.Type).Any(g => g.Count() > 1)
                    => "Evita repetir tipos o destinos predeterminados.",
                RoutingRule.ByType when routes.All(r => r.Type.HasValue)
                    => "Sin salida para otros tipos. Comprueba que todos tengan destino.",
                RoutingRule.ByAttribute when routes.All(r => r.HasCondition)
                    => "Sin salida por defecto. Revisa las condiciones de envío.",
                RoutingRule.Weighted or RoutingRule.RandomAvailable when !routes.Any(r => r.Weight > 0)
                    => "Asigna un peso positivo a una salida.",
                _ => null
            };
            if (issue is not null) yield return new(node.Id, issue);
            foreach (var route in routes)
                if (nodes.GetValueOrDefault(route.TargetId) is null or SourceNodeDefinition or WaypointNodeDefinition
                    or OperatorPoolNodeDefinition or TransporterPoolNodeDefinition or ResourceNodeDefinition)
                    yield return new(node.Id, $"Elige otro destino en lugar de «{route.TargetId}».");
        }
        // Fix open ports first: a single missing edge can disconnect an entire line.
        if (missing.Length != 0) yield break;
        foreach (var warning in _editor.FlowWarnings())
            yield return new(warning.Id, warning.Message);
    }

    internal IEnumerable<string> ElementsWithoutDestination() => _editor.ElementsWithoutDestination();

    private void LoadInspector(FlowNodeDefinition? node)
    {
        Inspector.SetOperatorGroups(Project.Network.Nodes.OfType<OperatorPoolNodeDefinition>()
            .ToDictionary(pool => pool.Id, pool => pool.Pool.Count, StringComparer.Ordinal));
        Inspector.SetTransporterGroups(Project.Network.Nodes.Where(NetworkDefinition.CanCarry).Select(group => group.Id));
        Inspector.SetKnownAttributes(Project.Network.AttributeNames);
        Inspector.SetLogicChoices(Project.Network.Nodes.Where(NetworkDefinition.HoldsParts).Select(holder => holder.Id),
            Project.Network.Nodes.OfType<ResourceNodeDefinition>().ToDictionary(resource => resource.Id, resource => resource.Resource.Count, StringComparer.Ordinal));
        Inspector.PreviewSeed = Project.Run.Seed;
        if (node is SourceNodeDefinition) Inspector.SetProducts(Project.Network.Types);
        if (node is ProcessorNodeDefinition)
            Inspector.SetOrigins(Project.Network.Nodes.Where(n => n.Routing.Routes.Any(r => r.TargetId == node.Id)).Select(n => n.Id));
        Inspector.Load(node);
        ConfigureInspector(node);
    }

    private void ReloadInspector()
    {
        LoadInspector(_selectedIds.Count == 1 ? Project.Network.Nodes.FirstOrDefault(node => node.Id == _selectedId) : null);
        Raise(nameof(SelectionTitle));
        Raise(nameof(SelectionDescription));
    }

    private void CopySelection()
    {
        if (IsBusy || !TryApplyInspector()) return;
        try
        {
            _clipboard = _editor.CopyNodes(_selectedIds);
            _pasteNumber = 0;
            CommandManager.InvalidateRequerySuggested();
            Inform($"{_clipboard.Nodes.Count} elementos copiados. Se conservan sus conexiones internas.");
        }
        catch (ArgumentException error) { ShowError(error); }
    }

    /// <summary>Each paste lands 2 m further right and down, so copies never cover the original.</summary>
    private const double PasteStep = 2;

    private void PasteSelection()
    {
        if (IsBusy || _clipboard is null || !TryApplyInspector()) return;
        try
        {
            var number = _pasteNumber + 1;
            var ids = _editor.Paste(_clipboard, new(_clipboard.Origin.X + number * PasteStep, _clipboard.Origin.Y + number * PasteStep));
            _pasteNumber = number;
            IsConnecting = false;
            UpdateSelection(ids);
            DocumentChanged();
            Inform("Grupo pegado con identificadores nuevos. Revisa las salidas que dependían de elementos externos.");
        }
        catch (ArgumentException error) { ShowError(error); }
    }

    public void AddNode(FlowNodeKind kind, NodePosition position, MachinePreset preset = MachinePreset.Simple)
    {
        if (IsBusy || !TryApplyInspector()) return;
        try
        {
            var id = _editor.AddNode(kind, position, preset);
            UpdateSelection([id], id);
            DocumentChanged();
            Inform("Elemento agregado. Conéctalo y ajusta sus propiedades.");
        }
        catch (ArgumentException error) { ShowError(error); }
    }

    public void MoveNode(string id, NodePosition position) => MoveNodes(new Dictionary<string, NodePosition> { [id] = position });

    public void MoveNodes(IReadOnlyDictionary<string, NodePosition> positions)
    {
        if (IsBusy || !TryApplyInspector()) return;
        try
        {
            var before = Project;
            _editor.MoveNodes(positions);
            if (ReferenceEquals(before, Project)) return;
            // Transporters and walking operators travel the distances of the plant, so moving changes their run.
            if (PlantGeometry.UsesDistances(Project.Network)) DiscardRun();
            Raise(nameof(Project)); RefreshTitle(); RefreshPosition();
        }
        catch (ArgumentException error) { ShowError(error); }
    }

    public void Connect(string source, string target)
    {
        if (IsBusy || !TryApplyInspector()) return;
        try
        {
            _editor.Connect(source, target);
            DocumentChanged();
            ReloadInspector();
            Inform(Project.Network.Nodes.Any(node => node.Id == source && node is WaypointNodeDefinition)
                ? "Tramo de pasillo creado. Puedes configurar su sentido y exclusión en el inspector del punto de origen."
                : "Conexión creada. Con varias salidas, la regla inicial es alternancia.");
        }
        catch (ArgumentException error) { ShowError(error); }
    }

    private void DeleteSelected()
    {
        if (IsBusy || _selectedIds.Count == 0 || !TryApplyInspector()) return;
        var calendar = Project.Run.Calendar;
        var keepCalendarDraft = CalendarChanged;
        var affected = Project.Dashboard.Cards.Count(c => !c.Missing && _selectedIds.Contains(c.NodeId));
        _editor.RemoveNodes(_selectedIds);
        if (!keepCalendarDraft && !ReferenceEquals(calendar, Project.Run.Calendar)) ResetCalendarFields();
        UpdateSelection([]);
        DocumentChanged();
        Inform(affected > 0 ? $"Tarjetas sin equipo en el tablero: {affected}. Deshacer recupera los vínculos." : "Selección y conexiones asociadas eliminadas. Deshacer restaura el grupo completo.");
    }

    private bool TryApplyInspector()
    {
        if (!Inspector.IsDirty) return true;
        try
        {
            var node = BuildInspectorNode();
            if (node is not null)
            {
                var before = Project;
                _editor.ReplaceNode(node);
                if (!ReferenceEquals(before, Project)) DocumentChanged();
                LoadInspector(node);
            }
            // A corrected value replaces the error it caused.
            if (IsError) Inform("Propiedades aplicadas.");
            RefreshTitle();
            return true;
        }
        catch (ArgumentException error) { AdvancedInspector = true; InspectorError = error.Message; ShowError(error); return false; }
    }

    private FlowNodeDefinition? BuildInspectorNode()
    {
        var node = Inspector.Build();
        if (node is not null && node.Routing.Rule == RoutingRule.ShortestQueue && node.Routing.Routes.Any(route => Project.Network.Nodes.First(target => target.Id == route.TargetId) is not QueueNodeDefinition))
            throw new ArgumentException("La regla de cola más corta necesita solo colas como destino.");
        return node;
    }
}
