# Plan del incremento 58

[Diseño de huecos y preparación de pedidos](../specs/2026-12-07-storage-picking-design.md).

## Tarea 1 · Inventario por hueco y pedidos

- [x] Probar primero la estabilidad de los huecos y el pedido que espera stock compatible.
- [x] Implementar la asignación de huecos y pedidos y conectar la observación durante la corrida.
- [x] Añadir el formato 19, la edición de pedidos y el inventario en escritorio con pruebas de reapertura.
- [x] Actualizar el manual y la hoja de ruta, ejecutar Verify y comparar L1 antes de integrar.

## Notas de ejecución

Los pedidos se asignan por orden de activación entre solicitudes compatibles y el almacén entrega las piezas asignadas por su orden de preparación. Una plaza prometida a un transportador reduce la capacidad disponible. El hueco físico se asigna cuando llega la pieza. La consulta detenida incluye todo el inventario, mientras que las imágenes de la corrida muestran hasta 4000 piezas por almacén.

Verify aprobó 1658 pruebas con cero advertencias y errores. La comparación L1 con `main` dio −0,6 %.
