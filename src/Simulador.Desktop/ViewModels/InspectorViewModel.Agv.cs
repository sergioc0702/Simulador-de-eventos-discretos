using Simulador.Application.Editing;
using Simulador.Model;

namespace Simulador.Desktop.ViewModels;

public sealed partial class InspectorViewModel
{
    private bool _useAgvBattery;
    private string _agvRange = "100", _agvReserve = "10", _agvChargeTime = "60", _agvChargingSlots = "1";

    public bool UseAgvBattery
    {
        get => _useAgvBattery;
        set { Edit(ref _useAgvBattery, value); Raise(nameof(UsesStandardFleet)); }
    }

    public bool UsesStandardFleet => !UseAgvBattery;
    public string AgvRange { get => _agvRange; set => Edit(ref _agvRange, value); }
    public string AgvReserve { get => _agvReserve; set => Edit(ref _agvReserve, value); }
    public string AgvChargeTime { get => _agvChargeTime; set => Edit(ref _agvChargeTime, value); }
    public string AgvChargingSlots { get => _agvChargingSlots; set => Edit(ref _agvChargingSlots, value); }

    private void LoadAgvBattery(AgvBatteryDefinition? battery)
    {
        UseAgvBattery = battery is not null;
        AgvRange = Format(battery?.RangeMetres ?? 100);
        AgvReserve = Format(battery?.ReserveMetres ?? 10);
        AgvChargeTime = Format(battery?.FullChargeSeconds ?? 60);
        AgvChargingSlots = Format(battery?.ChargingSlots ?? 1);
    }

    private AgvBatteryDefinition BuildAgvBattery()
    {
        var settings = new AgvBatteryDefinition(
            PositiveNumber(AgvRange, "Autonomía (m)"),
            EditorNumber.Time(AgvReserve, "Reserva para el regreso"),
            EditorNumber.Duration(AgvChargeTime, "Recarga completa"),
            EditorNumber.Int(AgvChargingSlots, "Puestos de carga"));
        settings.Validate();
        return settings;
    }
}
