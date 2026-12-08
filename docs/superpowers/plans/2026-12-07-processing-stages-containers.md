# Plan del incremento 44 · Etapas y contenedores

> Ejecutar en orden con pruebas primero. Marcar las casillas tras cada paso.

**Diseño.** [Etapas y contenedores](../specs/2026-12-07-processing-stages-containers-design.md).

## Tarea 1 · Etapas

- [x] Probar la secuencia de un lote con avería intermedia en `ProcessingStageTests` y observar el fallo.
- [x] Agregar `ProcessingStage` y conectar su ejecución al ciclo de `ProcessorState`.
- [x] Verify pasó 1897 pruebas con 0 advertencias y errores. Crear el commit.

## Tarea 2 · Contenedores

- [x] Probar el ciclo empacar, trasladar y desempacar, y la salida de una caja llena. Observar el fallo.
- [x] Modelar las dos opciones sobre la máquina y mantener la carga en `FlowEntity`. Reusar reservas, salidas y registro.
- [x] Verify pasó 1900 pruebas con 0 advertencias y errores. Crear el commit.

## Tarea 3 · Inspector, formato y documentación

- [ ] Probar edición y guardado, incluido el rechazo al usar una versión anterior. Observar el fallo.
- [ ] Conectar las etapas y las opciones de contenedor al formato 23 y al inspector.
- [ ] Actualizar los manuales. Pasar Verify y L1 e integrar por avance rápido.

## Notas de ejecución
