# Selección múltiple y copiar/pegar

El usuario autorizó implementar la hoja de ruta paso a paso, sin afán. Esta entrega completa las
herramientas de grupos del editor antes de cambiar ejecución, variabilidad o recursos.

## Enfoque

Se elige un fragmento inmutable en Application y un portapapeles interno de Desktop. Usar el
portapapeles del sistema requeriría un contrato externo/versionado innecesario para esta entrega;
copiar el proyecto completo retendría información ajena a la selección. Solo se conserva el último
fragmento, con nodos seleccionados, posiciones y conexiones internas. Permanece al abrir otra planta.

Ctrl+clic agrega/quita nodos; Mayús+arrastrar fondo selecciona por área; Ctrl+A selecciona todo.
El inspector edita un único elemento; con varios muestra instrucciones de grupo. Arrastrar un
miembro seleccionado mueve el grupo completo con un desplazamiento común, limitado por los bordes
del plano para conservar distancias. Eliminar afecta a todo el grupo y sus conexiones.

Copiar/Pegar y Ctrl+C/Ctrl+V crean identificadores nuevos, conservan orden, parámetros, pesos,
reglas y geometría relativa, remapean destinos internos y omiten conexiones externas. Cada pegado
se desplaza 32 unidades respecto del origen de la copia anterior. Pegar una selección parcial puede
dejar nodos sin salida o pesos insuficientes: son borradores que deben completarse antes de ejecutar.
No se conectan automáticamente con el original. Se valida todo antes de mutar; un error de posición
no crea nodos ni historial. Los atajos de texto mantienen sus funciones nativas en campos.

## Historial y rendimiento

Pegar, mover y eliminar un grupo son operaciones atómicas con un único paso de deshacer/rehacer.
Se amplían los cambios reversibles existentes, sin repetir la mutación completa por cada nodo.
Cada operación reconstruye sus colecciones una vez; el historial retiene solo definiciones y
posiciones afectadas, respetando el límite de 100 pasos. Seleccionar y copiar no crean historial.
La selección es estado de vista inmutable; no se guarda en JSON ni se incluye en la simulación.

## Aceptación

Pruebas de remapeo/pesos/orden, borradores, identidad única en pegados repetidos, límites y fallo
atómico, eliminación con conexiones entrantes, movimiento grupal y undo/redo. Pruebas de selección,
inspector y comandos bloqueados durante ejecución/E/S. Renderizado nativo y compilación Release.
Sin rediseño visual, dependencias nuevas, animación ni afirmaciones de equivalencia con FlexSim.
