# Control de corrida – plan

> Ejecución nativa (superpowers:executing-plans). Sin commits.

**Goal:** pausar, continuar, avanzar por eventos y reiniciar una corrida viendo la planta.
**Spec:** docs/superpowers/specs/2026-12-03-run-control-design.md · **Stack:** C# .NET 10, WPF, xUnit.

## Global Constraints

- El resultado final no depende de pausas, pasos ni refrescos (misma instantánea y experimento que
  `ProjectRunner`). Refresco como mucho cada 200 ms. Textos en español.

## Review Focus

- Paso que cruza el calentamiento o el horizonte: instantánea de inicio correcta y fin exacto. → Task 2.
- Fallo del modelo (límite de eventos simultáneos) durante un paso o una corrida: estado Faulted con
  mensaje, sin colgar. → Task 2.
- Editar el modelo en pausa: la sesión se descarta y Ejecutar empieza de cero. → Task 3.
- Pausar durante las réplicas 2…n: se muestran las terminadas. → Task 3.
- Modelo que se estanca antes del horizonte: termina en el horizonte como antes. → Task 2.

### Task 1: Engine
`Simulation.NextEventTime`, `Simulation.Advance`, `NetworkRun` equivalentes y `EventCount`.
Pruebas en `SimulationTests`: Advance respeta el máximo y el horizonte sin mover el reloj; tramos
sucesivos equivalen a RunUntil.

### Task 2: RunSession
`src/Simulador.Application/Execution/RunSession.cs`; `ProjectRunner` acepta la réplica 1 ya
corrida. Pruebas `RunSessionTests`: igual a ProjectRunner con pausas y pasos; pasos que cruzan el
calentamiento; horizonte; fallo; estancamiento; réplicas.

### Task 3: Desktop
Comandos Ejecutar/Continuar, Pausar, Paso, Reiniciar con atajos; barra con tiempo, eventos y
progreso; descarte al editar. Pruebas en `RunControlTests`. Captura `--capture-paused`.

### Task 4: Documentación y cierre
EDITOR, ARCHITECTURE si aplica, ROADMAP punto 1, DEVELOPMENT Incremento 20, Verify.ps1.
