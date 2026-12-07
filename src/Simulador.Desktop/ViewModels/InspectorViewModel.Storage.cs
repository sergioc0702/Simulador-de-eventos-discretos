using Simulador.Model;

namespace Simulador.Desktop.ViewModels;

public sealed partial class InspectorViewModel
{
    private static readonly StoragePickPlan EmptyPicking = new([]);
    private StoragePickPlan _storagePickPlan = EmptyPicking;
    private bool _storageByOrder;

    public bool StorageByOrder { get => _storageByOrder; set => Edit(ref _storageByOrder, value); }
    public string StorageOrdersCaption => _storagePickPlan.Orders.Length == 0
        ? "Editar pedidos…" : $"Editar pedidos… ({_storagePickPlan.Orders.Length})";
    internal StoragePickPlan StoragePickPlan => _storagePickPlan;

    internal void SetStoragePickPlan(StoragePickPlan plan) => Edit(ref _storagePickPlan, plan, nameof(StorageOrdersCaption));

    private void LoadStoragePicking(StoragePickPlan? plan)
    {
        StorageByOrder = plan is not null;
        SetStoragePickPlan(plan ?? EmptyPicking);
    }
}
