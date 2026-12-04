# Transportadores

## Objetivo

Vehículos que llevan piezas entre elementos y tardan según la distancia real del plano y su
velocidad, como el «Use Transport» de FlexSim. Los tiempos de traslado dependen de cómo se acomoda
la planta (incremento 18: posiciones en metros).

## Enfoques considerados

- **Grupo de transportadores + «Usar transportador» en quien envía (elegido).** Igual que los
  operarios y que FlexSim; una sola casilla por elemento.
- Transporte por conexión: más fino, pero multiplica la configuración y casi nunca se necesita.
- Cintas «virtuales» con tiempo fijo: no usa distancias ni comparte vehículos.

## Comportamiento

- Elemento **Transportadores**: cantidad de vehículos (1–1000), velocidad en m/s (> 0), tiempo de
  carga y de descarga en segundos (≥ 0, constantes). Capacidad 1 pieza por viaje. Huella 3 × 2 m.
- Un elemento con rutas (entrada, cola, cinta, máquina) puede marcar **Usar transportador** y elegir
  el grupo. La regla de salida no cambia: elige destino como siempre.
- Cuando su pieza del frente puede salir, el elemento **reserva** el sitio en el destino y pide un
  vehículo. La pieza sigue en el origen («esperando transporte») hasta que la cargan. Cada elemento
  tiene como máximo un pedido pendiente.
- Pedidos por orden de llegada. Si hay varios vehículos libres va el más cercano al origen (empate:
  el de menor número). Al quedar libre, un vehículo atiende el pedido más antiguo.
- Viaje: vacío hasta el origen; al llegar, si la pieza puede salir (p. ej. la máquina no está en
  avería), sale del origen y empieza la carga; si no, el vehículo espera allí. Tras la carga viaja
  hasta el destino; al llegar entrega la pieza en cuanto el destino puede recibirla (si no, espera
  con ella) y después descarga. Queda libre donde descargó.
- Distancia en línea recta de centro a centro (layout en metros). Al inicio todos los vehículos
  están en el centro del grupo. Tiempo = distancia / velocidad.
- La reserva cuenta para la capacidad del destino (colas, cintas, máquinas; en ensamblaje, por
  tipo). Así otros envíos no ocupan el sitio prometido.

## Datos y resultados

- Model: `TransporterPoolNodeDefinition(Id, TransporterPoolDefinition(Count, Speed, LoadTime,
  UnloadTime))`, `FlowNodeKind.Transporters`, `RoutingDefinition.TransporterId`.
- Engine: las posiciones llegan como `IReadOnlyDictionary<string, PlantPoint>`; Application las
  toma del layout (completando las ausentes como el editor).
- Resultados del grupo: utilización (vehículos ocupados / total), viajes, distancia recorrida y
  reparto del tiempo: viajando vacío, viajando cargado, cargando/descargando, esperando, libre.
  Del origen: estado y tiempo «esperando transporte».
- Persistencia v4 (sin publicar): nodo `kind: "transporters"` con `transporters {count, speed,
  loadTime, unloadTime}` y `routing.transporter`. Rechazado en v1–v3.
- Editor: botón Transportadores, inspector propio, casilla y lista en la sección de salida; en la
  planta las conexiones con transporte se dibujan discontinuas en el color del grupo con su
  distancia en metros.

## Fuera de alcance

Caminos o pasillos, volver a una base, varias piezas por viaje, aceleración, tiempos aleatorios de
carga, varios pedidos a la vez desde un mismo origen, animación.

## Decisiones mías (corregibles)

- La pieza sale del origen al empezar la carga y entra al destino al empezar la descarga.
- Tiempos de carga y descarga constantes.
