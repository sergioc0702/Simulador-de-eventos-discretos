# Caminos y vuelta a la base

## Objetivo

Que vehículos y operarios no atraviesen máquinas en línea recta: que circulen por pasillos dibujados
en la planta y, si se quiere, vuelvan a su base al quedar libres. Es la primera mitad del punto
«transporte y almacenamiento» del orden acordado; varias piezas por viaje y almacenes van en el
siguiente incremento. El usuario pidió hacer los puntos en cadena, con mis decisiones marcadas como
corregibles.

## Enfoques considerados

- **Puntos de paso unidos por tramos (elegido).** Un elemento nuevo, «Punto de paso», se coloca en la
  planta como los demás; «Conectar» entre dos puntos de paso crea un tramo de pasillo, transitable en
  los dos sentidos. Se reutiliza todo el editor (mover, conectar, borrar, copiar, deshacer, guardar).
- Pasillos como polilíneas libres: más flexibles, pero exigen otro modo de edición (arrastrar vértices).
- Cuadrícula de celdas transitables: muy costosa de editar y de calcular para plantas grandes.

## Comportamiento

- Si la planta tiene puntos de paso, todo viaje (vehículos y operarios que caminan) va del centro del
  origen a su punto de paso más cercano, por el camino más corto entre puntos de paso, y del punto
  de paso más cercano al destino hasta su centro. Sin puntos de paso, línea recta como hasta ahora.
- Los puntos de paso solo se conectan entre sí; no reciben piezas. Validación: los puntos de acceso de
  todos los elementos que usan distancias (grupos que caminan o transportan, sus máquinas, orígenes y
  destinos) deben estar unidos por caminos; si no, se explica qué par no lo está.
- **Volver a la base** (casilla en transportadores y en operarios que caminan): al quedar libre y sin
  pedidos, el vehículo u operario vuelve al centro de su grupo. Si llega un pedido mientras vuelve,
  sale desde donde está. El regreso no cuenta como ocupado; se informa como tiempo de regreso
  (transportadores) o dentro del tiempo caminando (operarios).
- Animación: los vehículos y operarios siguen el camino. En la planta los tramos se dibujan como
  pasillos grises de 1 m de ancho con su largo en Construir.
- Resultados: los puntos de paso no aparecen en las tablas.

## Datos

- Model: `WaypointNodeDefinition(Id, Routing)` (`FlowNodeKind.Waypoint`, rutas = tramos);
  `TransporterPoolDefinition.ReturnHome`, `OperatorPoolDefinition.ReturnHome` (init).
- Engine: `PlantPaths` (camino más corto con Dijkstra y caché), viajes por polilínea; NodeSnapshot
  `ReturnTime`.
- Persistencia v4: `kind: "waypoint"` con `routing`; `transporters.returnHome` y
  `operators.returnHome` (se omiten cuando son falsos).

## Fuera de alcance

Sentido único, anchos y congestión en pasillos, velocidad distinta por tramo, puntos de acceso
elegidos a mano.

## Decisiones mías (corregibles)

- Acceso por el punto de paso más cercano al centro del elemento.
- Huella del punto de paso 1 × 1 m; pasillos de 1 m dibujados (no afectan al cálculo).
