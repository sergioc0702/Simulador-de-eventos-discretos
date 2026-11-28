using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using Simulador.Application.Editing;
using Simulador.Model;

namespace Simulador.Desktop.ViewModels;

public sealed record Choice<T>(T Value, string Label);

public sealed class RouteViewModel : ObservableObject
{
    private string _weight;
    public RouteViewModel(string targetId, double weight)
    {
        TargetId = targetId;
        _weight = weight.ToString("R", CultureInfo.InvariantCulture);
    }
    public string TargetId { get; }
    public string Weight { get => _weight; set => Set(ref _weight, value); }
}

public sealed class InspectorViewModel : ObservableObject
{
    private FlowNodeDefinition? _node;
    private bool _loading;
    private bool _isDirty;
    private string _firstArrival = "0", _interval = "1", _count = "1", _priority = "0", _processingTime = "1", _capacity = "1";
    private bool _unlimited = true;
    private Choice<RoutingRule> _routingChoice;
    private Choice<QueueDiscipline> _disciplineChoice;
    private RouteViewModel? _selectedRoute;
    private readonly HashSet<RouteViewModel> _observedRoutes = [];

    public InspectorViewModel()
    {
        _routingChoice = RoutingOptions[0];
        _disciplineChoice = DisciplineOptions[0];
        Routes.CollectionChanged += RoutesChanged;
    }

    public IReadOnlyList<Choice<RoutingRule>> RoutingOptions { get; } = Array.AsReadOnly(new[]
    {
        new Choice<RoutingRule>(RoutingRule.Fixed, "Destino fijo"),
        new Choice<RoutingRule>(RoutingRule.RoundRobin, "Por turnos"),
        new Choice<RoutingRule>(RoutingRule.ShortestQueue, "Cola más corta"),
        new Choice<RoutingRule>(RoutingRule.Weighted, "Por pesos")
    });
    public IReadOnlyList<Choice<QueueDiscipline>> DisciplineOptions { get; } = Array.AsReadOnly(new[]
    {
        new Choice<QueueDiscipline>(QueueDiscipline.Fifo, "FIFO · orden de llegada"),
        new Choice<QueueDiscipline>(QueueDiscipline.Priority, "Prioridad")
    });
    public bool HasNode => _node is not null;
    public bool HasRouting => _node is not null and not SinkNodeDefinition;
    public bool IsSource => _node is SourceNodeDefinition;
    public bool IsQueue => _node is QueueNodeDefinition;
    public bool IsProcessor => _node is ProcessorNodeDefinition;
    public bool IsDirty { get => _isDirty; private set => Set(ref _isDirty, value); }
    public string Title => _node?.Id ?? "Sin selección";
    public string Role => _node switch
    {
        SourceNodeDefinition => "Entrada", QueueNodeDefinition => "Cola",
        ProcessorNodeDefinition => "Máquina", SinkNodeDefinition => "Salida", _ => "Selecciona un elemento"
    };
    public string FirstArrival { get => _firstArrival; set => Edit(ref _firstArrival, value); }
    public string Interval { get => _interval; set => Edit(ref _interval, value); }
    public string Count { get => _count; set => Edit(ref _count, value); }
    public string Priority { get => _priority; set => Edit(ref _priority, value); }
    public string ProcessingTime { get => _processingTime; set => Edit(ref _processingTime, value); }
    public string Capacity { get => _capacity; set => Edit(ref _capacity, value); }
    public bool Unlimited { get => _unlimited; set => Edit(ref _unlimited, value); }
    public Choice<RoutingRule> RoutingChoice { get => _routingChoice; set => Edit(ref _routingChoice, value); }
    public Choice<QueueDiscipline> DisciplineChoice { get => _disciplineChoice; set => Edit(ref _disciplineChoice, value); }
    public ObservableCollection<RouteViewModel> Routes { get; } = [];
    public RouteViewModel? SelectedRoute { get => _selectedRoute; set => Set(ref _selectedRoute, value); }

    public void Load(FlowNodeDefinition? node)
    {
        _loading = true;
        try
        {
            _node = node;
            FirstArrival = "0"; Interval = "1"; Count = "1"; Priority = "0"; ProcessingTime = "1"; Capacity = "1"; Unlimited = true;
            RoutingChoice = RoutingOptions.Single(x => x.Value == (node?.Routing.Rule ?? RoutingRule.Fixed));
            DisciplineChoice = DisciplineOptions[0];
            if (node is SourceNodeDefinition source)
            {
                FirstArrival = Format(source.Source.FirstArrivalTime);
                Interval = Format(source.Source.ArrivalInterval);
                Count = source.Source.Count.ToString(CultureInfo.InvariantCulture);
                Priority = source.Source.Priority.ToString(CultureInfo.InvariantCulture);
            }
            if (node is QueueNodeDefinition queue)
            {
                Unlimited = queue.Queue.Capacity is null;
                Capacity = (queue.Queue.Capacity ?? 1).ToString(CultureInfo.InvariantCulture);
                DisciplineChoice = DisciplineOptions.Single(x => x.Value == queue.Queue.Discipline);
            }
            if (node is ProcessorNodeDefinition processor) ProcessingTime = Format(processor.Processor.ProcessingTime);
            SelectedRoute = null;
            Routes.Clear();
            if (node is not null)
                foreach (var route in node.Routing.Routes) Routes.Add(new RouteViewModel(route.TargetId, route.Weight));
            foreach (var name in new[] { nameof(HasNode), nameof(HasRouting), nameof(IsSource), nameof(IsQueue), nameof(IsProcessor), nameof(Title), nameof(Role) }) Raise(name);
        }
        finally { _loading = false; IsDirty = false; }
    }

    public FlowNodeDefinition? Build()
    {
        if (_node is null) return null;
        if (_node is SinkNodeDefinition) return _node;
        var routing = BuildRouting();
        return _node switch
        {
            SourceNodeDefinition source => source with { Source = new SourceDefinition(
                EditorNumber.Time(FirstArrival, "Primera llegada"), EditorNumber.Time(Interval, "Intervalo"),
                EditorNumber.Count(Count, "Cantidad"), EditorNumber.Int(Priority, "Prioridad")), Routing = routing },
            QueueNodeDefinition queue => queue with { Queue = new QueueDefinition(BuildCapacity(), DisciplineChoice.Value), Routing = routing },
            ProcessorNodeDefinition processor => processor with { Processor = new ProcessorDefinition(EditorNumber.Time(ProcessingTime, "Tiempo de proceso")), Routing = routing },
            _ => throw new ArgumentException("El tipo de nodo no es compatible con el inspector.")
        };
    }

    public void RemoveSelectedRoute()
    {
        if (SelectedRoute is null) return;
        Routes.Remove(SelectedRoute);
        SelectedRoute = null;
    }

    private int? BuildCapacity()
    {
        if (Unlimited) return null;
        var capacity = EditorNumber.Int(Capacity, "Capacidad");
        if (capacity <= 0) throw new ArgumentException("Capacidad: escriba un entero mayor que cero o active Sin límite.");
        return capacity;
    }

    private RoutingDefinition BuildRouting()
    {
        var rule = RoutingChoice.Value;
        if (!Enum.IsDefined(rule)) throw new ArgumentException("Seleccione una regla de destino válida.");
        if (rule == RoutingRule.Fixed && Routes.Count > 1)
            throw new ArgumentException("Destino fijo: conserve un solo destino o seleccione otra regla.");
        var routes = Routes.Select(route => new RouteDefinition(route.TargetId, EditorNumber.Time(route.Weight, $"Peso de {route.TargetId}"))).ToArray();
        if (rule == RoutingRule.Weighted && routes.Length > 0)
        {
            var total = routes.Sum(route => route.Weight);
            if (!double.IsFinite(total) || total <= 0)
                throw new ArgumentException("Pesos: use al menos un peso mayor que cero y reduzca los valores si su suma es demasiado grande.");
        }
        if (!Enum.IsDefined(DisciplineChoice.Value)) throw new ArgumentException("Seleccione una disciplina de cola válida.");
        return new RoutingDefinition(rule, routes);
    }

    private void RoutesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (var route in _observedRoutes.Where(route => !Routes.Contains(route)).ToArray())
        { route.PropertyChanged -= RouteChanged; _observedRoutes.Remove(route); }
        foreach (var route in Routes)
            if (_observedRoutes.Add(route)) route.PropertyChanged += RouteChanged;
        MarkDirty();
    }
    private void RouteChanged(object? sender, PropertyChangedEventArgs e) => MarkDirty();
    private void MarkDirty() { if (!_loading && HasNode) IsDirty = true; }
    private void Edit<T>(ref T field, T value, [CallerMemberName] string? name = null)
    { if (Set(ref field, value, name)) MarkDirty(); }
    private static string Format(double value) => value.ToString("R", CultureInfo.InvariantCulture);
}
