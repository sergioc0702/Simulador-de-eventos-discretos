# Caminos y vuelta a la base – plan

> Ejecución nativa (superpowers:executing-plans). Sin commits.

**Goal:** viajes por pasillos entre puntos de paso y vuelta a la base de vehículos y operarios.
**Spec:** docs/superpowers/specs/2026-12-03-paths-and-home-design.md · **Stack:** C# .NET 10, WPF, xUnit.

## Global Constraints

- Sin puntos de paso ni vuelta a la base, todo es idéntico a antes. Textos en español. Sin commits.

## Review Focus

- Pedido que llega mientras el vehículo vuelve: sale desde su posición actual. → Task 1.
- Puntos de paso sin unir: error claro al validar y al crear la corrida. → Task 1/2.
- Origen y destino con el mismo punto de paso de acceso: centro → punto → centro. → Task 1.
- Operario que vuelve y otra máquina lo pide: va desde donde está. → Task 1.
- Borrar un punto de paso quita sus tramos (las rutas hacia él). → Task 2.

### Task 1: Model + Engine
`FlowNodeKind.Waypoint`, `WaypointNodeDefinition`, validación de tramos; `ReturnHome`; `PlantPaths`;
`TransporterPoolState` y `OperatorPoolState` viajan por la ruta y vuelven a la base. Pruebas
`PathTests`.

### Task 2: Persistence + Application
`waypoint`, `returnHome`; editor (prefijo «paso», huella 1 × 1, conectar solo entre puntos de paso,
validación de conexión de accesos). Pruebas de formato y de editor.

### Task 3: Desktop
Biblioteca, glifo, pasillos, inspector (casillas de base), resultados sin puntos de paso. Captura
`--capture-paths`.

### Task 4: Documentación y cierre
NETWORK, PERSISTENCE, EDITOR, ROADMAP punto 7, DEVELOPMENT Incremento 23, DESIGN.md, Verify.ps1.
