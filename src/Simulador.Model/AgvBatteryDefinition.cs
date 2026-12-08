namespace Simulador.Model;

/// <summary>Charge expressed as equivalent metres of movement. Charging time is linear in discharged capacity.</summary>
public sealed record AgvBatteryDefinition(double RangeMetres, double ReserveMetres, double FullChargeSeconds, int ChargingSlots)
{
    public void Validate()
    {
        if (!double.IsFinite(RangeMetres) || RangeMetres <= 0)
            throw new ArgumentException("Autonomía del AGV: escribe una distancia positiva en metros.");
        if (!double.IsFinite(ReserveMetres) || ReserveMetres < 0 || ReserveMetres >= RangeMetres)
            throw new ArgumentException("Reserva del AGV: usa una distancia desde cero y menor que la autonomía.");
        if (!double.IsFinite(FullChargeSeconds) || FullChargeSeconds <= 0)
            throw new ArgumentException("Recarga del AGV: escribe un tiempo positivo en segundos.");
        if (ChargingSlots is < 1 or > TransporterPoolDefinition.MaxCount)
            throw new ArgumentException($"Puestos de carga: escribe un entero entre 1 y {TransporterPoolDefinition.MaxCount:N0}.");
    }
}
