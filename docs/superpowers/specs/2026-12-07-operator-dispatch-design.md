# Incremento 45 · Despacho de operarios para trasladar piezas

En «Envío» se puede elegir un grupo de operarios que camine. Cada operario recoge una pieza, recorre el pasillo hasta el destino y la entrega. Un grupo puede atender tanto traslados como solicitudes de preparación y proceso. La asignación conserva el operario libre más cercano y usa su número si hay empate.

- Por orden de solicitud conserva FIFO. Por prioridad usa la prioridad de la pieza, con número menor primero y FIFO si empatan. Las solicitudes de máquinas tienen prioridad 0.
- Con interrupción, un traslado más urgente puede reasignar un operario que esté yendo a recoger una pieza de menor prioridad. El traslado interrumpido conserva su turno y su reserva. Un pasillo con reserva activa se termina antes de poder reasignar al operario. Los operarios que ya llevan una pieza o atienden una máquina completan su tarea.
- La pieza queda en el origen hasta la recogida. Su destino queda reservado durante toda la solicitud. La salida del origen y la entrada en el destino mantienen los disparadores y la bitácora.
- El modelo valida que el grupo que se usa para transportar camine. La simulación reutiliza los pasillos, el retorno a la base y las estadísticas de caminata del grupo.
- El formato 22 guarda las nuevas reglas y la elección de un grupo de operarios para transportar. Los proyectos anteriores siguen usando FIFO y conservan su versión mínima.

Ejemplo de aceptación. Una prensa envía un molde a desmoldado con un operario del grupo de planta. Una segunda solicitud urgente adelanta a la anterior cuando el operario todavía iba a recogerla. Las dos piezas llegan una sola vez y se respeta la distancia recorrida.
