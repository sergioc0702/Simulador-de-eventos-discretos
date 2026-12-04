# Transportadores – plan

> Ejecución nativa (superpowers:executing-plans). Pasos con casillas.

**Goal:** vehículos compartidos que llevan piezas entre elementos según la distancia del plano.
**Spec:** docs/superpowers/specs/2026-12-03-transporters-design.md · **Stack:** C# .NET 10, WPF, xUnit.

## Global Constraints

- Distancia = recta entre centros (m); tiempo = distancia / velocidad; capacidad 1.
- Cantidad 1–1000; velocidad finita > 0; carga/descarga finitas ≥ 0. Textos en español. Sin commits.

## Review Focus

- Destino lleno al llegar el vehículo: espera con la pieza, sin perderla ni duplicarla. → Task 2.
- Máquina en avería con pieza reservada o por recoger: el vehículo espera; nada entra a una máquina averiada. → Task 2.
- Cola con prioridad: llega una pieza más prioritaria mientras se espera el vehículo; se lleva la reservada. → Task 2.
- Ensamblaje como destino: la reserva cuenta por tipo. → Task 2.
- Proyecto con layout parcial: los elementos sin posición usan la posición por defecto. → Task 4.

---

### Task 1: Model
`TransporterPoolDefinition(int Count, double Speed, double LoadTime = 0, double UnloadTime = 0)` con
`MaxCount = 1000` y `Validate()`; `TransporterPoolNodeDefinition`; `FlowNodeKind.Transporters`;
`RoutingDefinition.TransporterId { get; init; }`; `PlantPoint(double X, double Y)`.
Validación de red: el grupo existe y es de transportadores; no rutas hacia ni desde el grupo.

### Task 2: Engine
`NetworkRun(definition, seed, options, positions)`; `TransporterPoolState`; reservas en `NodeState`
(`Reserve/Unreserve`, que cuentan en `CanReceive`/`Accepts`); `NodeState.TakeReserved`; snapshot con
`IsWaitingTransport`, `TransportWaitTime`, `Trips`, `Distance`, tiempos por actividad.
Pruebas (`TransporterTests`): viaje simple con tiempos a mano; dos vehículos, el más cercano; destino
lleno espera; avería en origen; cola con prioridad; ensamblaje; corrida larga con invariantes.

### Task 3: Persistencia
Documento `transporters`, `routing.transporter`, rechazo en v1–v3. Pruebas de ida y vuelta y rechazo.

### Task 4: Application
`PlantGeometry.CompleteLayout`, posiciones al motor en `ProjectRunFactory`, huella 3 × 2, editor
(prefijo «transporte», valores 1 · 1 m/s · 0 · 0).

### Task 5: Desktop
Paleta, inspector, casilla «Usar transportador», dibujo de conexiones con distancia, estados,
resultados, captura `--capture-transporters`.

### Task 6: Documentación y cierre
NETWORK, PERSISTENCE, EDITOR, ROADMAP, DEVELOPMENT (Incremento 19), DESIGN.md, Verify.ps1.
