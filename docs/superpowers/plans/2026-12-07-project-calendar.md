# Plan del incremento 46 · Calendario de la corrida

> Ejecutar en orden y marcar los pasos tras pasarlos con pruebas primero.

**Diseño.** [Calendario de la corrida](../specs/2026-12-07-project-calendar-design.md).

### Tarea 1 · Motor y aplicación

- [x] Probar conversión de unidades y horarios y averías compartidos. Observar el fallo.
- [x] Añadir `ProjectCalendar` y resolver asignaciones en `ProjectRunFactory`. Reusar turnos en el motor y normalizar las duraciones a segundos.
- [x] Verify aprobó 1908 pruebas con 0 advertencias y errores. Crear el commit.

### Tarea 2 · Configuración y formato

- [x] Probar edición, intervalo mostrado y guardado según versión. Observar el fallo.
- [x] Añadir calendario de proyecto a configuración, vista de ejecución y formato 24.
- [x] Manuales actualizados. Verify aprobó 1911 pruebas y L1 quedó en +0,4 %. Integración por avance rápido.

## Notas de ejecución

- Los turnos semanales se materializan solo para la ventana de la corrida y no se repiten fuera de ella.
- Se agregó cobertura para borrar máquinas que tengan asignaciones y restaurarlas con deshacer.
