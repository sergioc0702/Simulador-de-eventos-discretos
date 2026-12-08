# Incremento 44 · Etapas de proceso y contenedores

## Etapas

Cada puesto de una máquina puede ejecutar etapas nombradas después del tiempo de proceso base, en el orden del inspector. Cada etapa se muestrea al empezar. El operario asignado al proceso permanece hasta el final y las averías o pausas conservan la duración pendiente de la etapa activa. La agenda distingue el fin de una etapa del fin de toda la operación. Un lote atraviesa la secuencia como una unidad.

## Contenedores

El modo Empacar reutiliza la receta de ensamblaje. La receta incluye exactamente un contenedor vacío de su propio tipo y una o más piezas de otros tipos. Al terminar sale el mismo contenedor con las piezas originales dentro. El modo Desempacar devuelve esas piezas y el contenedor vacío, por las reglas de envío normales. Los casos de prueba conservan los identificadores, los tiempos de creación, los atributos y las reservas de destino. Los contenedores ocupan un lugar en la planta y se contabilizan con sus piezas en WIP. Si un contenedor cargado llega a una salida, toda su carga termina la corrida en ese instante. Los modos de transformación requieren desempacar antes de consumir, clonar o volver a empacar una caja llena.

El proyecto guarda etapas y modos de contenedor con el formato 23. El inspector mantiene sus grupos de preparación, procesamiento y transformación. La versión mínima de los archivos previos se conserva.
