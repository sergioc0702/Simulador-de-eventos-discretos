# Incremento 47 · Disparadores y mensajes

Los disparadores existentes al entrar y antes de salir conservan sus acciones de pieza. Los nuevos eventos ejecutan acciones de etiqueta y envío de mensajes en el orden escrito. Pueden leer la pieza al entrar, salir, terminar la preparación y terminar el proceso. Avería, reparación, reinicio, temporizador y mensaje se ejecutan con el contexto del elemento.

Una instrucción `enviar salida | 2 | esta.valor` programa una entrega dentro de dos segundos. El valor se fija al enviar y puede guardarse en una etiqueta receptora antes de ejecutar las acciones de recepción. Los mensajes con la misma hora se entregan por orden de programación. Un temporizador por elemento puede vencer una vez o repetirse con un intervalo positivo. La agenda identifica mensajes y temporizadores.

El editor ofrece los eventos aplicables a cada tipo de elemento. Los proyectos usan el formato 25 si guardan estos eventos, mensajes o temporizadores.
