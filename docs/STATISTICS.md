# Incremento 4: estadísticas por eventos

## Ventana y resultados

La observación empieza en t=0 y termina en el reloj actual. No hay muestreo periódico, historial,
reinicio ni calentamiento en esta etapa. Consultar resultados no modifica acumuladores; dividir
RunUntil en varios horizontes o cancelar/reanudar no cambia las estadísticas finales.

| Resultado por nodo | Definición |
|---|---|
| MeanContent | Contenido medio ponderado por tiempo. Incluye entidades pendientes. |
| MaxContent | Mayor contenido observado, incluidos pasos instantáneos de duración cero. |
| EmptyTime | Tiempo con contenido cero, incluido el tramo hasta Now sin nuevos eventos. |
| FullTime | Tiempo al límite de una cola finita; cero para otros nodos o colas ilimitadas. |
| BlockedTime | Tiempo reteniendo entidades sin poder transferir; fuentes, colas y máquinas. |
| BusyTime | Servicio del procesador, incluido el servicio parcial actual. |
| IdleTime | Tiempo libre del procesador; cero para otros tipos de nodo. |
| MeanWaitingTime de cola | Espera local de quienes ya salieron de esa cola; muestras = DepartedCount. |
| MeanWaitingTime de salida | Tiempo en todas las colas de quienes llegaron a esa salida. |

En un procesador válido, servicio + bloqueo + inactividad = Now, salvo redondeo. EmptyTime coincide
con IdleTime y su contenido medio incluye tanto servicio como bloqueo. La utilización sigue siendo
BusyTime / Now: bloquearse después de terminar no añade servicio. EmptyTime en una salida es toda
la observación porque retira entidades inmediatamente; no es una medida de productividad.

## Resumen global e interfaces

NetworkRun.GetStatistics() devuelve NetworkStatistics por valor sin construir una lista de nodos.
NetworkSnapshot incluye el resumen en Statistics y añade IsFaulted. Consultar un nodo sigue siendo
O(1); una instantánea global es O(nodos). Nuevos campos:

- ObservationTime: Now, segundos.
- WorkInProcess: creadas menos completadas, incluyendo fuentes retenidas y máquinas bloqueadas.
- MaxWorkInProcess: máximo global; no se suman máximos de nodos ocurridos en instantes diferentes.
- MeanWorkInProcess: contenido global medio ponderado por tiempo. Coincide, salvo redondeo, con la
  suma de MeanContent de los nodos.
- Throughput: completadas / Now, entidades por segundo.
- MeanCompletedWaitingTime: espera en colas de completadas en cualquier salida.
- MeanCompletedTimeInSystem: permanencia creación→salida de completadas en cualquier salida.
- IsValid y ThroughputOverflowed: validez del resumen y desbordamiento representacional de la tasa.

Las medias globales se actualizan por entidad completada, no promediando medias de las salidas.
Esperar en fuente o máquina bloqueada se incluye en permanencia, pero no en espera en colas.
Las medias de completadas excluyen trabajos pendientes; los promedios temporales sí los incluyen.
No se fuerza la ley de Little usando solo completadas en una ventana truncada con trabajos vivos.

ProductionLineSnapshot añade MeanWaitingCount, MaxWaitingCount, MeanWorkInProcess, MaxWorkInProcess,
Throughput, IdleTime, QueueEmptyTime, QueueFullTime, SourceBlockedTime, StatisticsAreValid y
ThroughputOverflowed. Los resultados proceden del mismo núcleo. Se conservan campos anteriores.

## Precisión y validez

En t=0, medias temporales, tasas y utilización se definen como cero. Conteos y máximos sí registran
transferencias instantáneas: MaxContent=1 con MeanContent=0 puede significar un paso sin espera.

TimeWeightedCount conserva nivel, máximo, último instante y media acumulada. Combina términos
histórico y actual no negativos para no borrar ocupaciones breves tras horizontes vacíos grandes.
Multiplica antes de dividir si el producto es normal; en otro caso normaliza la duración antes
de multiplicar. Así se evita desbordar áreas y se preservan aportes subnormales representables.
Se mantiene la precisión finita de double; no se promete aritmética exacta.

StateDuration acumula intervalos terminados y conserva el inicio/estado actual. Una lectura incluye
la cola temporal sin cerrar ni duplicar intervalos. Las medias por entidad son incrementales y no
necesitan sumar todas las duraciones. La memoria estadística es O(nodos), sin objetos por evento.

Una salida instantánea observada hasta double.Epsilon produce una tasa fuera del rango de double:
ThroughputOverflowed=true e IsValid=false. Se conserva Infinity para no inventar un límite. Consultar
esa tasa no falla la corrida; los conteos siguen disponibles. La futura interfaz/exportación deberá
mostrar fuera de rango y respetar la bandera, sin serializar Infinity como un número JSON normal.

IsValid también es false ante fallo del motor; los valores solo sirven para diagnóstico. En el
adaptador se llama StatisticsAreValid. Un estancamiento puede tener estadísticas válidas: IsStalled
informa del bloqueo sin eventos futuros. Validez no significa que todas las entidades terminaron.

## Evidencia

- Cola 0 en [0,2), 4 en [2,5), 2 en [5,10): media 2,2, máximo 4, vacía 2 s, llena 3 s,
  bloqueada 8 s. WIP global medio 4,2, máximo 6 y producción 0,2 entidades/s.
- Salidas con distintos conteos: agregación por entidad y no media simple de sus promedios.
- Máquina: servicio 5 s + bloqueo 26 s + libre 21 s = observación de 52 s.
- Ocupación de 1 s observada hasta 1e17 conserva media 1e-17; una carga breve de mil entidades
  conserva aproximadamente 5e-323 al observar hasta 1e308.
- Tiempos grandes finitos, t=0, lecturas repetidas, cancelación, estancamiento y fallos con banderas.

Los benchmarks L1/BL1 verifican WIP, contenido de colas, tasas, máximos e inactividad. Se guardan
nuevos JSON sin sustituir la historia. Todavía no hay series gráficas, percentiles, varianzas,
intervalos de confianza, exportación o calentamiento.

Ejemplos: `./scripts/Run-Example.ps1` y `./scripts/Run-Example.ps1 -Scenario network`.
Verificación: `./scripts/Verify.ps1`. Medición: `./scripts/Measure.ps1 -Scenario line` o `-Scenario bounded`.
