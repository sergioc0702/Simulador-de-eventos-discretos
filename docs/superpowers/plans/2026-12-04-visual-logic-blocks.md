# Lógica visual con bloques – plan

> Ejecución nativa (superpowers:executing-plans). Sin commits.

**Goal:** bloques Asignar, Esperar, Recurso, Tomar y Soltar recurso, y Sincronizar en la red y el plano.
**Spec:** docs/superpowers/specs/2026-12-04-visual-logic-blocks-design.md · **Stack:** C# .NET 10, WPF, xUnit.

## Global Constraints

- Sin bloques, todo da lo mismo que antes: las pruebas anteriores pasan sin cambios de resultados.
- Bloques de tiempo 0: no agregan eventos; el límite de traslados simultáneos sigue valiendo.
- Textos de la interfaz y mensajes de validación en español. Sin commits.

## Review Focus

- Esperar «menos de N» se reabre cuando el elemento vigilado se vacía, también si la pieza va a otro lado. → Task 2.
- Recurso: nunca más unidades en uso que N, ni negativas; devolver al salir, al consumirse y al ensamblar/separar. → Task 2.
- Dos Tomar del mismo recurso: el que esperaba primero recibe primero. → Task 2.
- Sincronizar con emparejado: una pieza sin pareja no bloquea a las que sí la tienen. → Task 2.
- Asignar que cambia el tipo: estadísticas por tipo cuadran (creadas = terminadas + en sistema + consumidas). → Task 2.

### Task 1: Model
Definiciones y validación: atributos dados también por Asignar; Esperar vigila un elemento que guarda
piezas; Tomar/Soltar nombran un Recurso; Tomar pide 1..N unidades y no usa transportadores;
Sincronizar necesita dos entradas y un atributo dado si empareja; Recurso no envía. Pruebas en
`Simulador.Engine.Tests` (`LogicValidationTests`).

### Task 2: Engine
`AssignState`, `WaitState`, `ResourceState`, `AcquireState`, `ReleaseState`, `SynchronizeState`;
`FlowEntity.Held`; `NodeState.MayRelease` y vigilancia de contenido; devolución en salida y consumo;
`CreateDerived` sin recursos; `Retype`. Pruebas `LogicBlockTests` con modelos deterministas.

### Task 3: Persistencia y aplicación
Formato v5 y rechazo en v1–v4; `EditorDocument` (prefijos y valores iniciales, mensajes en español),
`PlantGeometry` (fichas 1,5 × 1,5, recurso 3 × 1,5), utilización del recurso en `WindowStatistics`,
series, CSV y escenarios. Pruebas `LogicFormatTests`, `LogicEditorTests`.

### Task 4: Desktop
Paleta «Lógica», inspector de cada bloque, dibujo en el plano y estado en Ejecutar, filas de
resultados; captura `--capture-logic`. Pruebas `LogicInspectorTests`.

### Task 5: Documentación y cierre
NETWORK, EDITOR, PERSISTENCE, ROADMAP punto 8, DESIGN.md, DEVELOPMENT Incremento 29, Verify.ps1.
