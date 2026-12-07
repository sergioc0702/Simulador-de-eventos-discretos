# Plan del incremento 57

[Diseño de sensores, estaciones y conexiones](../specs/2026-12-07-conveyor-points-design.md).

## Tarea 1 · Cintas con puntos y uniones

- [x] Escribir pruebas de paso real, espera con acumulación, desvío por tipo y unión.
- [x] Implementar puntos y la lógica de eventos y reutilizar las reglas de envío y entrada.
- [x] Conectar el inspector, la bitácora y el formato 18 con pruebas de edición y reapertura.
- [x] Actualizar manuales, ejecutar Verify y comparar L1 antes de integrar.

## Notas de ejecución

El desvío se configura en la salida con Según tipo. La unión reutiliza Jalar y arbitra entre piezas listas que esperan en sus ramales. Los sensores registran el cruce real en la bitácora de diagnóstico. Un caso límite demostró que una estación pegada al extremo necesita comprobar el fin de la espera, además de la posición, antes de liberar la pieza.

Verify aprobó 1651 pruebas con cero advertencias y errores. L1 obtuvo +2,5 % frente a `main`.
