# Plan del incremento 60

[Diseño de batería y recarga de AGV](../specs/2026-12-07-agv-batteries-design.md).

## Tarea 1 · Autonomía y recarga en la base

- [x] Probar primero dos vueltas con recarga, el uso de un puesto compartido y una tarea que excede la autonomía.
- [x] Implementar la batería por vehículo y el despacho con recarga proporcional.
- [x] Conectar inspector, estado de ejecución y persistencia v21. Probar edición y reapertura.
- [x] Actualizar manuales, ejecutar Verify, comparar L1 e integrar.

## Notas de ejecución

El incremento 60 inicia el módulo AGV con recarga en la propia base. El consumo usa autonomía equivalente en metros y cada solicitud tiene un origen y un destino. Los viajes incluyen el retorno antes de asignar al vehículo una solicitud nueva.

Verify aprobó 1679 pruebas con cero advertencias y errores. La comparación L1 contra `main` dio −0,6 %.
