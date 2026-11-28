# Deshacer y rehacer

Alcance autorizado: el usuario pidió agregar el siguiente paso propuesto, deshacer/rehacer con
botones y Ctrl+Z/Ctrl+Y, manteniendo código modular y memoria acotada. No incluye copiar ni animación.

## Enfoque

Se consideran instantáneas completas, diferencias calculadas del grafo y operaciones reversibles
específicas. Se eligen operaciones reversibles: almacenan solo nodos/configuraciones/posiciones
afectados, sin recorrer todo el grafo para calcular diferencias ni retener arrays completos por paso.
Application mantiene un historial lineal de hasta 100 operaciones. Desktop coordina formularios.

Agregar, eliminar (con sus conexiones), mover, editar propiedades y configurar proyecto son pasos
reversibles. La posición se registra al soltar el arrastre. Un cambio nuevo descarta la rama de
rehacer; errores y operaciones equivalentes no crean entradas. Las revisiones identifican el punto
guardado incluso después de reconstruir definiciones al deshacer. Nuevo/abrir empiezan sin historial.
El límite es de operaciones, no un máximo de bytes: eliminar un nodo con muchas conexiones retiene
esas conexiones para restaurarlas. No se guardan corridas, resultados ni controles de interfaz.

## Formularios e interfaz

Botones Deshacer/Rehacer junto al plano; atajos Ctrl+Z, Ctrl+Y y Ctrl+Shift+Z. Desactivados durante
ejecución/E/S. Dentro de campos de texto Ctrl+Z conserva la edición nativa del campo. Al pulsar los
botones con propiedades pendientes válidas se confirman como un paso antes de deshacer; si son
inválidas, se mantienen para corregirlas. Un cambio pendiente válido invalida rehacer cuando se
confirma; no se pierde silenciosamente. La configuración de proyecto tiene Aplicar configuración
y también se confirma al guardar/ejecutar o al usar el historial. Cada grupo de campos se aplica
como un paso. Restaurar historial cancela conectar y gestos, recarga inspector y configuración,
conserva la selección si existe y borra resultados que podrían corresponder a otro estado.

## Aceptación

Restauración exacta de orden, rutas/pesos, parámetros y posiciones; guardado coherente; recorte a
100 pasos sin romper el grafo; pruebas de ramificación, errores, límites y formularios. Build/test
Release y publicación Windows actualizada. El motor y el formato de archivo no cambian.
