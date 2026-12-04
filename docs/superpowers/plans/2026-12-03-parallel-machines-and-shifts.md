# Máquinas con varias piezas a la vez y turnos – plan

> Ejecución nativa (superpowers:executing-plans). Sin commits.

**Goal:** puestos en paralelo dentro de una máquina y horarios de trabajo por máquina.
**Spec:** docs/superpowers/specs/2026-12-03-parallel-machines-and-shifts-design.md · **Stack:** C# .NET 10, WPF, xUnit.

## Global Constraints

- Con capacidad 1 y sin turnos, todo es idéntico a antes (mismas pruebas, mismos números).
- Textos en español. Sin commits.

## Review Focus

- Avería durante un turno detenido y reparación fuera de turno: no reanuda hasta el turno. → Task 2.
- Pieza esperando operarios al detenerse el turno: retira el pedido y vuelve a pedir. → Task 2.
- Transportador que llega fuera de turno: espera con la pieza hasta que empieza el turno. → Task 2.
- Periodos que se tocan, también a través del fin de ciclo (22:00-24:00 y 0:00-6:00). → Task 2.
- Lote incompleto con espera máxima vencida fuera de turno: empieza al empezar el turno. → Task 2.

### Task 1: Model + Engine (piezas a la vez)
`Capacity`, validación de exclusión con lote/ensamblar/separar; `ProcessorState` con puestos,
`IOperatorClient` en el grupo de operarios; `WorkMotion.Place`. Pruebas `ParallelMachineTests`.

### Task 2: Model + Engine (turnos)
`ShiftDefinition`, `WorkPeriod`, `ShiftEnd`; cambios de turno con prioridad −2 (un periodo es
[inicio, fin)); detener/reanudar comunes con las averías. Pruebas `ShiftTests`.

### Task 3: Persistence + Application
`processor.capacity`, `processor.shifts`; experimentos con `OffShiftFraction`. Pruebas de formato.

### Task 4: Desktop
Inspector (piezas a la vez, turnos con ciclo, horario en texto y opción al terminar), estado «fuera de
turno», barras por puesto, columna «Fuera de turno». Captura `--capture-shifts`.

### Task 5: Documentación y cierre
NETWORK, PERSISTENCE, EDITOR, ROADMAP punto 5, DEVELOPMENT Incremento 25, DESIGN.md, Verify.ps1.
