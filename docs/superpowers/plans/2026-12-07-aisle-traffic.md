# Plan del incremento 59

[Diseño de tráfico en pasillos](../specs/2026-12-07-aisle-traffic-design.md).

## Tarea 1 · Sentido y exclusión en pasillos

- [x] Probar primero los sentidos únicos, el tramo compartido y la espera sin solapamiento.
- [x] Implementar la ruta dirigida y la programación del tráfico. Conectar operarios y vehículos sin cambiar la ruta básica.
- [x] Exponer las reglas en el plano, el inspector y el formato 20. Comprobar su edición y reapertura.
- [x] Actualizar los manuales, ejecutar Verify y comparar L1 antes de integrar.

## Notas de ejecución

La exclusión se configura por tramo. El registro de tráfico permite reservar espacios libres entre dos reservas futuras. El motor conserva la identidad de cada tramo aunque existan puntos de paso contiguos con las mismas coordenadas. Una solicitud que llega durante un recorrido protegido se planifica desde el destino de ese recorrido.

Verify aprobó 1668 pruebas con cero advertencias y errores. La comparación L1 con `main` dio +1,1 %.
