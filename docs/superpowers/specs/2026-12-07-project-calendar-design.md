# Incremento 46 · Calendario de la corrida

El proyecto permite introducir una fecha y hora inicial con un desplazamiento UTC explícito. La corrida muestra el intervalo de calendario mientras el motor sigue trabajando en segundos. Las duraciones aceptan sufijos s, min, h y d. Sin sufijo se interpretan en segundos.

Cada horario semanal se configura una vez y se asigna a varias máquinas. Puede indicar que una operación iniciada se termine al cerrar o que quede en pausa hasta la reapertura. Los festivos omiten todas las franjas de ese día en los horarios compartidos. El calendario usa el desplazamiento UTC indicado durante toda la corrida.

Un perfil de averías toma las distribuciones de una máquina de referencia y las aplica a las máquinas asignadas. Cada equipo conserva sus propios sorteos y ciclos de reparación. Los horarios y averías locales siguen disponibles para las máquinas sin una asignación compartida.

El formato 24 conserva el calendario en el proyecto y en los diseños guardados de experimentos.
