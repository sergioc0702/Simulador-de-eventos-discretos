# Diagnóstico de la corrida: plan de implementación

Rama `codex/inc-48-diagnostico`, en el worktree de Codex y desde `programa-flexsim`.
Diseño en `docs/superpowers/specs/2026-12-06-diagnostics-design.md`. La coordinación exige
pruebas primero, Verify verde por tarea, un commit por tarea e integración local con L1.

### Tarea 1: agenda y bitácora en el motor

- [x] Probar que las entradas de `NextEvents` se ordenan por instante, prioridad y secuencia, y
  que el límite no cambia los eventos pendientes. Probar una línea con registro activo e
  inactivo y el mismo resultado. Con tres llegadas y límite 2, quedan las últimas dos.
- [x] Ver que las pruebas fallan.
- [x] Agregar `CalendarEntry` y `CalendarEventKind`, y seguimiento opcional en `Simulation`.
  `NetworkRun.NextEvents` expone el prefijo de la agenda. Etiquetar las llamadas que programan
  eventos. Guardar la bitácora acotada en `RunRecording` y copiarla en `Snapshot`.
- [x] Ejecutar Verify y comprobar L1.
- [x] Commit `feat: agenda y bitácora de eventos de la corrida`.

### Tarea 2: puntos de parada y estado de la sesión

- [x] Probar la interrupción por elemento y condición antes del calentamiento, trampas de
  borde con eventos simultáneos, continuidad hasta el horizonte y resultado sin cambios.
  Probar que se rechaza el azar y que un error al evaluar se indica sin fallar la corrida.
- [x] Ver que fallan las pruebas.
- [x] Exponer `RunBreakpoint`, `RunDiagnosticsSnapshot` y `RunSession.ConfigureDiagnostics`.
  Evaluar después de cada evento solo si hay puntos activos. Reusar el analizador de
  expresiones y compilar únicamente lecturas válidas. Publicar copias en las transiciones
  de la sesión, sin leer desde el hilo de interfaz mientras se ejecuta.
- [x] Ejecutar Verify.
- [x] Commit `feat: puntos de parada en la corrida observada`.

### Tarea 3: diagnóstico en Ejecutar

- [x] Probar selección y alta de un punto de parada, próxima agenda al pausar, bitácora
  al avanzar y limpieza al reiniciar o editar. Comprobar el mensaje si la regla es inválida.
- [x] Ver que fallan las pruebas.
- [x] Agregar `RunDiagnosticsViewModel` y `RunDiagnosticsPanel` con controles acordes a Ejecutar.
  Abrirlo desde la cinta, compartir el espacio lateral con Gráficas y mantener el plano.
  Mostrar mensajes en español junto a sus controles.
- [x] Ejecutar Verify y verificar en la aplicación con la línea de referencia.
- [x] Commit `feat: panel de diagnóstico en Ejecutar`.

### Tarea 4: documentos e integración

- [ ] Actualizar el manual del editor y la arquitectura, `DEVELOPMENT.md` y `ROADMAP.md`.
- [ ] Verify verde, comparación L1 de 15 pares y revisión del diseño.
- [ ] Commit `docs: incremento 48`.
- [ ] Integrar según la coordinación y comunicar los resultados.

## Notas de ejecución

- Se eligió el 48 porque el registro del 49 ya está integrado y el 44 espera al 45.
  Los nombres de los eventos existentes permiten trabajar antes de los disparadores y
  mensajes del 47 sin cambiar su implementación.
- La tarea 1 aprobó Verify con 1584 pruebas. L1 dio −2,9 % pareado en 15 pares.
- La condición de diagnóstico `salidas(id)` lee las piezas recibidas cuando `id` es una salida.
  Se conserva la semántica anterior de esa función en las expresiones de los elementos.
- En WPF, la parada por máquina se activó en t = 4 s. La agenda mostró la siguiente llegada
  en t = 10 s. La bitácora tenía dos eventos y sumó exactamente uno al pulsar Paso.
- La revisión reprodujo la pérdida de un error de condición cuando otro punto se activaba
  en el mismo evento. La primera parada conserva su orden y la vista recibe el error aparte.
- Un ensayo L1 dio −3,5 %. La inspección quedó en una rama exclusiva del calendario para
  mantener la ejecución ordinaria sin inicialización de metadatos por evento.
