# Incremento 53 · Lienzo de fichas

Cada flujo automático crea una ficha a la hora indicada y ejecuta sus actividades en orden. Los subflujos se invocan por nombre y devuelven el control a quien los llamó. Una ficha puede tomar unidades de un recurso de la planta, esperar segundos simulados y devolver las unidades. La cola de solicitudes y los indicadores de ocupación del recurso son comunes a fichas y piezas. Las fichas tienen contadores propios y quedan fuera del inventario, las salidas y los tiempos de las piezas.

El editor en Construir presenta un lienzo secuencial con tarjetas por actividad. Permite crear y quitar flujos, ordenar y configurar actividades y aplicar el borrador en un cambio deshacible. El formato 16 guarda los flujos únicamente cuando existen. Se rechazan llamadas recursivas, referencias inexistentes, tiempos inválidos y reservas sin liberar.
