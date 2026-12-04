# Horarios y tablas de llegadas – plan

> Ejecución nativa (superpowers:executing-plans). Sin commits.

**Goal:** entradas que llegan solo dentro de un horario o según una tabla de llegadas.
**Spec:** docs/superpowers/specs/2026-12-03-arrival-schedules-and-tables-design.md · **Stack:** C# .NET 10, WPF, xUnit.

## Global Constraints

- Sin horario ni tabla, la entrada es idéntica a antes (mismas pruebas, mismos números).
- Textos en español. Sin commits.

## Review Focus

- Llegada que cae justo al final de un periodo: pasa al inicio del siguiente. → Task 1.
- Intervalo más largo que varios ciclos (y un horario de pocos minutos): salta ciclos enteros sin bucles largos. → Task 1.
- Pieza que sale de la entrada fuera de horario (estaba bloqueada): la siguiente cuenta desde el próximo periodo. → Task 1.
- Fila de tabla con más piezas que las que faltan para la cantidad máxima: crea solo las que faltan. → Task 2.
- Tabla con transportador: las piezas esperan en la entrada y el vehículo las lleva de a una o varias. → Task 2.

### Task 1: Model + Engine (horario)
`SourceDefinition.Schedule` (rechaza `ShiftEnd.Pause`); `WorkClock` (`Next(t)`, `Add(t, d)`,
`WorkBefore(t)`, `IsWorking(t)`) con búsqueda binaria; la entrada programa con él; NodeSnapshot
`IsOffShift`/`OffShiftTime` en entradas. Pruebas `ArrivalScheduleTests` (incluye `WorkClock`).

### Task 2: Model + Engine (tabla)
`ArrivalTable`, `ArrivalRow`, validación (orden, cantidades, horas dentro del ciclo, exclusión con el
horario); la entrada guarda varias piezas y crea las de cada fila juntas. Pruebas `ArrivalTableTests`.

### Task 3: Persistence + Application
`source.schedule`, `source.table`; `ArrivalTableText` (texto «hora cantidad [tipo N]» con errores en
español). Pruebas de formato y de texto.

### Task 4: Desktop
Inspector («Llegadas»: cada cierto tiempo / según una tabla; horario; tabla con repetir y resumen),
estado «Fuera de horario», «N esperando» en la entrada. Captura `--capture-arrivals`.

### Task 5: Documentación y cierre
NETWORK, PERSISTENCE, EDITOR, ROADMAP punto 3, DEVELOPMENT Incremento 26, Verify.ps1.
