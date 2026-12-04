# Varias piezas por viaje y almacenes – plan

> Ejecución nativa (superpowers:executing-plans). Sin commits.

**Goal:** vehículos con capacidad para varias piezas y almacenes con huecos y estancia mínima.
**Spec:** docs/superpowers/specs/2026-12-03-multi-load-and-storage-design.md · **Stack:** C# .NET 10, WPF, xUnit.

## Global Constraints

- Con capacidad 1 y sin almacenes, todo es idéntico a antes. Textos en español. Sin commits.

## Review Focus

- Siguiente pieza que no puede salir al terminar la carga: el vehículo parte y ella pide de nuevo. → Task 1.
- Destino lleno con varias piezas a bordo: espera allí y sigue cuando entra la última. → Task 1.
- Almacén lleno con reservas de transporte: no acepta más de sus huecos. → Task 2.
- Estancias aleatorias: sale primero la que primero quedó lista, no la que llegó antes. → Task 2.
- Proyecto v4 sin `capacity`: se abre con 1. → Task 3.

### Task 1: Engine – varias piezas por viaje
`TransporterPoolDefinition.Capacity`; carga por vehículo, unión de pedidos del mismo origen, paradas
agrupadas por destino; `CarriedCount`, `VehicleMotion.Load`. Pruebas `MultiLoadTests`.

### Task 2: Engine – almacenes
`StorageNodeDefinition`, `StorageDefinition`, `StorageState` (huecos, estancia mínima, orden de
listas). Pruebas `StorageTests`.

### Task 3: Persistence + Application
`capacity`, `storage`; editor (prefijo «almacen», huella bahías × 1,2 m). Pruebas de formato y editor.

### Task 4: Desktop
Biblioteca, glifo y dibujo de estantería, inspector (piezas por viaje, bahías, niveles, estancia
mínima), estados y resultados, piezas dentro del vehículo. Captura `--capture-storage`.

### Task 5: Documentación y cierre
NETWORK, PERSISTENCE, EDITOR, ROADMAP punto 7, DEVELOPMENT Incremento 24, DESIGN.md, Verify.ps1.
