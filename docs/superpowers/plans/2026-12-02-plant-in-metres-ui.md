# Interfaz por modos y planta en metros – plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** editor con modos Construir/Ejecutar/Analizar y una planta dibujada a escala en metros.

**Architecture:** la geometría (huellas, conversión de archivos viejos, huecos, ajuste) vive en
Simulador.Application para que la usen el editor, la persistencia y luego los transportadores.
GraphSurface dibuja en coordenadas de pantalla a partir de metros (escala = zoom · 24 px/m).
MainViewModel gana `Mode`; MainWindow reorganiza paneles por modo.

**Tech Stack:** C# .NET 10, WPF, xUnit. **Spec:** docs/superpowers/specs/2026-12-02-plant-in-metres-ui-design.md

## Global Constraints

- Posiciones = centro en metros; v2–v3: centro = (x + 76, y + 42) / 20.
- Huellas (ancho × alto, m): entrada 2 × 2, cola 3 × 1,5, máquina 2,5 × 2, salida 2 × 2,
  operarios 3,5 × 1,5, cinta largo × 1.
- Ajuste a la cuadrícula 0,5 m, activo por defecto. Textos en español. Sin commits.

## Review Focus

- Proyecto v3 con posiciones en píxeles: se abre con los elementos en el mismo orden relativo. → Task 2.
- Cinta muy larga (100 m) o muy corta (0,5 m): huella y selección correctas. → Task 1.
- Elementos superpuestos: el hueco es 0, nunca negativo. → Task 1.
- Cambiar de modo durante una corrida o con cambios sin aplicar en el inspector. → Task 4.
- Zoom extremo: las reglas no se saturan de números. → Task 3 (revisión visual).

---

### Task 1: PlantGeometry (Application)

**Produces:** `public static class PlantGeometry` en `src/Simulador.Application/PlantGeometry.cs`:
`(double Width, double Height) Footprint(FlowNodeDefinition)`, `NodePosition FromLegacyPixels(NodePosition)`,
`double Gap(FlowNodeDefinition, NodePosition, FlowNodeDefinition, NodePosition)`,
`double Snap(double value, double step = GridStep)`, `const double GridStep = 0.5`.
Test: `tests/Simulador.Application.Tests/PlantGeometryTests.cs` con los valores de Global Constraints,
hueco entre cola (5,4) y cinta de 8 m en (14,4) = 2 − … (calculado en la prueba), superpuestos = 0.

### Task 2: Persistencia

Mapper: al leer v2–v3 convierte cada posición con `FromLegacyPixels`; v4 se lee tal cual.
Pruebas: v3 con (0,0) → (3,8; 2,1); las pruebas existentes que comparan posiciones de v2–v3 se ajustan.

### Task 3: GraphSurface en metros

Dibujo en pantalla (sin transformar texto): cuadrícula 1 m/5 m, reglas de 22 px, huellas con
símbolo, nombre y estado, enlaces de borde a borde con flecha, operarios discontinuos, cotas del
elemento seleccionado, barra de escala. Entrada: selección, arrastre con ajuste, conexión, área,
zoom, soltar desde la paleta; evento `PointerMoved(NodePosition)`.

### Task 4: Modos

`MainViewModel.Mode` (`EditorMode.Build/Run/Analyze`), `ModeOptions`, Ejecutar → modo Run,
`CursorText`, `SnapToGrid`. Pruebas: modo inicial Build, Ejecutar cambia a Run y deja resultados,
cambiar de modo aplica el inspector (o muestra el error y no cambia). XAML por modos y franja de
indicadores en Ejecutar; Analizar con los resultados a pantalla completa.

### Task 5: Capturas, documentación y cierre

Capturas ajustadas a metros (`--capture`, `--capture-result`, `--capture-conveyor`, `--capture-analyze`),
DESIGN.md, DEVELOPMENT (Incremento 18), Verify.ps1.
