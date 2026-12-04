# Atributos de producto – plan

> Ejecución nativa (superpowers:executing-plans). Sin commits.

**Goal:** tipos con nombre, color y prioridad; atributos numéricos; decisiones de ruta y tiempo por atributo.
**Spec:** docs/superpowers/specs/2026-12-03-product-attributes-design.md · **Stack:** C# .NET 10, WPF, xUnit.

## Global Constraints

- Sin catálogo de tipos ni atributos, todo es idéntico a antes (mismas pruebas, mismos números).
- Textos en español. Sin commits.

## Review Focus

- Ensamblar y separar: el producto conserva atributos y toma la prioridad de su tipo. → Task 1 y 2.
- Pieza que no cumple ninguna condición y sin «en otro caso»: mensaje claro. → Task 2.
- Cola por prioridad con piezas de tipos con prioridad propia: el orden sigue la del tipo. → Task 1.
- Atributo usado sin fijar en ninguna entrada (falta de ortografía): validación lo rechaza. → Task 2.
- Tiempo × atributo en un lote o ensamblaje: usa la primera pieza o la más antigua. → Task 2.

### Task 1: Model + Engine (catálogo de tipos)
`EntityTypeDefinition`, `NetworkDefinition.Types` (validación de números, nombres y colores);
prioridad del tipo al crear y al derivar; tipos en `PlantMotion` (`WaitingMotion`, `BeltMotion.Types`,
`CargoMotion`, aparte de `VehicleMotion` para no cambiar su igualdad). Pruebas `TypeCatalogTests`.

### Task 2: Model + Engine (atributos y decisiones)
`AttributeAssignment`, `AttributeCondition`, `Comparison`, `RoutingRule.ByAttribute`,
`ProcessorDefinition.TimeAttribute`; `FlowEntity.Attributes`; validación de atributos usados.
Pruebas `AttributeTests`.

### Task 3: Persistence + Application
`types`, `source.attributes`, `byAttribute`, `route.condition`, `processor.timeAttribute`;
`TypeCatalogText` y `ConditionText` con errores en español. Pruebas de formato y de texto.

### Task 4: Desktop
Pestaña Proyecto con «Tipos de producto»; atributos en la entrada (filas con distribución); condición
por conexión; «Tiempo × atributo»; colores en la planta; nombres en resultados. Captura `--capture-attributes`.

### Task 5: Documentación y cierre
NETWORK, PERSISTENCE, EDITOR, ROADMAP puntos 2 y 4, DEVELOPMENT Incremento 27, DESIGN.md, Verify.ps1.
