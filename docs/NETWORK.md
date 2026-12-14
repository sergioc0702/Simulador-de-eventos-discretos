# Redes, capacidades, bloqueo y rutas

[Documentación](README.md) · [Inicio](../README.md)

<details>
<summary>Contenido</summary>

- [Asignación de operarios y unidades](#asignación-de-operarios-y-unidades)
- [Monitor de conexiones](#monitor-de-conexiones)
- [Arquitectura](#arquitectura)
- [Elementos y capacidad](#elementos-y-capacidad)
- [Reglas de enrutamiento](#reglas-de-enrutamiento)
- [Jalar piezas](#jalar-piezas)
- [Tipos de entidad](#tipos-de-entidad)
- [Averías de máquinas](#averías-de-máquinas)
- [Tiempos de preparación](#tiempos-de-preparación)
- [Máquinas por lotes](#máquinas-por-lotes)
- [Ensamblar y separar](#ensamblar-y-separar)
- [Operarios](#operarios)
- [Cintas transportadoras](#cintas-transportadoras)
- [Transportadores](#transportadores)
- [Caminos y pasillos](#caminos-y-pasillos)
- [Almacenes](#almacenes)
- [Máquinas con varias piezas a la vez y turnos](#máquinas-con-varias-piezas-a-la-vez-y-turnos)
- [Horarios y tablas de llegadas](#horarios-y-tablas-de-llegadas)
- [Tipos de producto y atributos](#tipos-de-producto-y-atributos)
- [Bloques de lógica](#bloques-de-lógica)
- [Transferencias, notificaciones y equidad](#transferencias-notificaciones-y-equidad)
- [Protección y diagnóstico](#protección-y-diagnóstico)
- [Resultados e interfaces](#resultados-e-interfaces)
- [Ejemplo, pruebas y rendimiento](#ejemplo-pruebas-y-rendimiento)

</details>

## Asignación de operarios y unidades

El grupo conserva el orden inicial de cada solicitud y su prioridad al registrarla. Una reasignación anula la llegada pendiente del recorrido anterior. Se conserva el trabajo activo, las entregas cargadas y los equipos de varias personas. Los trayectos de vuelta a la base siguen disponibles para nuevas llamadas.

Cada bloque Tomar recurso presenta la pieza de cabecera. El recurso compara esas solicitudes con las de las fichas. FIFO y prioridad respetan la primera solicitud incluso cuando no cabe. FirstFit recorre la lista por antigüedad hasta encontrar una solicitud que pueda atenderse completa. La devolución de unidades y la retirada de solicitudes vuelven a evaluar la espera.

## Monitor de conexiones

RunSession publica el recuento de entregas del registro de la réplica 1. La selección fallida conserva el puerto elegido o indica que se intentaron las alternativas disponibles. La inspección no vuelve a evaluar expresiones ni consume sorteos. El estado mostrado describe el destino en el instante observado. Si no hay una causa específica confirmada se indica que el destino no acepta la pieza.

Con eventos pendientes, una espera puede resolverse. Al agotarse el calendario con trabajo pendiente se informa del estancamiento. El detector busca un ciclo entre orígenes que esperan a un único destino. No demuestra ausencia de otros ciclos con múltiples alternativas. Los grupos incompletos se muestran como contenido pendiente, sin atribuir el bloqueo al siguiente equipo.

## Arquitectura

NetworkDefinition contiene una copia inmutable de los nodos y RoutingDefinition una copia de
sus rutas. Los registros de definición no contienen estado de ejecución. NetworkRun compila los
IDs a referencias una sola vez, crea estados privados por nodo y utiliza el calendario existente.
ProductionLineRun fue un adaptador de cuatro nodos: no se mantienen dos motores de producción.
Desde el incremento 7 es una utilidad de pruebas (tests/Shared), no parte del producto.
Las 40 pruebas anteriores se conservan sin cambiar sus resultados esperados.

Model conserva definiciones/validación; Engine/Flow separa fuente, cola, procesador, salida y
selección de destinos. NetworkRun coordina transferencias, contadores y corridas. No hay dependencias
nuevas, archivos en el motor, interfaz gráfica, plugins ni estado global mutable.

## Elementos y capacidad

- La fuente por intervalo genera una o varias piezas por llegada. Por defecto, el siguiente
  intervalo empieza al salir la última pieza del grupo. Con llegadas independientes, la generación
  continúa durante el bloqueo. El límite total cuenta piezas y puede recortar el último grupo.
- Cola: capacidad positiva o null para ilimitada. La capacidad cuenta solo entidades esperando,
  no la entidad que ya está en la máquina. Capacidad cero se rechaza; no hay rendezvous en esta etapa.
- Cada puesto retiene el producto terminado hasta poder transferirlo. Los demás puestos pueden
  seguir trabajando. En una máquina por lotes, las piezas comparten el ciclo y salen individualmente.
- Salida: acepta inmediatamente y acumula resultados; no conserva las entidades completadas.
- Almacén: bahías × niveles huecos; retiene cada pieza al menos su estancia mínima (ver «Almacenes»).

La cola admite FIFO, LIFO, prioridad, orden aleatorio con sorteo al entrar y atributo ascendente.
Al alcanzar el tamaño de grupo o vencer el plazo desde la primera pieza pendiente,
la cola fija el orden de ese grupo. Las llegadas posteriores forman el siguiente grupo.
`ReadyToLeave` indica cuántas piezas están listas y `BatchDeadline` indica el vencimiento
del grupo en formación, si existe.

En prioridad no preventiva, un número menor significa mayor prioridad. Los empates
se resuelven por orden de entrada a esa cola. La prioridad se configura por fuente y viaja con
la entidad; si el tipo de la entidad tiene prioridad en el catálogo, esa la reemplaza (ver «Tipos de
producto y atributos»). Una llegada prioritaria no interrumpe trabajo en servicio ni evita al ocupante
de una máquina bloqueada. No hay prioridad por expresiones.

Al transferir se quita la entidad del origen y se registra en el receptor antes de agendar nuevas
acciones. Los errores de programación de tiempos conservan la ubicación de diagnóstico. La corrida
se marca fallida y no se reanuda. En una línea simple sin transformaciones ni transporte, el balance es

`creadas = salidas + retenidas en fuentes + esperando en colas + en máquinas`

Las máquinas bloqueadas siguen contando como contenido. No hay descartes automáticos para cumplir
un límite de memoria. La capacidad ilimitada es una elección explícita que puede consumir RAM.

## Reglas de enrutamiento

| Regla | Elección | Si no hay capacidad |
|---|---|---|
| ByOutput | La primera ruta recibe copias o piezas y la segunda recibe el original o la caja con su contenido restante. | Espera por el destino asignado. |
| Fixed | Un único destino | Retiene la entidad. |
| RoundRobin | Alterna entre destinos disponibles; avanza al confirmar transferencia | Espera si todos están llenos. |
| ShortestQueue | Cola disponible con menos entidades esperando; empate por orden de rutas | Espera si todas están llenas. |
| Weighted | Sorteo por pesos relativos al entrar la entidad al nodo | Espera por el destino elegido, sin volver a sortear. |
| ByType («Según tipo») | La ruta cuyo tipo coincide con el de la entidad; si no hay, la ruta sin tipo | Espera por ese destino. Un tipo sin ruta ni ruta por defecto hace fallar la corrida con un mensaje que nombra nodo y tipo. |
| ByAttribute («Según atributo») | La primera ruta, en orden, cuya condición (`peso > 10`) se cumple; si ninguna, la ruta sin condición | Espera por ese destino. Una entidad que no cumple ninguna y sin ruta «en otro caso» hace fallar la corrida con un mensaje que nombra el nodo. |
| FirstAvailable («Primer destino libre») | La primera conexión, en el orden de la lista, cuyo destino acepta esa pieza | Espera y vuelve a probar al abrirse lugar. |
| RandomAvailable («Al azar entre los libres») | Sortea solo entre destinos que aceptan la pieza, según sus pesos. Con pesos iguales el reparto es uniforme, y con peso cero la conexión queda fuera | Si falta una candidata de peso positivo, espera. |
| ByExpression («Según expresión») | La expresión da el número de conexión (1 a N). Se evalúa en el primer intento de salida. Un resultado fraccionario o fuera del intervalo detiene la corrida con un diagnóstico | Espera por la misma conexión. |

Weighted admite pesos finitos no negativos y total positivo finito. Pesos 25/75 representan
25 %/75 %; no se exige sumar 100. Peso cero nunca se selecciona. Se conserva la elección en
la entidad mientras espera, incluso si otra entidad cambia la cabeza de una cola prioritaria.
Esto evita sesgar las probabilidades hacia destinos más libres a base de volver a sortear.

Cada nodo ponderado tiene su propio flujo xoshiro256** (Engine/Randomness), con semilla derivada de
la semilla maestra, el Id del nodo y el propósito Routing (StreamSeed.Derive). La secuencia la define
el código del motor, no System.Random: se repite en cualquier versión de .NET con la misma semilla,
modelo y versión del motor. Reordenar nodos o añadir nodos no cambia los números de los existentes;
renombrar un nodo le da otro flujo. El orden de las rutas dentro de un nodo sí influye, porque fija
los tramos acumulados de peso.
«Al azar entre los libres» usa el mismo flujo de rutas que «Por pesos» y consume un número solo
si hay más de una candidata. «Según expresión» usa el flujo de expresiones si la fórmula incluye
una distribución. Las demás reglas eligen el destino de forma determinista.

«Por hora del día» se podrá escribir como expresión en el incremento 46. «Por tabla» necesitará
las tablas globales del incremento 51.

## Jalar piezas

Una cola, una máquina o un almacén puede elegir la pieza que recibe cuando libera lugar. Si ya
tiene espacio al llegar una pieza que cumple los requisitos, la toma en ese momento. Cuando hay
varias entradas en espera, cada una ofrece su primera pieza, siempre que su regla de salida
la envíe a este receptor. Si la ganadora está retenida por otra condición, se prueba la siguiente.

| Regla | Pieza que gana |
|---|---|
| En orden de las entradas | La primera según el orden de los elementos de la planta. |
| La que más esperó | La de la entrada que lleva más tiempo bloqueada. |
| La más urgente | La de menor número de prioridad. |
| Mayor valor de una expresión | La que obtiene el valor más alto al evaluar la expresión con sus atributos. |

Los empates se resuelven por el orden de los elementos de la planta. El requisito opcional
«Solo jalar si» descarta las piezas para las que la expresión da cero. Una regla de salida que
busca destinos libres puede elegir otro receptor. Con transportador, la ganadora reserva su lugar
al pedir el vehículo, y la reserva cuenta para la capacidad. La condición se comprueba al elegir
la pieza y la elección se conserva hasta descargarla.

## Tipos de entidad

Cada entidad lleva un tipo entero (por defecto 1). Una entrada puede repartir tipos por peso con su
propio flujo (propósito EntityType), de modo que agregar tipos no altera llegadas ni servicios. Una
máquina usa el tiempo de `TimesByType` del tipo de la entidad o, si no lo tiene, su tiempo general.
`NetworkSnapshot.Types` informa por tipo: creadas, completadas, en el sistema, permanencia media y
espera media en colas de las completadas. Sus sumas coinciden con los totales globales.

## Averías de máquinas

`ProcessorDefinition.Breakdowns` define el tiempo entre averías (reloj, desde el fin de la reparación
anterior; la primera desde t = 0) y el tiempo de reparación, con flujos propios (Failure y Repair).
Una avería interrumpe el proceso, que se reanuda con el tiempo que faltaba. En avería la máquina no
recibe ni entrega; al repararse avisa a sus orígenes. Los estados procesando, bloqueada, libre y en
avería son excluyentes: servicio + bloqueo + inactividad + avería = tiempo observado. El calendario
no cancela eventos: el fin de proceso previsto antes de la avería se descarta al llegar y el nuevo
nunca es anterior al original. Con averías siempre hay eventos futuros, así que la corrida no se
declara estancada y avanza hasta el horizonte. Nuevos campos: IsDown, DownTime y FailureCount.

## Tiempos de preparación

`ProcessorDefinition.Setup` prepara la máquina antes de procesar: al cambiar el tipo respecto de la
entidad anterior (la primera no se prepara) o antes de cada entidad. La entidad ocupa la máquina
durante la preparación; el tiempo de proceso se sortea al terminarla. La preparación usa su propio
flujo (Setup) y una avería la interrumpe y la reanuda igual que al proceso. Los estados preparando,
procesando, bloqueada, libre y en avería son excluyentes y suman el tiempo observado; la utilización
cuenta solo el proceso. Nuevos campos: IsSettingUp, SetupTime y SetupCount.

## Máquinas por lotes

`ProcessorDefinition.Batch` hace que la máquina junte `Size` entidades y las procese juntas con un
solo tiempo de proceso; con `MaxWait` arranca un lote incompleto ese tiempo después de la primera
entidad. Solo recibe mientras junta; al terminar entrega en orden de llegada y no recibe hasta
vaciarse, quedando bloqueada si el destino está lleno. El tipo del lote (tiempos por tipo y
preparación) es el de la primera entidad. Si el plazo vence durante una avería, el lote arranca al
repararse. Estados excluyentes: juntando, preparando, procesando, bloqueada, libre y en avería.
Nuevos campos: IsCollecting, CollectingTime y BatchCount. Sin lote la máquina es un lote de uno y se
comporta igual que antes.

## Ensamblar y separar

`ProcessorDefinition.Assembly` (`AssemblyDefinition(outputType, parts)`) junta una receta de piezas
por tipo y, tras preparar y procesar con el tipo resultante, la convierte en una entidad nueva de
ese tipo. La máquina solo acepta las piezas que la receta aún necesita (`NodeState.Accepts`): las
demás esperan aguas arriba, por eso conviene una cola por componente; una cola común con una pieza
sobrante al frente se bloquea. Una pieza de un tipo ajeno a la receta hace fallar la corrida con un
mensaje que nombra el nodo y el tipo. El producto hereda creación, espera y prioridad de la pieza
más antigua.

`ProcessorDefinition.Split` (`SplitDefinition(count, outputType)`) recibe una entidad y entrega
`count` en orden: la original más copias, o con `outputType` entidades nuevas de ese tipo que
sustituyen a la original. Lote, ensamblaje y separación se excluyen.

En estas máquinas la ruta (ponderada o según tipo) se elige para lo que sale, no para lo que entra.
Contadores: `CreatedCount` sigue contando solo las entradas; `GeneratedCount` y `ConsumedCount`
cuentan lo que aparece y desaparece. En el sistema = creadas + generadas − completadas − consumidas,
y `IsStalled` usa ese valor. Por tipo, las creadas incluyen las generadas y hay `ConsumedCount`.
Los Ids salen de un contador propio; sin estas funciones coinciden con los de antes.

## Operarios

`OperatorPoolNodeDefinition(Id, OperatorPoolDefinition(Count))` (`FlowNodeKind.Operators`) es un
grupo de operarios intercambiables: un elemento de la planta sin rutas, al que ninguna ruta puede
apuntar. `ProcessorDefinition.Operators = OperatorUse(PoolId, Count, Mode)` hace que la máquina pida
`Count` operarios antes del tramo indicado por `Mode` (`Processing`, `Setup` o
`SetupAndProcessing`, que los conserva de la preparación al fin del proceso) y los devuelva al
terminarlo, antes de entregar la pieza. Si no alcanzan, la máquina queda «esperando operario»
(`IsWaitingOperator`, `OperatorWaitTime`, un estado excluyente más). Por defecto, el grupo respeta el orden de llegada y una petición grande al frente retiene a las siguientes. Una avería durante el trabajo conserva los operarios; una avería mientras espera retira la
petición y la repite al repararse. El grupo informa operarios ocupados (`Content`), ocupación media
(`MeanContent`), utilización = ocupación media / tamaño, `BusyTime` por operario y `WaitingRequests`.

Con `OperatorPoolDefinition(Count, WalkSpeed)` los operarios **caminan** (incremento 22): cada uno
tiene un lugar en la planta (al inicio, el centro del grupo). Cuando una petición cabe se reservan los
libres más cercanos a la máquina (empate: el de menor número), caminan en línea recta de centro a
centro a `WalkSpeed` m/s y el tramo empieza cuando llega el último; mientras tanto la máquina está
«operario en camino» (`IsOperatorComing`, dentro de la espera de operario). Al soltarlos quedan en la
máquina. Si la máquina se avería mientras vienen, la petición se retira y quedan libres donde estén.
El grupo informa además `WalkTime` (operario-segundos caminando) y `Distance` (metros); el camino
cuenta como tiempo ocupado. Requiere las posiciones del grupo y de sus máquinas, como los transportadores.
Con `ReturnHome` (solo si caminan, incremento 23) los operarios que quedan libres y no tienen otra
petición vuelven al centro del grupo; si una máquina los llama mientras vuelven, salen desde donde
están. El regreso suma a `WalkTime` y `Distance` pero no cuenta como ocupado.

## Cintas transportadoras

`ConveyorNodeDefinition(Id, ConveyorDefinition(Length, Speed, Spacing), Routing)`
(`FlowNodeKind.Conveyor`) recibe y envía piezas como una cola, pero cada pieza tarda en llegar al
final. Es una cinta con acumulación: todas avanzan a `Speed` o están paradas y nunca quedan a menos
de `Spacing` de la de delante. Una pieza llega al final en max(entrada + L/v, última salida + s/v);
si su destino no la acepta, la cinta queda bloqueada y las de detrás se juntan. Entra otra cuando la
última avanzó `Spacing`: en max(entrada de la última + s/v, última salida + ((m + 1)·s − L)/v), con m
piezas sobre la cinta, y solo si caben (capacidad ⌊L/s⌋ + 1, como máximo 100 000). Ambos instantes
se programan en el calendario. Orden FIFO; el tiempo en la cinta suma permanencia pero no espera.
Informa contenido, medio y máximo, tiempos vacía, llena y bloqueada, e `IsFull`, que la instantánea
ahora da también para colas con capacidad.

## Transportadores

`TransporterPoolNodeDefinition(Id, TransporterPoolDefinition(Count, Speed, LoadTime, UnloadTime))`
(`FlowNodeKind.Transporters`) es un grupo de 1 a 1000 vehículos que llevan una pieza por viaje (o
varias, con `Capacity`; ver abajo). No
recibe piezas ni tiene rutas: un elemento con rutas lo usa poniendo `RoutingDefinition.TransporterId`.
Cuando su pieza del frente puede salir, el origen elige destino con su regla, **reserva** el sitio
(la reserva cuenta para la capacidad de colas, cintas y máquinas; en ensamblaje, por tipo) y pide un
vehículo; la pieza sigue en el origen («esperando transporte»). Cada origen tiene como máximo un
pedido pendiente. Los pedidos se atienden por orden de llegada; va el vehículo libre más cercano
(empate: el de menor número). El vehículo viaja vacío, carga si la pieza puede salir (si no, espera
allí; p. ej. máquina en avería), viaja cargado, entrega en cuanto el destino puede recibir (si no,
espera con la pieza) y descarga. La pieza sale del origen al empezar la carga y entra al destino al
empezar la descarga. El vehículo queda donde descargó.

Las distancias son rectas entre centros del plano (`PlantPoint`, metros); el motor las recibe en
`NetworkRun(definition, seed, options, positions)` y Application las toma del layout completando
las posiciones que falten. Tiempo de viaje = distancia / `Speed`. El grupo informa utilización
(vehículo-segundos ocupados / total), pedidos en espera, viajes, distancia recorrida y el tiempo
viajando vacío, viajando cargado, cargando o descargando, esperando y libre; el origen,
`IsWaitingTransport` y `TransportWaitTime`.

Con `TransporterPoolDefinition.ReturnHome` (incremento 23), un vehículo que descarga y no tiene
pedidos vuelve al centro del grupo; un pedido que llega mientras vuelve lo saca desde donde está, y
para elegir el vehículo más cercano cuentan también los que vuelven. El regreso no cuenta como ocupado
ni como libre: se informa en `ReturnTime`, y sus metros en `Distance` (si se interrumpe, solo los
recorridos).

Con `TransporterPoolDefinition.Capacity` mayor que 1 (incremento 24, de 1 a 1000) un vehículo lleva
varias piezas. No espera a llenarse: mientras carga en un origen, un pedido nuevo de ese mismo origen
se suma a su carga si le cabe, aunque haya pedidos de otros orígenes esperando (el vehículo ya está
allí). Cada pieza tarda su `LoadTime` y su `UnloadTime`. Si al terminar una carga la siguiente pieza
sumada ya no puede salir, el vehículo parte y ese pedido vuelve a la fila como cualquier otro. Las
paradas son los destinos en el orden en que se cargó su primera pieza; en cada una descarga, una tras
otra, todas las piezas para ese destino, y si el destino no puede recibir, espera allí con ellas.
`Trips` cuenta recorridos cargados terminados (al vaciarse el vehículo) y `CarriedCount` las piezas
entregadas; `VehicleMotion.Load` dice cuántas lleva cada vehículo. Con `Capacity` 1 todo es igual que
antes.

## Caminos y pasillos

`WaypointNodeDefinition(Id, Routing)` (`FlowNodeKind.Waypoint`, incremento 23) es un punto de paso:
no recibe ni envía piezas y sus rutas son **tramos de pasillo** hacia otros puntos de paso, que sirven
en los dos sentidos. La validación exige que sus rutas apunten a puntos de paso distintos y sin
repetir, sin transportador, y que ninguna otra ruta apunte a un punto de paso. Si la planta tiene
puntos de paso, todo viaje de vehículos y operarios que caminan va del punto donde está al punto de
paso más cercano (empate: el primero), por el camino más corto de tramos (Dijkstra, calculado una vez
por destino) hasta el punto de paso más cercano al destino y de ahí a su centro. Origen y destino con
el mismo punto de acceso pasan por él. Quien se detiene en medio de un tramo (un regreso interrumpido,
un operario cuya máquina se averió) entra por el mejor de los dos extremos de ese tramo. Para elegir
el vehículo u operario más cercano se usa la longitud de ese camino. Sin puntos de paso, todo sigue en
línea recta. Al crear la corrida se exige que el centro de cada grupo que viaja y los de los elementos
a los que va estén unidos por tramos; si no, `ArgumentException` con el par que no lo está. Los puntos
de paso necesitan posición como los demás elementos que usan distancias.

## Almacenes

`StorageNodeDefinition(Id, StorageDefinition(Bays, Levels, MinimumStay), Routing)`
(`FlowNodeKind.Storage`, incremento 24) es una estantería de `Bays` (1 a 1000) × `Levels` (1 a 100)
huecos, a lo sumo 100 000. Recibe mientras le queden huecos; las reservas de transporte cuentan como
ocupadas. `MinimumStay` (distribución opcional, una muestra por pieza de su propio generador) es lo
mínimo que se queda cada pieza; sin ella, una pieza puede salir en cuanto llega. Las piezas listas
salen en el orden en que quedaron listas, con las rutas y el transportador del almacén como una cola.
Informa contenido, medio y máximo, tiempo lleno, `ReadyCount` (piezas listas para salir),
`MeanStayTime` (estancia media de las que salieron) y espera media (el tiempo desde que quedaron
listas hasta que salieron). En el plano ocupa 1 m por bahía y 1,2 m de fondo.

## Máquinas con varias piezas a la vez y turnos

`ProcessorDefinition.Capacity` (incremento 25, de 1 a 1000, 1 por defecto) da a la máquina N puestos
independientes: cada pieza toma el primer puesto libre y empieza en el acto con su propio tiempo
(sorteado al empezar), su preparación y sus operarios. Salen en el orden en que terminan; una pieza
terminada que no puede salir ocupa su puesto. Una avería detiene todos los puestos y cada uno sigue
con lo que le faltaba. No se combina con lotes, ensamblar ni separar (la validación lo rechaza). Con
capacidad 1 el orden de eventos es el de antes. `BusyTime` y `SetupTime` son por puesto (tiempo de
puesto / N), así que la utilización es la fracción de los puestos ocupados; `WorkMotion.Place` dice a
qué puesto corresponde cada barra de progreso.

`ProcessorDefinition.Shifts` (`ShiftDefinition(Cycle, Periods)` con `WorkPeriod(Start, End)` en
segundos dentro del ciclo, de 1 a 1000 periodos ordenados y sin solaparse, ciclo de hasta un año) es
un horario que se repite desde t = 0. Dos periodos que se tocan, también a través del fin del ciclo,
son uno solo. Fuera de turno la máquina no recibe ni empieza trabajo; un lote cuyo plazo vence fuera
de turno arranca con el próximo turno. Al terminar el turno, según `AtEnd`:

- `Finish` (por defecto): lo empezado sigue hasta acabar y lo terminado sale.
- `Pause`: como una avería, lo empezado se congela y sigue con lo que le faltaba en el próximo turno, y
  nada sale. Las piezas que esperaban operarios retiran el pedido y lo repiten al volver; los
  operarios ya prestados se quedan con la máquina.

El inicio y el fin de turno van con prioridad −2 (antes que las llegadas y finalizaciones del mismo
instante, así el periodo es [inicio, fin)), y en modo `Pause` la congelación va con prioridad +1: la
pieza que termina justo a la hora del fin termina. Las averías siguen en tiempo de reloj; una
reparación fuera de turno deja la máquina parada hasta el próximo turno en modo `Pause`. Nuevos campos:
`IsOffShift` y `OffShiftTime` (tiempo de reloj fuera de los periodos). La utilización sigue sobre el
tiempo total, y los experimentos informan además `OffShiftFraction`.

## Horarios y tablas de llegadas

`SourceDefinition.Schedule` (incremento 26) es un `ShiftDefinition` con `AtEnd = Finish` (los
periodos en que llegan piezas). El intervalo solo corre dentro de los periodos: un reloj de trabajo
(`WorkClock`, con búsqueda binaria y saltos de ciclos enteros) convierte la hora de liberación en tiempo
de trabajo, le suma el intervalo y lo vuelve a la hora. Con 1 h de intervalo y un horario de 8:00 a
17:00 llegan a las 8, 9, …, 16 y la siguiente a las 8:00 del día siguiente; con intervalos
exponenciales es un proceso de Poisson que se apaga fuera del horario. Una llegada que cae justo al
final de un periodo pasa al inicio del siguiente, y la primera llegada fuera de horario llega al
abrir. Si la pieza sale de la entrada fuera de horario (estaba bloqueada), el intervalo empieza al
abrir. El intervalo sigue contando desde que la pieza anterior sale, como hasta ahora; para no perder
llegadas cuando lo de adelante está lleno, se pone una cola sin límite después de la entrada.

`SourceDefinition.Table` (`ArrivalTable(Rows)` con `ArrivalRow(Time, Quantity, Type?)`, hasta 10 000
filas de 1 a 100 000 piezas, en orden de hora) crea las piezas de cada fila juntas a su hora, aunque
la entrada esté llena: quedan en la entrada, en orden, y salen por sus rutas (o con su transportador)
como de una cola. Una fila sin tipo usa el reparto de tipos de la entrada. Sin `Cycle` las horas cuentan
desde 0; con `Cycle`, van dentro del ciclo y la tabla se repite. Con tabla no se usan la primera llegada
ni el intervalo; horario y tabla se excluyen. En los dos modos `Count` es el máximo de piezas: una fila
crea solo las que faltan. La entrada con horario informa `IsOffShift` y `OffShiftTime` (tiempo fuera de
los periodos, calculado con el reloj de trabajo, sin eventos propios) y los experimentos su
`OffShiftFraction`.

## Tipos de producto y atributos

`NetworkDefinition.Types` (incremento 27) es el catálogo de tipos: `EntityTypeDefinition(Type, Name)`
con `Color` (`#RRGGBB`, solo para dibujar) y `Priority` opcionales. Números ≥ 1 sin repetir y nombres
de 1 a 40 caracteres sin repetir (sin distinguir mayúsculas). La prioridad de un tipo reemplaza la de
la entrada al crear la entidad y también al ensamblar o separar con ese tipo; sin prioridad propia,
la entidad conserva la de su entrada (o la de la pieza más antigua al ensamblar). Los tipos que no
están en el catálogo funcionan como siempre.

`SourceDefinition.Attributes` son `AttributeAssignment(Name, Value)` con `Type` opcional: al crear cada
entidad, la entrada sortea su valor de la distribución (con un generador propio de la entrada, propósito
`Attribute`, en el orden de la lista); con `Type`, solo las entidades de ese tipo lo reciben. Un atributo
que la entidad no recibió vale 0 y los atributos no cambian después. Los nombres empiezan con una letra
y usan letras, números o `_` (hasta 40); el mismo nombre puede repetirse en una entrada solo con tipos
distintos, y la planta admite hasta 32 nombres. La entidad guarda un arreglo compartido e inmutable
indexado por el orden ordinal de los nombres (null si la planta no usa atributos): las piezas que salen
de separar comparten el de la original y el producto de ensamblar toma el de su pieza más antigua.

`RoutingRule.ByAttribute` usa `RouteDefinition.Condition` (`AttributeCondition(Attribute, Comparison,
Value)` con `<`, `≤`, `>`, `≥`, `=`, `≠` y un valor finito). La elección se fija al entrar la entidad al
nodo, como en «Según tipo». Solo una ruta puede quedar sin condición y las condiciones solo se admiten
con esta regla (los pasillos no las llevan). `ProcessorDefinition.TimeAttribute` multiplica el tiempo
sorteado (o el de su tipo) por el atributo de la entidad: en lotes, la primera; en ensamblajes, la más
antigua. Las distribuciones no dan negativos, así que el tiempo tampoco. La validación rechaza un
atributo usado en una condición o en una máquina que ninguna entrada fija, para que una falta de
ortografía no pase inadvertida.

Para dibujar, `PlantMotion` informa el tipo de cada pieza de las cintas (`BeltMotion.Types`), de las
primeras 32 de cada cola (`Waiting`) y de lo que lleva cada vehículo (`Cargo`). Sin catálogo ni
atributos, todo es idéntico a antes: mismos resultados con la misma semilla.

## Bloques de lógica

Incremento 29. Seis tipos de nodo (`FlowNodeKind` Assign, Wait, Acquire, Release, Synchronize y
Resource) que las piezas recorren como cualquier otro elemento; en el plano son fichas de 1,5 × 1,5 m
(el recurso, 3 × 1,5 m) sin lugar físico: un viaje en vehículo desde un bloque empieza donde se dibujó.

- **Asignar** (`AssignDefinition`): hasta 100 `AttributeChange(Name, Operation, Value)` con `Type`
  opcional, aplicados en orden según el tipo con que llega la pieza. `Set` fija y `Add` suma al valor
  actual (0 si no lo tenía) un valor sorteado con un generador propio del bloque (propósito
  `Attribute`). Después, con `NewType`, la pieza cambia de tipo como al separar: cuenta como consumida
  de su tipo y creada del nuevo, y conserva atributos, recursos y tiempo en el sistema. La ruta se
  elige con la pieza ya cambiada. Lo que fija un Asignar cuenta como atributo dado para condiciones,
  máquinas y Sincronizar.
- **Soltar recurso** (`ReleaseDefinition`): la pieza devuelve todas las unidades que lleva de ese
  recurso (si no lleva, pasa igual). Asignar y Soltar no demoran: retienen una pieza solo mientras lo
  de adelante no tiene lugar.
- **Esperar** (`WaitDefinition(Rule, Count, WatchedId, Capacity)`): fila FIFO con capacidad opcional.
  `UntilBelow` deja salir la pieza del frente mientras el elemento vigilado (otro que guarde piezas)
  tenga menos de `Count`, contando las que ya van hacia él en vehículo; el vigilado avisa al bloque
  cada vez que cambia su contenido. `Batch` deja salir grupos de `Count`: completo el grupo, sus piezas
  salen una tras otra aunque lleguen más; la capacidad, si la hay, debe dar lugar a un grupo entero.
- **Recurso** (`ResourceDefinition(Count)`, de 1 a 10.000 unidades): no recibe ni envía piezas. Su
  contenido son las unidades en uso y su utilización, el promedio de unidades en uso entre `Count`.
- **Tomar recurso** (`AcquireDefinition(ResourceId, Units, Capacity)`): fila FIFO cuya pieza del frente
  sale solo cuando el recurso le presta `Units` unidades (de 1 a las del recurso), que se lleva
  (`FlowEntity.Held`, copia al escribir, por índice de recurso). Las unidades se prestan justo antes de
  mover la pieza, ya elegido su destino; si adelante no hay lugar, el bloque deja de esperar unidades
  para no retenerlas sin uso. La regla del recurso decide qué bloque se atiende primero. Por defecto se usa la hora de entrada de la pieza del frente. No envía con transportadores.
- Una pieza devuelve lo que lleve al llegar a una salida o al consumirse (ensamblar, separar con tipo
  nuevo); las piezas nuevas empiezan sin recursos y al separar sin tipo nuevo la original conserva los
  suyos. Devolver más unidades de las prestadas detiene la corrida con un error del motor.
- **Sincronizar** (`SynchronizeDefinition(MatchAttribute)`): guarda aparte las piezas de cada entrada
  (necesita al menos dos) y deja salir una de cada una juntas, en el orden de las entradas; con
  `MatchAttribute`, el juego se forma en cuanto cada entrada tiene una pieza con el valor de la que
  acaba de llegar (la más antigua de cada una).

El tiempo en Esperar, Tomar y Sincronizar cuenta como espera; su `NodeSnapshot.IsWaitingCondition`
dice si esperan su condición (no lugar adelante). La validación nombra el bloque y lo que falta. En
Application, `NodeKinds` reúne qué mide cada tipo: utilización (máquinas, grupos y recursos),
contenido que vale seguir en series y escenarios (los que guardan piezas) y salidas (todos menos
grupos y recursos), además de su nombre en español.

## Transferencias, notificaciones y equidad

Al liberar capacidad se despiertan únicamente los predecesores directos. Una cola de trabajo
iterativa, sin duplicados, procesa esos avisos al final de la llegada/finalización actual. No se
hacen escaneos periódicos del grafo, sondeos temporizados ni llamadas recursivas entre nodos.
Cada callback y sus transferencias inmediatas son atómicos respecto a Step y cancelación.

Los predecesores de un destino compartido reciben avisos en orden rotatorio. Así, dos alimentadores
continuamente listos no privilegian siempre al primero declarado. Esto no sustituye una disciplina
de prioridad global entre máquinas ni garantiza resolver todos los bloqueos de un grafo cíclico.

El calendario mantiene como máximo una llegada pendiente por fuente no bloqueada y una finalización
por procesador en servicio. Los avisos pendientes están acotados por la cantidad de nodos.
Crear N entidades durante una corrida no implica almacenar N entidades simultáneas.

## Protección y diagnóstico

SimulationOptions distingue MaxEventsAtSameTime del nuevo MaxTransfersAtSameTime; ambos tienen
valor predeterminado 1.000.000. El segundo, validado por NetworkRun, cuenta transferencias inmediatas
a través de callbacks sucesivos en el mismo instante. Un ciclo sin demora no puede escapar al
límite por ejecutarse dentro de un callback. Superarlo falla antes de mover la siguiente entidad.
Un lote legítimo muy grande también puede alcanzar el umbral; se puede configurar conscientemente.

NetworkRun.IsStalled indica que quedan entidades y no hay eventos futuros, sin fallo del motor:
por ejemplo, dos procesadores terminados esperando espacio mutuamente. No se anuncia ese caso como
una corrida completada. IsFaulted distingue excepciones/límites; ante fallo solo se consultan datos
de diagnóstico. No hay resolución automática de bloqueos mutuos.

Se rechazan IDs vacíos/duplicados, nodos no soportados, referencias inexistentes, destinos fuente,
autoconexiones, destinos duplicados y rutas incompatibles con la política. ShortestQueue solo
acepta colas. Los nodos distintos de salida requieren rutas; las salidas no pueden tenerlas.
No se exige que todo ciclo alcance una salida: el diagnóstico temporal o de estancamiento corresponde
a la corrida. El horizonte conserva la semántica exclusiva del calendario.

## Resultados e interfaces

NetworkRun expone Step, RunUntil, GetNodeSnapshot(id), GetSnapshot(), contadores globales,
PendingEventCount, IsFaulted e IsStalled. La instantánea global copia los estados actuales en una
colección de solo lectura. Consultar un nodo es O(1) y no construye la instantánea global.

Desde el incremento 4, GetStatistics() devuelve el resumen global por valor. Las instantáneas
añaden medias temporales, máximos y duraciones; ver STATISTICS.md para unidades, muestras y validez.

Los nodos incluyen contenido, estados, recibidas/enviadas e IDs actual/últimos. En procesadores se
separan BusyTime y BlockedTime: el servicio deja de sumar al terminar, aunque la entidad siga dentro.
Utilización = servicio / Now, incluyendo inactividad desde t=0. Las salidas calculan medias
incrementales de tiempo en colas y permanencia de entidades completadas, sin sumas desbordables.
Esperar en una fuente o en una máquina bloqueada forma parte de la permanencia, no del tiempo en colas.

ProductionLineSnapshot añade SourceHeldCount. En líneas finitas, hay que incluirlo al verificar el
balance; WaitingCount sigue siendo solo la cola. Con la cola ilimitada anterior es cero y las APIs,
cuentas de eventos y resultados de referencia se mantienen.

## Ejemplo, pruebas y rendimiento

`./scripts/Run-Example.ps1 -Scenario network` muestra dos colas de capacidad uno, dos máquinas
de 2/4 segundos y doce entidades. Imprime un estado congestionado y otro final con balance completo.
El ejemplo predeterminado de cuatro salidas sigue disponible sin parámetros.

Las pruebas cubren capacidad por evento, pausa/reanudación de fuentes, FIFO/prioridad estable,
equidad de alimentadores, cuatro rutas, elección ponderada retenida tras reordenar prioridades,
bloqueo y desbloqueo directo/por cola, tiempos exactos, cancelación, independencia, modelos inválidos,
fallos aritméticos con conservación, ciclos instantáneos y estancamiento.

L1 se repite sobre el adaptador y BL1 añade contrapresión: un millón de entidades, fuente con intervalo
cero, cola de capacidad uno y servicio 0,5. En BL1 existen como máximo tres entidades activas:
fuente/cola/máquina. Ambos deben terminar con un millón de salidas y dos millones de eventos. Se
verifican también medias: BL1 espera en colas = 0,5 − 0,5/N; permanencia = 1,5 − 1,5/N para N≥2.
Los JSON guardan configuración, equipo y hashes; son mediciones del motor, no del futuro editor.
