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

ProductionLineSnapshot (hoy utilidad de pruebas en tests/Shared) añade MeanWaitingCount, MaxWaitingCount, MeanWorkInProcess, MaxWorkInProcess,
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

## Réplicas y calentamiento

`RunSettings.WarmUp` y `RunSettings.Replications` (incremento 15) se resuelven en la capa de
aplicación sin tocar el motor. Cada réplica k usa la semilla `Seed + k − 1`, corre hasta el fin del
calentamiento, guarda su instantánea, sigue hasta el horizonte y resta: las sumas de tiempo y los
conteos se restan; las medias temporales, como diferencia de integrales m·t; las medias por entidad,
como (m₂·n₂ − m₁·n₁)/(n₂ − n₁), es decir, de las entidades que salieron en el periodo medido. El
calentamiento no vacía la planta: lo que estaba en proceso sigue y su parte posterior cuenta. Los
máximos no se pueden restar y no se informan en este modo.

`ExperimentResult.Summary` da para cada medida la media de las réplicas en que existe y el semiancho
t₀,₉₇₅(n − 1)·s/√n (tabla de Student hasta 30 grados de libertad, Cornish-Fisher después). Las
réplicas corren en paralelo y los resultados no dependen del orden. Con una réplica y sin
calentamiento la corrida es la de siempre. La interfaz muestra el semiancho con dos cifras
significativas y la media redondeada al mismo decimal (un semiancho que es solo ruido de redondeo,
menor que 1e-12 de la media, se muestra como 0).

## Series, exportación y escenarios

`SeriesRecorder` (incremento 28) parte cada corrida en 200 intervalos iguales de 0 al horizonte
(límites k·H/200, el último exactamente H) y mide cada uno con `WindowStatistics.Between` entre las
instantáneas de sus extremos: «En el sistema» y contenido medio como medias ponderadas por tiempo,
salidas por hora y utilización de máquinas, operarios y transportadores. El reloj se detiene en cada
límite con `RunUntil`, sin agregar eventos: medir no cambia ningún resultado y la media de los 200
valores es la del periodo completo. La memoria es fija, 200 valores por medida y réplica.

Con réplicas la serie es la media por intervalo de las réplicas terminadas (el método de Welch para ver
dónde termina el transitorio). Se suman en orden de réplica, de modo que el resultado no depende de
cuáles terminan antes; solo esperan en memoria las que terminan fuera de orden. `RunSession.Series`
da la réplica 1 hasta el último límite pasado: pausar, avanzar por eventos o parar en un tiempo dejan
la misma serie que una corrida seguida.

`ResultsCsv` escribe las tablas con el separador de lista y la marca decimal de la cultura (`;` y coma
en español), 15 cifras significativas sin separador de miles, media y semiancho en columnas separadas
y porcentajes en %; lo que no existe queda vacío y un infinito se escribe «fuera de rango».
`ScenarioComparison` compara escenarios medida por medida. Con las mismas semillas y réplicas la
diferencia es pareada: media y semiancho de las diferencias réplica a réplica, donde los números
aleatorios comunes quitan buena parte del ruido. Si no, intervalo de Welch con los grados de libertad
de Welch–Satterthwaite redondeados hacia abajo. Una diferencia es clara cuando su intervalo no contiene
el 0; con una réplica no hay intervalo y ninguna lo es.

## Evidencia

- Cola 0 en [0,2), 4 en [2,5), 2 en [5,10): media 2,2, máximo 4, vacía 2 s, llena 3 s,
  bloqueada 8 s. WIP global medio 4,2, máximo 6 y producción 0,2 entidades/s.
- Salidas con distintos conteos: agregación por entidad y no media simple de sus promedios.
- Máquina: servicio 5 s + bloqueo 26 s + libre 21 s = observación de 52 s.
- Ocupación de 1 s observada hasta 1e17 conserva media 1e-17; una carga breve de mil entidades
  conserva aproximadamente 5e-323 al observar hasta 1e308.
- Tiempos grandes finitos, t=0, lecturas repetidas, cancelación, estancamiento y fallos con banderas.
- Series, llegadas a 0, 10, 20 y 30 s con máquina de 4 s y horizonte 40 s: utilización 1 en [0; 0,2) y
  0 en [4; 4,2); la salida de los 4 s da 18.000 por hora en su intervalo. La media de los intervalos
  coincide con la del periodo hasta 9 decimales.
- Diferencias pareadas [1, 1, 2]: 1,33 ± 1,43, no clara. Las mismas muestras con otras semillas: Welch,
  3,8 grados de libertad tomados como 3, semiancho 3,182·√(31/9).

Los benchmarks L1/BL1 verifican WIP, contenido de colas, tasas, máximos e inactividad. Se guardan
nuevos JSON sin sustituir la historia. Todavía no hay series gráficas, percentiles, varianzas,
intervalos de confianza, exportación o calentamiento.

Ejemplos: `./scripts/Run-Example.ps1` y `./scripts/Run-Example.ps1 -Scenario network`.
Verificación: `./scripts/Verify.ps1`. Medición: `./scripts/Measure.ps1 -Scenario line` o `-Scenario bounded`.
