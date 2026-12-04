# Cintas transportadoras – plan de implementación

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** elemento «Cinta» con largo, velocidad y espacio entre piezas, con acumulación y bloqueo.

**Architecture:** nuevo `ConveyorNodeDefinition` en Model; `ConveyorState : NodeState` en Engine que
calcula llegada al final y entrada siguiente con fórmulas cerradas y las programa en el calendario;
formato v4, editor y resultados como una cola.

**Tech Stack:** C# .NET 10, WPF, xUnit.

**Spec:** docs/superpowers/specs/2026-12-02-conveyors-design.md

## Global Constraints

- Largo y velocidad finitos y > 0; espacio finito, > 0 y ≤ largo; capacidad ⌊L/s⌋ + 1 ≤ 100 000.
- Llegada al final: max(entrada + L/v, última salida + s/v). Entrada: max(entrada de la última + s/v,
  última salida + ((m + 1)·s − L)/v), solo si m·s ≤ L.
- FIFO estricto; el tiempo en la cinta no suma espera.
- Textos de la interfaz en español; formato v4 aún sin publicar, v1–v3 lo rechazan.
- Sin commits salvo que el usuario lo pida.

## Review Focus

- Destino bloqueado mucho tiempo: la cinta se llena (capacidad exacta) y bloquea a la fuente; al
  liberar, las piezas salen separadas s/v. → prueba en Task 2.
- Varias piezas entrando en el mismo instante (fuente por lotes): solo entra una; las demás esperan
  s/v cada una. → prueba en Task 2.
- Espacio igual al largo: capacidad 2 (una en cada extremo). → prueba en Task 1 y 2.
- Corrida larga con azar: WIP = suma de contenidos y nunca más piezas que la capacidad. → Task 2.
- Borrar o pegar cintas en el editor conserva sus datos. → Task 4.

---

### Task 1: Modelo y validación

**Files:** Modify `src/Simulador.Model/FlowNodeDefinition.cs`, `NodeSettings.cs`, `NetworkDefinition.cs`.
Test: `tests/Simulador.Engine.Tests/ConveyorTests.cs`.

**Produces:** `FlowNodeKind.Conveyor`; `ConveyorDefinition(double Length, double Speed, double Spacing)`
con `MaxCapacity = 100_000`, `int Capacity`, `double TravelTime`, `Validate(string name)`;
`ConveyorNodeDefinition(string Id, ConveyorDefinition Conveyor, RoutingDefinition Routing)`.

- [ ] Prueba `Conveyor_definition_is_validated`: (10,1,1) → Capacity 11, TravelTime 10; (10,1,10) →
  Capacity 2; rechaza largo/velocidad/espacio ≤ 0, NaN, ∞, espacio > largo y (100 000, 1, 0,5).
- [ ] Implementar y ver pasar.

### Task 2: Motor

**Files:** Create `src/Simulador.Engine/Flow/ConveyorState.cs`; modify `NetworkRun.cs` (CreateNode).
Test: `ConveyorTests.cs`.

**Consumes:** Task 1. **Produces:** snapshot de cola (contenido, medias, lleno, bloqueado).

- [ ] Pruebas con fuente → cinta (10 m, 1 m/s, 1 m) → salida:
  - `A_part_takes_length_over_speed`: llegadas 0 y 5 → salen en 10 y 15; permanencia 10, espera 0.
  - `Parts_entering_together_are_spaced`: lote de 3 en t=0 → salen en 10, 11, 12.
  - `A_blocked_belt_accumulates_and_fills`: cinta (4 m, 1, 1) → máquina de proceso 100 sin cola,
    llegadas cada 0,5: capacidad 5 llena en la cinta, la fuente queda bloqueada, y tras la salida de
    la máquina la siguiente pieza llega 1 s después.
  - `Spacing_equal_to_length_holds_two`.
  - `Long_random_run_keeps_invariants`: llegadas exponenciales, máquina exponencial con averías,
    20 000 s; contenido ≤ capacidad en todo momento, WIP = suma de contenidos.
- [ ] Implementar `ConveyorState`: `LinkedList`/cola de (entidad, entrada), `_lastDeparture`,
  evento de llegada del frente (`_frontReady`), evento de entrada que llama `NotifyUpstream`.
  `Peek` devuelve el frente solo si `Now >= _frontReady`; `CanReceive` = m·s ≤ L y Now ≥ entrada.
- [ ] Ver pasar todas las pruebas del motor.

### Task 3: Formato v4

**Files:** `src/Simulador.Infrastructure/Projects/*` (documento, codec "conveyor", mapper).
Test: `tests/Simulador.Persistence.Tests/ConveyorFormatTests.cs`.

- [ ] Ida y vuelta de `{"kind":"conveyor","conveyor":{"length":10,"speed":1,"spacing":1}}`; v3 lo
  rechaza; `conveyor` en otro tipo es InvalidNode; falta un campo → error.
- [ ] Implementar y ver pasar.

### Task 4: Editor y resultados

**Files:** `EditorDocument.cs` (prefijo "cinta", defaults 10/1/1, SameConfiguration),
`GraphSurface.cs` (color y estado «n de N · Recorrido 10 s»), `InspectorViewModel.cs`,
`MainWindow.xaml`, `ResultsViewModel.cs`, `App.xaml.cs`/`MainWindow.xaml.cs` (`--capture-conveyor`).
Tests: `tests/Simulador.Application.Tests/EditorConveyorTests.cs`,
`tests/Simulador.Desktop.Tests/ConveyorEditorTests.cs`.

- [ ] Pruebas: agregar cinta crea defaults; pegar conserva datos; inspector valida en español
  («Largo (m): …», «Espacio entre piezas: no puede superar el largo.») y muestra «Recorrido 10 s ·
  caben 11 piezas»; resultados muestran estado «Bloqueada/Llena/Moviendo/Vacía».
- [ ] Implementar, ver pasar, captura y revisión visual.

### Task 5: Documentación y cierre

- [ ] NETWORK, PERSISTENCE, ROADMAP, DEVELOPMENT (Incremento 17), Verify.ps1, rendimiento A/B.
