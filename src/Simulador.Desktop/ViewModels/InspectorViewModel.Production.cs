using System.Collections.ObjectModel;
using System.Windows.Input;
using Simulador.Desktop.Commands;
using Simulador.Engine;
using Simulador.Model;

namespace Simulador.Desktop.ViewModels;

public sealed class IngredientDraft(string type, string amount, Action remove) : ObservableObject
{
    private string _type = type, _amount = amount, _origin = "";
    public string Origin { get => _origin; set => Set(ref _origin, value); }
    public string Type { get => _type; set => Set(ref _type, value); }
    public string Amount { get => _amount; set => Set(ref _amount, value); }
    public ICommand Remove { get; } = new RelayCommand(remove);
}

public sealed partial class InspectorViewModel
{
    private bool _syncRecipe, _keepParts;
    public bool KeepParts { get => _keepParts; set { if (value) PackIntoContainer = false; Edit(ref _keepParts, value); } }
    public IReadOnlyList<string> Origins { get; private set; } = [];
    internal void SetOrigins(IEnumerable<string> origins)
    {
        Origins = origins.ToArray();
        Raise(nameof(Origins));
    }
    public string? PickProduct
    {
        get => null;
        set { if (!string.IsNullOrWhiteSpace(value)) EntityTypes = value; }
    }
    private string _preview = "";
    public int PreviewSeed { get; set; } = 42;
    public string PreviewText { get => _preview; private set => Set(ref _preview, value); }
    public ICommand PreviewCommand { get; }
    public ICommand AddIngredientCommand { get; }
    public ObservableCollection<IngredientDraft> Ingredients { get; } = [];
    public IReadOnlyList<Choice<string>> Products { get; private set; } = [];

    internal void SetProducts(IReadOnlyList<EntityTypeDefinition> types)
    {
        Products = types.Select(t => new Choice<string>(t.Type.ToString(), $"{t.Type} · {t.Name}")).ToArray();
        Raise(nameof(Products));
    }

    private void Preview()
    {
        if (_node is not SourceNodeDefinition source || !IsIntervalArrival) return;
        try
        {
            var settings = BuildSource(source.Source);
            var times = ArrivalPreview.Times(source.Id, settings, PreviewSeed);
            PreviewText = times.Count == 0 ? "No se generan piezas." :
                $"Sin bloqueos · semilla {PreviewSeed} · segundos\n" + string.Join(" · ", times.Select(t => t.ToString("0.###")));
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or OverflowException)
        {
            PreviewText = e.Message;
        }
    }

    private void ReadIngredients(string? recipe)
    {
        _syncRecipe = true;
        try
        {
            var origins = Ingredients.Select(i => i.Origin).ToArray();
            Ingredients.Clear();
            foreach (var pair in (recipe ?? "").Split([';', '\n'], StringSplitOptions.RemoveEmptyEntries))
            {
                var fields = pair.Split(':', 2);
                AddIngredient(fields[0].Trim(), fields.Length == 1 ? "1" : fields[1].Trim());
                if (Ingredients.Count <= origins.Length) Ingredients[^1].Origin = origins[Ingredients.Count - 1];
            }
        }
        finally { _syncRecipe = false; }
    }

    private void AddIngredient(string type, string amount)
    {
        IngredientDraft? row = null;
        row = new IngredientDraft(type, amount, () => { Ingredients.Remove(row!); WriteIngredients(); });
        row.PropertyChanged += (_, _) => WriteIngredients();
        Ingredients.Add(row);
        WriteIngredients();
    }

    private void WriteIngredients()
    {
        if (_syncRecipe) return;
        _syncRecipe = true;
        try { AssemblyRecipe = string.Join("; ", Ingredients.Select(x => $"{x.Type}:{x.Amount}")); }
        finally { _syncRecipe = false; }
    }
}
