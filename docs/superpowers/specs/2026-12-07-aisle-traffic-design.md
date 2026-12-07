# Incremento 59 · Tráfico en pasillos

Cada tramo puede ser de sentido único, desde el punto seleccionado hasta el destino, y exclusivo para un solo vehículo u operario. Las dos opciones son independientes. Se conserva la ruta de menor distancia entre los puntos de paso permitidos. Si un sentido único impide llegar, el mensaje identifica el trayecto.

Los desplazamientos se programan por tramos. Si un tramo exclusivo ya tiene una reserva que se solapa, el vehículo u operario espera en su entrada. Ambos comparten el mismo registro de reservas, incluso cuando llegan en direcciones opuestas. Una solicitud nueva durante un recorrido con tráfico programado se incorpora después del recorrido ya reservado. Los pasillos sin estas reglas conservan su comportamiento.

El plano 2D distingue las reglas y el archivo usa la versión 20 si existen tramos con restricciones.
