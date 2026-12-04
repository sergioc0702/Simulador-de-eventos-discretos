# Observación 2D – plan

> Ejecución nativa (superpowers:executing-plans). Sin commits.

**Goal:** ver la planta animada a la velocidad elegida y parar en un tiempo dado.
**Spec:** docs/superpowers/specs/2026-12-03-plant-observation-design.md · **Stack:** C# .NET 10, WPF, xUnit.

## Global Constraints

- El resultado no depende de la velocidad, la parada ni el refresco. ~30 cuadros/s; tablas ≤ 5/s.

## Review Focus

- Mover el reloj entre eventos (RunUntil por tramos) da el mismo resultado que una corrida. → Task 1.
- Cinta bloqueada: el frente queda en el final y las demás a un espacio. → Task 1.
- Máquina en avería: la barra se congela. → Task 1.
- Parar en un tiempo que cruza el calentamiento o es mayor que el horizonte. → Task 2.
- Cambiar la velocidad mientras corre no salta ni retrocede el tiempo. → Task 2.

### Task 1: Engine
`PlantMotion`, `NetworkRun.GetMotion()`, posiciones de cinta, vehículos y avance de máquinas.
Pruebas `MotionTests` y exactitud de RunUntil por tramos en `AdvanceTests`.

### Task 2: RunSession
`Speed`, `Publishes`, `RunAsync(pause, stopAt)`, `Motion`. Pruebas en `RunSessionTests`.

### Task 3: Desktop
Lista Velocidad, campo Parar en, `PlantSnapshot`/`PlantMotion` para la planta, dibujo de piezas,
vehículos y barras. Pruebas `ObservationTests`. Captura `--capture-motion`.

### Task 4: Documentación y cierre
EDITOR, DESIGN.md, ARCHITECTURE, ROADMAP punto 2, DEVELOPMENT Incremento 21, Verify.ps1.
