# Incrementos 61 a 63 · Estaciones de manipulación

Una estación acepta una pieza, la conserva durante tres fases de tiempo y la entrega por los puertos habituales. La primera fase incluye el posicionamiento del equipo vacío. La capacidad es uno. El motor multietapa gestiona la reserva de la pieza, turnos, averías y bloqueos. Cada rol conserva su identidad al editar tiempos y al guardar (versión 32).

- 61. Robot industrial con pinza giratoria. Recoger, girar y depositar en 1 + 2 + 1 segundos.
- 62. Puente grúa con carro horizontal. Izar, trasladar y bajar en 2 + 6 + 2 segundos.
- 63. Elevador con plataforma vertical. Cargar, elevar y descargar en 2 + 4 + 2 segundos.

Los tiempos son configurables, independientes de la distancia en el plano. Solo hay una trayectoria local por estación. El sistema de despacho móvil, la navegación por plantas y las colisiones están fuera de este alcance.

## Aceptación

- [x] Comprobar que dos piezas llegan en orden tras dos ciclos, el equipo respeta el bloqueo y el archivo conserva rol y tiempos.
- [x] Revisar los 27 elementos de la biblioteca, las unidades, las fichas de edición y la geometría de cada mecanismo.
- [x] Ejecutar un ejemplo con las tres estaciones y documentar los resultados.
