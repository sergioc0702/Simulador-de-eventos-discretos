# Plan del incremento 45 · Despacho de operarios

> Ejecutar en orden con pruebas primero y marcar las casillas al completar cada paso.

**Objetivo.** Compartir un grupo de operarios entre máquinas y traslados. Permitir orden de llegada, prioridad e interrupción antes de recoger.

**Diseño.** [Despacho de operarios](../specs/2026-12-07-operator-dispatch-design.md).

## Restricciones

.NET 10 y WPF, sin paquetes adicionales. Mantener las capas y el formato mínimo de los archivos existentes. Cada tarea termina con Verify en verde, un commit en español y las casillas al día.

### Tarea 1 · Motor y modelo

- [x] Probar traslado con distancia, prioridad, interrupción, entrega y uso compartido con la máquina en `OperatorDispatchTests`.
- [x] Ejecutar la prueba y observar el fallo.
- [x] Admitir los grupos que caminan en `NetworkDefinition` y definir su política en `OperatorPoolDefinition`. Compartir la cola, asignación y movimiento en `OperatorPoolState`. Mantener recogida, entrega y reservas en `OperatorTransfer`, conectada mediante `NetworkRun`.
- [x] Verify pasó 1891 pruebas con 0 advertencias y errores. Crear el commit de motor y modelo.

### Tarea 2 · Proyecto e inspector

- [x] Probar ida y vuelta del formato 22, lectura anterior, edición desde el inspector y asociación por identificador.
- [x] Ejecutar las pruebas nuevas y observar el fallo.
- [x] Mapear el formato en `ProjectDocumentMapper`, preservar las asociaciones al editar y ofrecer ambos tipos de grupo en el inspector. Añadir la política al grupo de operarios.
- [x] Verify pasó 1895 pruebas con 0 advertencias y errores. Crear el commit de proyecto e inspector.

### Tarea 3 · Documentación e integración

- [x] Actualizar el manual, formato, desarrollo y hoja de ruta.
- [x] Verify aprobó 1896 pruebas. L1 contra `main` quedó en −0,9 % en 15 pares. Integración por avance rápido.

## Notas de ejecución

- El identificador de transporte ya se copia y se reasigna junto con el grupo. Se amplía para aceptar grupos de operarios a pie.
- El motor conserva el recorrido reservado en pasillos con tráfico. La interrupción es posible si el operario aún va al origen y puede cambiar de ruta de inmediato.
- La revisión añadió un caso con una solicitud que requería dos operarios. Una solicitud más urgente puede usar de inmediato al operario disponible aunque la solicitud anterior siga esperando.
