# Varias piezas por viaje y almacenes

## Objetivo

Segunda mitad del punto «transporte y almacenamiento»: que un vehículo pueda llevar varias piezas a
la vez y que la planta tenga almacenes (estanterías) con huecos y una estancia mínima, como los
«racks» de FlexSim. El usuario pidió hacer los puntos en cadena, con mis decisiones marcadas como
corregibles.

## Enfoques considerados

- **Capacidad por vehículo, cargando en un mismo origen (elegido).** El vehículo carga la pieza
  pedida y, mientras está allí, las siguientes del mismo origen que ya puedan salir, hasta su
  capacidad; no espera a llenarse. Reparte por orden de carga, agrupando las que van al mismo
  destino. Encaja con el pedido por origen que ya existe.
- Recoger en varios orígenes en un mismo recorrido: requiere planificar rutas (problema del
  repartidor) y cambiar el orden de atención; fuera de alcance.
- Esperar a llenar el vehículo: más tiempo muerto y riesgo de esperar para siempre sin un límite.

- **Almacén como elemento propio (elegido):** bahías × niveles definen los huecos; cada pieza se
  queda al menos la estancia mínima (opcional, con distribución) y sale primero la que primero quedó
  lista. Es una cola con capacidad física, dibujo de estantería y retención.
- Reutilizar la cola con un tiempo mínimo: mezcla dos conceptos y complica la cola de prioridad.

## Comportamiento

- Transportadores: «Piezas por viaje» (1 a 1000, 1 por defecto). Con 1 todo es igual que hoy.
- Un pedido del mismo origen se suma al vehículo que está cargando allí si le cabe, aunque haya
  pedidos de otros orígenes esperando (el vehículo ya está en el sitio). Cada pieza tarda su tiempo
  de carga y de descarga. Si al terminar de cargar la siguiente pieza ya no puede salir, el vehículo
  parte y esa pieza vuelve a pedir como cualquier otra.
- Paradas: destinos en el orden en que se cargó su primera pieza; en cada parada se descargan todas
  las piezas para ese destino, una tras otra; si el destino no puede recibir, el vehículo espera allí.
- Resultados del grupo: viajes (recorridos cargados terminados) y piezas llevadas. La animación
  dibuja hasta tres piezas dentro del vehículo.
- Almacén: bahías (1 a 1000) × niveles (1 a 100), como máximo 100 000 huecos; huella de 1 m por
  bahía × 1,2 m. Recibe mientras le queden huecos (las reservas de transporte cuentan). Estancia
  mínima opcional por pieza; sin ella, una pieza puede salir en cuanto llega. Las listas salen por
  orden en que quedaron listas. Informa contenido, medio y máximo, tiempo lleno, piezas listas,
  estancia media y espera media (el tiempo después de quedar lista).

## Datos

- Model: `TransporterPoolDefinition.Capacity` (init, 1 por defecto); `StorageNodeDefinition(Id,
  StorageDefinition(Bays, Levels, MinimumStay), Routing)` con `FlowNodeKind.Storage`.
- Engine: `TransporterPoolState` con carga por vehículo; `StorageState`; NodeSnapshot
  `CarriedCount`, `ReadyCount`, `MeanStayTime`; `VehicleMotion.Load`.
- Persistencia v4: `transporters.capacity` (se omite si es 1); `kind: "storage"` con
  `storage: {bays, levels, minimumStay}` (`minimumStay` distribución v3 opcional) y `routing`.

## Fuera de alcance

Recoger en varios orígenes, elegir hueco concreto, almacenes con operario o grúa propios,
estancias por tipo, prioridades al sacar.

## Decisiones mías (corregibles)

- El vehículo no espera a llenarse; lleva lo que ya está listo en ese origen.
- Un pedido del mismo origen se adelanta a otros pedidos si el vehículo ya está allí.
- Entrega por orden de carga, agrupando por destino.
- Almacén con 1 m por bahía y 1,2 m de fondo; al crearlo, 4 bahías × 3 niveles.
