# Operarios que caminan – plan

> Ejecución nativa (superpowers:executing-plans). Sin commits.

**Goal:** los operarios caminan hasta la máquina antes de trabajar, según la distancia del plano.
**Spec:** docs/superpowers/specs/2026-12-03-walking-operators-design.md · **Stack:** C# .NET 10, WPF, xUnit.

## Global Constraints

- Sin velocidad al caminar el comportamiento es idéntico al actual (las pruebas existentes no cambian).
- Velocidad finita > 0. Textos en español. Sin commits.

## Review Focus

- Petición de varios operarios: empieza cuando llega el último. → Task 1.
- Avería mientras vienen: quedan libres donde estén y la máquina pide de nuevo. → Task 1.
- Operario que ya está en la máquina: distancia 0, empieza al instante. → Task 1.
- Modo preparación y proceso: los mismos operarios se quedan, sin volver a caminar. → Task 1.
- Proyecto v4 sin `walkSpeed`: se abre sin caminar. → Task 2.

### Task 1: Model + Engine
`OperatorPoolDefinition.WalkSpeed`; `OperatorPoolState` con operarios identificados, posiciones y
llegadas; `ProcessorState` libera por máquina; `PlantMotion.Operators`. Pruebas `WalkingOperatorTests`.

### Task 2: Persistence + Application
`walkSpeed` en v4; posiciones al motor cuando algún grupo camina; mover descarta la corrida.

### Task 3: Desktop
Inspector «Caminan» y velocidad; estado «operario en camino»; operarios en la animación; resultados.
Captura `--capture-walking`.

### Task 4: Documentación y cierre
NETWORK, PERSISTENCE, EDITOR, ROADMAP punto 6, DEVELOPMENT Incremento 22, DESIGN.md, Verify.ps1.
