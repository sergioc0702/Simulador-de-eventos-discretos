using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using Simulador.Desktop.Commands;
using Simulador.Model;
using Simulador.Model.Expressions;

namespace Simulador.Desktop.ViewModels;

/// <summary>One change of an assign block: the attribute, whether it sets or adds, the only type it applies to and the value.</summary>
public sealed class ChangeViewModel : ObservableObject
{
    private static readonly IReadOnlyList<Choice<ChangeOperation>> Operations = Array.AsReadOnly(new[]
    {
        new Choice<ChangeOperation>(ChangeOperation.Set, "Fija el valor (=)"),
        new Choice<ChangeOperation>(ChangeOperation.Add, "Suma al valor (+=)")
    });
    private Choice<ChangeOperation> _operationChoice;
    private string _type;

    public ChangeViewModel(string name, ChangeOperation operation, int? type, Action remove)
    {
        Name = name;
        _operationChoice = Operations.Single(option => option.Value == operation);
        _type = type?.ToString(CultureInfo.InvariantCulture) ?? "";
        RemoveCommand = new RelayCommand(remove);
    }

    public string Name { get; }
    public IReadOnlyList<Choice<ChangeOperation>> OperationOptions => Operations;
    public Choice<ChangeOperation> OperationChoice { get => _operationChoice; set => Set(ref _operationChoice, value); }
    /// <summary>Only parts of this type change; empty means every part.</summary>
    public string Type { get => _type; set => Set(ref _type, value); }
    public DistributionEditorViewModel Editor { get; } = new();
    public ICommand RemoveCommand { get; }
}

// The logic blocks: assign, wait, take and release a resource, synchronize, and the resource itself.
public sealed partial class InspectorViewModel
{
    private static readonly IReadOnlyList<Choice<WaitRule>> WaitRules = Array.AsReadOnly(new[]
    {
        new Choice<WaitRule>(WaitRule.UntilBelow, "Hasta que otro elemento tenga menos de…"),
        new Choice<WaitRule>(WaitRule.Batch, "Juntar grupos de…")
    });
    private Choice<WaitRule> _waitRuleChoice = WaitRules[0];
    private string _waitCount = "5", _acquireUnits = "1", _resourceUnits = "1", _matchAttribute = "";
    private string _newChangeName = "peso", _changeError = "", _newType = "2";
    private string? _waitWatched, _resourceChoice;
    private bool _hasNewType, _hasMatchAttribute;
    private ICommand? _addChangeCommand;
    private IReadOnlyList<string> _holders = [];
    private IReadOnlyDictionary<string, int> _resourceSizes = new Dictionary<string, int>();

    public bool IsAssign => _node is AssignNodeDefinition;
    public bool IsWait => _node is WaitNodeDefinition;
    public bool IsAcquire => _node is AcquireNodeDefinition;
    public bool IsRelease => _node is ReleaseNodeDefinition;
    public bool IsSynchronize => _node is SynchronizeNodeDefinition;
    public bool IsResource => _node is ResourceNodeDefinition;
    /// <summary>A block that takes resources keeps its part until it has the units: it cannot hand it to a vehicle.</summary>
    public bool CanUseTransporter => HasRouting && !IsAcquire;

    /// <summary>Assign: the changes, applied in order to each part that passes.</summary>
    public ObservableCollection<ChangeViewModel> Changes { get; } = [];
    public string NewChangeName { get => _newChangeName; set => Set(ref _newChangeName, value); }
    public string ChangeError { get => _changeError; private set => Set(ref _changeError, value); }
    public ICommand AddChangeCommand => _addChangeCommand ??= new RelayCommand(AddChange);
    /// <summary>Assign: the part becomes this type after the changes.</summary>
    public bool HasNewType { get => _hasNewType; set => Edit(ref _hasNewType, value); }
    public string NewType { get => _newType; set => Edit(ref _newType, value); }

    public IReadOnlyList<Choice<WaitRule>> WaitRuleOptions => WaitRules;
    public Choice<WaitRule> WaitRuleChoice
    {
        get => _waitRuleChoice;
        set { Edit(ref _waitRuleChoice, value); Raise(nameof(IsUntilBelow)); Raise(nameof(WaitSummary)); Raise(nameof(WaitCountLabel)); Raise(nameof(WaitHint)); }
    }
    public bool IsUntilBelow => _waitRuleChoice.Value == WaitRule.UntilBelow;
    public string WaitCountLabel => IsUntilBelow ? "Menos de (piezas)" : "Piezas por grupo";
    public string WaitHint => IsUntilBelow
        ? "Las piezas esperan en orden de llegada. Cuenta lo que hay en el elemento vigilado más lo que ya va hacia él: sirve para limitar las piezas en curso."
        : "Salen juntas en cuanto hay un grupo completo; las que llegan después esperan el siguiente.";
    /// <summary>Wait: «menos de» this many in the watched element, or the size of each group.</summary>
    public string WaitCount { get => _waitCount; set { Edit(ref _waitCount, value); Raise(nameof(WaitSummary)); } }
    public string? WaitWatched { get => _waitWatched; set { Edit(ref _waitWatched, value); Raise(nameof(WaitSummary)); } }
    /// <summary>Elements a wait block can watch: those that keep parts, other than the block itself.</summary>
    public IReadOnlyList<string> WatchableElements => _holders.Where(id => id != _node?.Id).ToArray();
    /// <summary>What the wait block does with the values as typed, or empty while the count is invalid.</summary>
    public string WaitSummary
    {
        get
        {
            if (!TryCount(WaitCount, 1, WaitDefinition.MaxCount, out var count)) return "";
            if (WaitRuleChoice.Value == WaitRule.Batch) return $"Deja salir las piezas de {count:N0} en {count:N0}.";
            return WaitWatched is { Length: > 0 } watched
                ? $"Deja pasar una pieza cuando «{watched}» tiene menos de {count:N0}."
                : "Elige qué elemento vigila.";
        }
    }

    /// <summary>Resources of the plant, for take and release blocks to choose from.</summary>
    public IReadOnlyList<string> Resources { get; private set; } = [];
    public string? ResourceChoice { get => _resourceChoice; set => Edit(ref _resourceChoice, value); }
    public string AcquireUnits { get => _acquireUnits; set => Edit(ref _acquireUnits, value); }
    /// <summary>Resource: how many units it has.</summary>
    private ResourceDispatch _resourceRule;
    public ResourceDispatch ResourceRule { get => _resourceRule; set => Edit(ref _resourceRule, value); }
    public IReadOnlyList<Choice<ResourceDispatch>> ResourceRules { get; } =
    [
        new(ResourceDispatch.Fifo, "Orden de llegada"),
        new(ResourceDispatch.Priority, "Prioridad de la pieza"),
        new(ResourceDispatch.FirstFit, "Primera solicitud que cabe")
    ];
    public string ResourceUnits { get => _resourceUnits; set => Edit(ref _resourceUnits, value); }
    /// <summary>Synchronize: only parts with the same value of this attribute go together.</summary>
    public bool HasMatchAttribute { get => _hasMatchAttribute; set => Edit(ref _hasMatchAttribute, value); }
    public string MatchAttribute { get => _matchAttribute; set => Edit(ref _matchAttribute, value); }

    /// <summary>Sets, before <see cref="Load"/>, the elements that keep parts and the resources (id → units).</summary>
    public void SetLogicChoices(IEnumerable<string> holders, IReadOnlyDictionary<string, int> resources)
    {
        _holders = holders.Order(StringComparer.CurrentCulture).ToArray();
        _resourceSizes = resources;
        Resources = resources.Keys.Order(StringComparer.CurrentCulture).ToArray();
        Raise(nameof(WatchableElements));
        Raise(nameof(Resources));
    }

    private void LoadLogic(FlowNodeDefinition? node)
    {
        Changes.Clear(); NewChangeName = "peso"; ChangeError = ""; HasNewType = false; NewType = "2";
        WaitRuleChoice = WaitRules[0]; WaitCount = "5"; WaitWatched = null;
        ResourceRule = ResourceDispatch.Fifo; ResourceChoice = null; AcquireUnits = "1"; ResourceUnits = "1";
        HasMatchAttribute = false; MatchAttribute = KnownAttributes.FirstOrDefault() ?? "";
        switch (node)
        {
            case AssignNodeDefinition { Assign: var assign }:
                foreach (var change in assign.Changes ?? []) CreateChange(change.Name, change.Operation, change.Type).Editor.Load(change.Value);
                HasNewType = assign.NewType is not null;
                NewType = (assign.NewType ?? 2).ToString(CultureInfo.InvariantCulture);
                break;
            case WaitNodeDefinition { Wait: var wait }:
                WaitRuleChoice = WaitRules.Single(option => option.Value == wait.Rule);
                WaitCount = wait.Count.ToString(CultureInfo.InvariantCulture);
                WaitWatched = wait.WatchedId;
                LoadCapacity(wait.Capacity);
                break;
            case AcquireNodeDefinition { Acquire: var acquire }:
                ResourceChoice = acquire.ResourceId.Length == 0 ? null : acquire.ResourceId;
                AcquireUnits = acquire.Units.ToString(CultureInfo.InvariantCulture);
                LoadCapacity(acquire.Capacity);
                break;
            case ReleaseNodeDefinition { Release: var release }:
                ResourceChoice = release.ResourceId.Length == 0 ? null : release.ResourceId;
                break;
            case SynchronizeNodeDefinition { Synchronize.MatchAttribute: { } match }:
                HasMatchAttribute = true;
                MatchAttribute = match;
                break;
            case ResourceNodeDefinition { Resource: var resource }:
                ResourceRule = resource.Dispatch;
                ResourceUnits = resource.Count.ToString(CultureInfo.InvariantCulture);
                break;
        }
        foreach (var name in new[] { nameof(IsAssign), nameof(IsWait), nameof(IsAcquire), nameof(IsRelease), nameof(IsSynchronize), nameof(IsResource),
                     nameof(CanUseTransporter), nameof(IsUntilBelow), nameof(WaitSummary), nameof(WaitCountLabel), nameof(WaitHint), nameof(WatchableElements) })
            Raise(name);
    }

    private void LoadCapacity(int? capacity)
    {
        Unlimited = capacity is null;
        Capacity = (capacity ?? 1).ToString(CultureInfo.InvariantCulture);
    }

    private AssignDefinition BuildAssign()
    {
        var changes = Changes.Select(change => new AttributeChange(change.Name, change.OperationChoice.Value, change.Editor.Build($"Cambio de {change.Name}"))
        {
            Type = string.IsNullOrWhiteSpace(change.Type) ? null : TypeNumber(change.Type.Trim(), $"Cambio de {change.Name} · solo el tipo")
        }).ToArray();
        int? type = HasNewType ? TypeNumber((NewType ?? "").Trim(), "Tipo nuevo") : null;
        return new AssignDefinition { Changes = changes.Length == 0 ? null : changes, NewType = type };
    }

    private WaitDefinition BuildWait()
    {
        if (!TryCount(WaitCount, 1, WaitDefinition.MaxCount, out var count))
            throw new ArgumentException($"Cantidad: escribe un entero entre 1 y {WaitDefinition.MaxCount:N0}.");
        var capacity = BuildCapacity();
        var rule = WaitRuleChoice.Value;
        if (rule == WaitRule.Batch && capacity < count)
            throw new ArgumentException($"Capacidad: con grupos de {count:N0}, deja lugar para al menos {count:N0} piezas.");
        return new WaitDefinition(rule, count, rule == WaitRule.UntilBelow ? WaitWatched : null, capacity);
    }

    private AcquireDefinition BuildAcquire()
    {
        var resource = ResourceChoice ?? "";
        if (!TryCount(AcquireUnits, 1, ResourceDefinition.MaxCount, out var units))
            throw new ArgumentException($"Unidades que toma: escribe un entero entre 1 y {ResourceDefinition.MaxCount:N0}.");
        if (_resourceSizes.TryGetValue(resource, out var size) && units > size)
            throw new ArgumentException($"Unidades que toma: pides {units:N0} y «{resource}» solo tiene {size:N0}.");
        return new AcquireDefinition(resource, units, BuildCapacity());
    }

    private ResourceDefinition BuildResource()
    {
        if (!TryCount(ResourceUnits, 1, ResourceDefinition.MaxCount, out var units))
            throw new ArgumentException($"Unidades: escribe un entero entre 1 y {ResourceDefinition.MaxCount:N0}.");
        return new ResourceDefinition(units) { Dispatch = ResourceRule };
    }

    private SynchronizeDefinition BuildSynchronize()
    {
        if (!HasMatchAttribute) return new SynchronizeDefinition();
        var name = (MatchAttribute ?? "").Trim();
        if (!AttributeAssignment.IsName(name))
            throw new ArgumentException("Emparejar por: escribe el nombre de un atributo, por ejemplo orden.");
        return new SynchronizeDefinition(name);
    }

    private static bool TryCount(string? text, int min, int max, out int value) =>
        int.TryParse((text ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) && value >= min && value <= max;

    private void AddChange()
    {
        var name = (NewChangeName ?? "").Trim();
        if (!AttributeAssignment.IsName(name))
        {
            ChangeError = $"El nombre empieza con una letra y usa letras, números o _, hasta {AttributeAssignment.MaxName} caracteres: peso, largo_cm.";
            return;
        }
        if (ExpressionParser.IsReserved(name) && !KnownAttributes.Contains(name, StringComparer.Ordinal))
        {
            ChangeError = $"«{name}» es una palabra reservada. Elige otro nombre.";
            return;
        }
        if (Changes.Count >= AssignDefinition.MaxChanges)
        {
            ChangeError = $"Un bloque Asignar hace como máximo {AssignDefinition.MaxChanges} cambios.";
            return;
        }
        ChangeError = "";
        CreateChange(name, ChangeOperation.Set, null).Editor.Load(new ConstantDistribution(1));
        MarkDirty();
    }

    private ChangeViewModel CreateChange(string name, ChangeOperation operation, int? type)
    {
        ChangeViewModel? created = null;
        created = new ChangeViewModel(name, operation, type, () => { if (Changes.Remove(created!)) MarkDirty(); });
        created.Editor.PropertyChanged += (_, _) => MarkDirty();
        created.PropertyChanged += (_, _) => MarkDirty();
        Changes.Add(created);
        return created;
    }
}
