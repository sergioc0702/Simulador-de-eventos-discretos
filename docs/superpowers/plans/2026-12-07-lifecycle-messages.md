# Plan del incremento 47 · Disparadores y mensajes

> Ejecutar en orden, con pruebas primero y casillas al día.

**Diseño.** [Disparadores y mensajes](../specs/2026-12-07-lifecycle-messages-design.md).

### Tarea 1 · Modelo y motor

- [x] Probar orden de eventos de máquina, mensajes al mismo tiempo y temporizadores. Observar el fallo.
- [x] Validar las acciones y conectar los eventos de transferencia, máquina y agenda.
- [x] Verify aprobó 1914 pruebas con 0 advertencias y errores. Crear el commit.

### Tarea 2 · Editor, formato y documentación

- [x] Probar edición, copia, guardado y rechazo por versión. Observar el fallo.
- [x] Agregar edición de eventos, remapeo de destinos y formato 25.
- [x] Manuales actualizados. Verify pasó 1916 pruebas sin advertencias ni errores. L1 quedó en −1,1 %. Integración por avance rápido.

## Notas de ejecución

- Los eventos nuevos actúan sobre etiquetas y pueden enviar mensajes. Las acciones antiguas de pieza permanecen en los disparadores clásicos.
- El receptor puede guardar el valor numérico en una etiqueta antes de ejecutar sus acciones. El envío usa la misma agenda determinista que la planta.
