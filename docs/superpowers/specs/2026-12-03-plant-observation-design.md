# Observación 2D

## Objetivo

Ver la planta funcionando a un ritmo que se pueda seguir: piezas avanzando por las cintas,
vehículos viajando, máquinas trabajando y colas llenándose, con una velocidad elegida por el usuario,
sin que lo que se ve cambie los resultados. Sigue al control de corrida (incremento 20). El usuario
pidió hacer los puntos del roadmap en cadena, con mis decisiones marcadas como corregibles.

## Enfoques considerados

- **La sesión mueve el reloj al instante que se dibuja (elegido).** Con velocidad elegida, en cada
  cuadro (~30 por segundo) la sesión corre los eventos anteriores al instante objetivo
  (inicio + velocidad × tiempo real) y deja el reloj en él; el motor da una «foto» del movimiento en
  ese instante. Mover el reloj entre eventos no altera ningún resultado (las estadísticas se
  actualizan en los eventos y solo se leen en las instantáneas); una prueba lo comprueba.
- Interpolar en la interfaz entre instantáneas: duplica en WPF la física de cintas y vehículos.
- Animar traslados entre elementos que el modelo no tiene: inventa movimiento que no existe; la
  animación solo muestra lo que el modelo simula (animación limitada, como dice el roadmap).

## Comportamiento

- **Velocidad** (lista en Ejecutar): 1×, 2×, 5×, 10×, 30×, 100×, 1000×, Máxima y Máxima sin
  gráficos. N× = N segundos simulados por segundo real. Máxima es lo de antes (refresco cada
  200 ms); sin gráficos no refresca hasta pausar o terminar. Se puede cambiar mientras corre.
- **Parar en (s)**: si se escribe un tiempo mayor que el actual y menor que el horizonte, la corrida
  se pausa exactamente en él («Parada en t = …»). Vacío = sin parada.
- La planta muestra en cada cuadro: piezas sobre la cinta en su posición real; vehículos de
  transporte en su posición (con la pieza si van cargados); barra de avance del trabajo en cada
  máquina (preparación o proceso; congelada en avería); piezas en espera como cuadritos en colas.
- Los resultados (tablas y franja) se refrescan como mucho cada 200 ms.
- El resultado final es idéntico a correr de una vez con cualquier velocidad o parada.

## Datos

- Engine: `NetworkRun.GetMotion()` → `PlantMotion(Time, Belts, Vehicles, Work)` con
  `BeltMotion(NodeId, Positions)` (metros desde el inicio, el frente primero), `VehicleMotion(PoolId,
  Vehicle, Position, Loaded, Moving)` y `WorkMotion(NodeId, Progress, SettingUp)`.
- Application: `RunSession.Speed` (s simulados por s real; null = máxima), `RunSession.Publishes`,
  `RunAsync(pause, stopAt)`, `Motion`.

## Fuera de alcance

Colores por tipo de pieza (llega con atributos), piezas viajando entre elementos sin transporte
(el modelo las entrega al instante), puntos de parada por elemento o condición, grabar video.

## Decisiones mías (corregibles)

- Velocidad por defecto: Máxima, para que Ejecutar siga siendo rápido; la velocidad no se guarda en
  el proyecto.
- ~30 cuadros por segundo; los vehículos libres se dibujan donde quedaron.
