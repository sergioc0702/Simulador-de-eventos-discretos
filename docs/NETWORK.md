# Incremento 3: capacidades, bloqueo y rutas

## Arquitectura

NetworkDefinition contiene una copia inmutable de los nodos y RoutingDefinition una copia de
sus rutas. Los registros de definición no contienen estado de ejecución. NetworkRun compila los
IDs a referencias una sola vez, crea estados privados por nodo y utiliza el calendario existente.
ProductionLineRun es ahora un adaptador de cuatro nodos: no se mantienen dos motores de producción.
Las 40 pruebas anteriores se conservan sin cambiar sus resultados esperados.

Model conserva definiciones/validación; Engine/Flow separa fuente, cola, procesador, salida y
selección de destinos. NetworkRun coordina transferencias, contadores y corridas. No hay dependencias
nuevas, archivos en el motor, interfaz gráfica, plugins ni estado global mutable.

## Elementos y capacidad

- Fuente: una entidad retenida como máximo. Cuando está bloqueada no agenda nuevas llegadas.
  Tras liberar la entidad, agenda la siguiente en tiempo de liberación + intervalo. Esta es una
  fuente con contrapresión, no llegadas externas ilimitadas ni un modelo de rechazo.
- Cola: capacidad positiva o null para ilimitada. La capacidad cuenta solo entidades esperando,
  no la entidad que ya está en la máquina. Capacidad cero se rechaza; no hay rendezvous en esta etapa.
- Procesador: una entidad, sin buffer interno. Al terminar servicio conserva la entidad si el
  destino está lleno. No procesa otra hasta transferirla.
- Salida: acepta inmediatamente y acumula resultados; no conserva las entidades completadas.

La cola admite FIFO o prioridad no preventiva. Menor número significa mayor prioridad; empates
se resuelven por orden de entrada a esa cola. La prioridad se configura por fuente y viaja con
la entidad. Una llegada prioritaria no interrumpe trabajo en servicio ni evita al ocupante de una
máquina bloqueada. No se ha implementado todavía prioridad por atributos o expresiones.

Al transferir se quita la entidad del origen y se registra en el receptor antes de agendar nuevas
acciones. Los errores de programación de tiempos conservan la ubicación de diagnóstico. La corrida
se marca fallida y no se reanuda. El balance observable tras cada evento es:

`creadas = salidas + retenidas en fuentes + esperando en colas + en máquinas`

Las máquinas bloqueadas siguen contando como contenido. No hay descartes automáticos para cumplir
un límite de memoria. La capacidad ilimitada es una elección explícita que puede consumir RAM.

## Reglas de enrutamiento

| Regla | Elección | Si no hay capacidad |
|---|---|---|
| Fixed | Un único destino | Retiene la entidad. |
| RoundRobin | Alterna entre destinos disponibles; avanza al confirmar transferencia | Espera si todos están llenos. |
| ShortestQueue | Cola disponible con menos entidades esperando; empate por orden de rutas | Espera si todas están llenas. |
| Weighted | Sorteo por pesos relativos al entrar la entidad al nodo | Espera por el destino elegido, sin volver a sortear. |

Weighted admite pesos finitos no negativos y total positivo finito. Pesos 25/75 representan
25 %/75 %; no se exige sumar 100. Peso cero nunca se selecciona. Se conserva la elección en
la entidad mientras espera, incluso si otra entidad cambia la cabeza de una cola prioritaria.
Esto evita sesgar las probabilidades hacia destinos más libres a base de volver a sortear.

Cada nodo ponderado tiene su propio Random con semilla `unchecked(seed * 397 ^ nodeIndex)`.
La repetición exige misma definición ordenada, semilla y versión de runtime/motor. Reordenar nodos
o rutas puede cambiar los resultados. No se promete identidad entre versiones de System.Random.
Las otras tres políticas no utilizan aleatoriedad.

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
