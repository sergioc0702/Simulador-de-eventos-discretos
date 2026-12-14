# Estadísticas por eventos y comparación de escenarios

[Documentación](README.md) · [Inicio](../README.md)

<details>
<summary>Contenido</summary>

- [Indicadores sobre la planta](#indicadores-sobre-la-planta)
- [Ventana y resultados](#ventana-y-resultados)
- [Resumen global e interfaces](#resumen-global-e-interfaces)
- [Precisión y validez](#precisión-y-validez)
- [Réplicas y calentamiento](#réplicas-y-calentamiento)
- [Series, exportación y escenarios](#series-exportación-y-escenarios)
- [Gráficas de la corrida observada](#gráficas-de-la-corrida-observada)
- [Medidas propias, hitos y optimizador](#medidas-propias-hitos-y-optimizador)
- [Validación con teoría de colas](#validación-con-teoría-de-colas)
- [Distribuciones: sorteo y verificación](#distribuciones-sorteo-y-verificación)
- [Ajuste de distribuciones a datos](#ajuste-de-distribuciones-a-datos)
- [Evidencia](#evidencia)

</details>

## Indicadores sobre la planta

La planta muestra la primera réplica. Los resultados agregados de varias réplicas pueden diferir. La ventana acumulada empieza al terminar el calentamiento. Para convertir el conteo a una tasa por hora se multiplica por 3600 y se divide entre los segundos medidos. Una pieza en 30 segundos equivale a 120 por hora. Una ventana de duración cero no tiene tasa.

- **Acumulada** usa todas las transferencias de la ventana. Una salida cuenta las piezas que recibe. Un contenedor recibido cuenta una vez aunque el total global incluya sus componentes.
- **Último intervalo completo** usa el último de los 200 intervalos del horizonte que ya terminó y comenzó después del calentamiento o justo en su límite. Se expresa por hora para facilitar la comparación. Puede valer cero aunque la tasa acumulada sea positiva.
- **Hora de calendario** aparece en salidas de proyectos con calendario al pausar o terminar. Cuenta recepciones durante la última hora civil completa, con inicio incluido y fin excluido, si queda dentro de la medición y el registro de recorridos cubre ese periodo.
- El contenido y las solicitudes actuales describen el instante observado. El máximo de cola abarca toda la corrida. La media de espera se calcula solo sobre las piezas que salieron de la cola durante la medición.
- Los colores de las máquinas siguen la leyenda de Estados. En marcha se usan contadores normalizados. Al detenerse, para un único puesto con registro completo, se utiliza la duración observada de cada estado. Los puestos paralelos conservan la composición agregada.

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
aleatorios comunes quitan buena parte del ruido. Si hay semillas comunes sin pareo completo, se conserva la diferencia de medias de todas las observaciones válidas sin inferir un intervalo. Con semillas disjuntas se usa el intervalo de Welch con los grados de libertad
de Welch–Satterthwaite redondeados hacia abajo. Una diferencia es clara cuando su intervalo no contiene
el 0; con una réplica no hay intervalo y ninguna lo es.

## Gráficas de la corrida observada

Las gráficas de curso usan el registro de la primera réplica. El motor guarda tiempos de
evento y toma una copia al pausar o llegar al horizonte. Las réplicas de los experimentos,
barridos y optimización usan sus acumuladores habituales.

| Gráfica | Datos y período |
|---|---|
| Estados (Gantt) | Una fila por máquina con sus estados desde t = 0. El tramo usa la misma precedencia que la baliza y elige un estado visible a la vez. |
| Recorrido | Entradas y salidas de la pieza por número, incluida su estancia en un transportador. Si la pieza sigue en un elemento, la salida queda abierta. |
| Histogramas | Permanencia (hora de salida menos creación) o espera acumulada en colas de las piezas que terminan desde el calentamiento. Puede filtrarse por tipo. |
| Salida por hora y tipo | Piezas terminadas dentro del período medido, apiladas por tipo. Los intervalos se anclan en t = 0. Son de 3600 s, o de un veinteavo del horizonte si este es menor de dos horas. Al pausar o recortar, la tabla llega hasta el último instante observado. |
| Flujo | Entregas acumuladas desde t = 0 por conexión. Un traslado con transportador se cuenta al llegar al destino. Se conservan los enlaces de retorno de los ciclos. |
| Distancia | Metros ya recorridos y viajes de los grupos de transportadores y operarios que caminan, acumulados desde t = 0. Los operarios cuentan el viaje al llegar, incluida la vuelta a la base. |
| Costos | Importes dentro del período medido, a partir de la diferencia de los contadores acumulados. En un experimento el total y el costo por pieza se calculan por réplica antes de obtener la media y el IC 95 %. |

El Gantt muestra una actividad de toda la máquina en cada instante. Para una sola réplica observada,
la barra de fin de corrida toma los mismos tramos en las máquinas de un puesto y recorta el
calentamiento. Así el trabajo que termina fuera de turno cuenta una sola vez. En experimentos,
máquinas de varios puestos o registros recortados, la barra usa los contadores acumulados y ajusta
sus proporciones si suman más del 100 %. En una máquina de varios puestos, unos pueden procesar y
otros quedar bloqueados a la vez. La tabla del Gantt da segundos
exactos por actividad y máquina. Los tramos cuya anchura es menor que un píxel pueden compartir
color en el dibujo. Al pasar el ratón se consulta el tramo original.

El histograma usa el ancho de Freedman–Diaconis y entre 5 y 40 barras. Si el rango intercuartil
es cero, usa Sturges. Si todos los tiempos son iguales, usa una sola barra. Los percentiles P50,
P90 y P95 se interpolan linealmente (tipo 7). Las horas vacías de horizontes de más de 10 000
intervalos quedan sin fila, y las barras se conservan en su posición temporal.

El registro se corta por separado al superar 500 000 tramos, 1 000 000 pasos o 1 000 000
terminadas. Cada gráfica afectada informa el instante de recorte. El flujo agrega contadores
por conexión, de modo que su espacio depende de la red.

En costos, una máquina puede cobrar por tiempo efectivo de proceso, tiempo libre o piezas
de entrada procesadas; se cobran al concluir el trabajo, aun si quedan bloqueadas. Las colas
y almacenes cobran por la integral del contenido. Los grupos cobran las horas ocupadas y
libres sumadas por operario o vehículo. El costo por pieza terminada divide el total por las
salidas del período medido. Cuando no salen piezas, la cifra se muestra como «—».

## Medidas propias, hitos y optimizador

Un **hito** guarda en la pieza la hora en que entró a su elemento *desde* (más 1, para que 0 signifique
«sin marca») en una ranura oculta después de los atributos. Al entrar al elemento *hasta* suma la
duración y borra la marca: primero se cierran los hitos que terminan ahí, luego se marcan los que
empiezan y después corren las acciones «al entrar». Solo los elementos que participan en un hito pasan
por la ruta de lógica propia: un modelo sin hitos no cambia de camino ni de resultados. En una ventana,
los hitos cumplidos y su duración media salen de restar las instantáneas de los extremos; sin hitos
cumplidos la media no existe (NaN).

Una **medida propia** se enlaza una vez por corrida y se evalúa con la ventana medida y la instantánea
final de cada réplica. Si da un valor no finito o falla (división entre cero), esa réplica queda fuera
de su media, como las medidas que no existen. Su serie evalúa la misma expresión en cada uno de los 200
intervalos, y la serie media promedia solo los valores finitos de cada intervalo.

El **optimizador** prueba combinaciones de una rejilla con los números aleatorios comunes del
proyecto. Con m combinaciones además de la mejor, compara la mejor con cada una mediante la diferencia
pareada réplica a réplica y un intervalo de nivel 1 − 0,05/(2m) (Bonferroni: 95 % conjunto). El
cuantil de Student sale de bisección sobre la distribución, construida con la beta incompleta
regularizada (fracción continua de Lentz) y el logaritmo de gamma de Lanczos; coincide con la tabla
de 97,5 % hasta 3 decimales en 1 a 60 grados de libertad. Una combinación es **peor** si el intervalo
de su diferencia queda entero del lado malo; si contiene el 0, **no se distingue** de la mejor.

## Validación con teoría de colas

`QueueingTheoryTests` compara el simulador con modelos cuyas medias de régimen tienen fórmula exacta.
Cada caso corre 20 réplicas de 400 000 s, descarta los primeros 40 000 s y usa la semilla 42 del
proyecto. Una comparación pasa si la fórmula queda dentro de la media ± t·s/√n al nivel de Bonferroni
para las 37 comparaciones juntas (95 % conjunto). También exige que el semiancho del 95 % sea menor
que el 5 % del valor teórico, para que un intervalo ancho no apruebe por sí solo. Las cifras salen en
la salida de la prueba:

```powershell
dotnet test tests/Simulador.Application.Tests -c Release --filter "FullyQualifiedName~QueueingTheoryTests" --logger "console;verbosity=detailed"
```

Resultados (L y Lq en piezas, W y Wq en segundos, intervalos del 95 %):

| Caso | Medida | Teoría | Simulado | Desvío |
|---|---|---:|---:|---:|
| M/M/1, ρ = 0,8 (llegadas exp. 10 s, proceso exp. 8 s) | L | 4 | 3,912 ± 0,086 | −2,2 % |
| | Lq | 3,2 | 3,115 ± 0,084 | −2,6 % |
| | W | 40 | 39,19 ± 0,81 | −2,0 % |
| | Wq | 32 | 31,21 ± 0,80 | −2,5 % |
| | Utilización | 0,8 | 0,7965 ± 0,0027 | −0,4 % |
| | Salidas por hora | 360 | 359,2 ± 0,9 | −0,2 % |
| M/M/3, Erlang C (exp. 4 s; 3 puestos, exp. 10 s) | L | 6,011 | 5,914 ± 0,079 | −1,6 % |
| | Lq | 3,511 | 3,419 ± 0,076 | −2,6 % |
| | W | 24,04 | 23,68 ± 0,30 | −1,5 % |
| | Wq | 14,04 | 13,69 ± 0,30 | −2,6 % |
| | Utilización | 0,8333 | 0,8318 ± 0,0018 | −0,2 % |
| | En proceso | 2,5 | 2,496 ± 0,005 | −0,2 % |
| M/D/1, Pollaczek–Khinchine (proceso constante de 8 s) | L | 2,4 | 2,389 ± 0,035 | −0,5 % |
| | Lq | 1,6 | 1,590 ± 0,033 | −0,6 % |
| | W | 24 | 23,93 ± 0,31 | −0,3 % |
| | Wq | 16 | 15,93 ± 0,31 | −0,4 % |
| M/G/1, Pollaczek–Khinchine (proceso uniforme de 4 a 12 s) | L | 2,533 | 2,508 ± 0,036 | −1,0 % |
| | Lq | 1,733 | 1,711 ± 0,035 | −1,3 % |
| | W | 25,33 | 25,13 ± 0,32 | −0,8 % |
| | Wq | 17,33 | 17,14 ± 0,32 | −1,1 % |
| Dos máquinas en serie, Jackson (exp. 6 s y 8 s) | L | 5,5 | 5,441 ± 0,108 | −1,1 % |
| | W | 55 | 54,53 ± 1,01 | −0,9 % |
| | Wq total | 41 | 40,52 ± 0,99 | −1,2 % |
| | Lq cola 1 | 0,9 | 0,890 ± 0,013 | −1,1 % |
| | Lq cola 2 | 3,2 | 3,153 ± 0,098 | −1,5 % |
| | Utilización 1 · 2 | 0,6 · 0,8 | 0,5983 · 0,7996 | −0,3 % · −0,1 % |
| Lazo de retrabajo, Jackson (exp. 6 s; 20 % vuelve a la cola) | L | 3 | 2,938 ± 0,047 | −2,1 % |
| | Lq | 2,25 | 2,191 ± 0,046 | −2,6 % |
| | Permanencia (L/λ0) | 30 | 29,44 ± 0,42 | −1,9 % |
| | Espera total (Lq/λ0) | 22,5 | 21,96 ± 0,42 | −2,4 % |
| | Utilización | 0,75 | 0,7463 ± 0,0026 | −0,5 % |
| | Salidas por hora | 360 | 359,2 ± 0,9 | −0,2 % |
| Dos prioridades sin interrupción, Cobham (mitad y mitad, exp. 8 s) | Wq tipo 1 | 10,67 | 10,54 ± 0,10 | −1,2 % |
| | Wq tipo 2 | 53,33 | 51,78 ± 1,56 | −2,9 % |
| | W tipo 1 | 18,67 | 18,51 ± 0,11 | −0,8 % |
| | W tipo 2 | 61,33 | 59,77 ± 1,57 | −2,5 % |

Las 37 comparaciones pasan. La mayor queda a 2,99 errores estándar (utilización del lazo de
retrabajo), por debajo del límite de 3,75 que fija el nivel conjunto (t de Student con 19 grados de libertad).

Todas las cifras quedan un poco por debajo de la teoría, y se investigó por qué. No es un sesgo del
motor: los siete casos comparten la semilla y, por tanto, las mismas llegadas y tiempos sorteados
(números aleatorios comunes). Con la semilla 42 esos sorteos resultaron algo más livianos que el
promedio: 0,2 % menos llegadas y 0,2 % menos tiempo de proceso. En una cola al 80 % de ocupación eso se
amplifica unas cinco veces. Con otras cinco semillas (1000 a 5000), el M/M/1 quedó a −0,7, −0,2,
+0,8, +1,2 y +2,3 errores estándar en L, a ambos lados. El sorteo exponencial es −media·ln(1 − U) con
U de 53 bits de xoshiro256**.

Esta validación cubre la llegada exponencial, el proceso exponencial, constante y uniforme, varios
puestos, colas en serie, rutas por peso con lazo, tipos por peso y la cola por prioridad. Las fórmulas
dan medias de régimen; con 40 000 s de calentamiento, el sesgo por arrancar vacío es despreciable frente
al intervalo. No cubre averías, turnos, operarios ni transporte, que no tienen fórmulas exactas
sencillas.

## Distribuciones: sorteo y verificación

Cada familia sortea con el flujo del elemento y propósito que ya tenía el campo: cambiar la familia de
una máquina no cambia los sorteos de otra. Una exponencial con ubicación 0 consume y devuelve
exactamente lo mismo que antes, así que los proyectos anteriores repiten sus resultados.

- **Continuas por inversión**, con un uniforme: Weibull y Weibull invertida, log-logística,
  log-Laplace, Pareto, logística, Laplace, Cauchy y valor extremo.
- **A partir de una normal estándar** (Box–Muller): las tres lognormales y Johnson SB y SU.
- **A partir de gammas** (Marsaglia–Tsang, con el ajuste para forma menor que 1): gamma, Erlang,
  Pearson V (escala entre una gamma), Pearson VI (cociente de dos gammas) y beta (dos gammas).
- **Gaussiana inversa**: una normal y un uniforme, con la forma estable de la raíz menor para no
  perder cifras cuando la forma es grande.
- **Discretas exactas**: Poisson, binomial e hipergeométrica por inversión desde la moda, con el
  cociente entre probabilidades vecinas; geométrica por inversión; logarítmica por el método de
  Kemp; binomial negativa como Poisson de media gamma; Bernoulli y uniforme discreta con un uniforme.
  Ninguna aproxima con la normal, así que también sirven con medias grandes.
- **Tiempos**: un valor negativo o no finito se vuelve a sortear. La mediana positiva que exige el
  editor garantiza que al menos la mitad de los sorteos sirva; tras 10 000 intentos la corrida se
  detiene con un mensaje, lo que solo podría pasar con parámetros que el modelo no admite.
- **Tablas continuas**: un uniforme elige el tramo por su peso y la posición dentro de él.

`DistributionFamilyTests` sortea 400 000 valores de cada familia con semilla fija. Compara la media
(dentro de 5 errores estándar) y la varianza (con 3 % a 6 % de margen según la familia) con los valores
de referencia y revisa tres puntos de la función de distribución o de probabilidad. La Cauchy no tiene
media ni varianza: para ella se revisa su función de distribución truncada en cero. Las referencias
salen de fórmulas cerradas calculadas en Python (`Reference/distribution_reference.py`) y se
contrastaron con un muestreo de Monte Carlo independiente. Las pruebas también comprueban los momentos
que muestra el editor, el truncado de la logística en los tiempos, la exponencial con ubicación y las
dos tablas continuas. `CheeseTimeTests` escribe los 19 tiempos del modelo de queso como tiempo de elemento y
como expresión. Con 20 000 sorteos, cada media queda dentro de 5 errores estándar de la teórica.

## Ajuste de distribuciones a datos

`DistributionFit` (Application, sin estado) estima los parámetros de cada familia. En las familias
con un desplazamiento adicional, este se fija en cero. Ordena las familias por AIC = 2k − 2 ln L, las continuas y las discretas por separado,
porque unas usan densidades y otras probabilidades. Ordenar por Anderson–Darling premiaría los
parámetros de más: con datos exponenciales, la gamma y la Weibull, que contienen a la exponencial,
quedarían delante casi siempre. A igual AIC se respeta el orden del catálogo, y las familias sin
estimación van al final.

- **Fórmulas cerradas**: exponencial; lognormal, con la media y la desviación de ln x; gaussiana
  inversa; normal, con la desviación dividida entre n, que es la de máxima verosimilitud; Laplace, con
  la mediana y la desviación absoluta media; log-Laplace, que es la Laplace de ln x; Poisson; geométrica,
  con p = 100/(1 + x̄) %; y uniforme discreta, con el mínimo y el máximo.
- **Una ecuación resuelta por bisección**: gamma, con ln k − ψ(k) = ln x̄ − media de ln x y búsqueda en
  escala logarítmica; Weibull, sobre x / máx para no desbordar; y valor extremo de máximos y de mínimos.
- **Newton en dos variables** con hessiano analítico para la logística. Si un paso no mejora ln L, se
  acorta. Cerca del máximo ya no se compara ln L, porque su redondeo pesa más que la mejora. La
  log-logística es la logística de ln x.
- **Por transformación**: la Pearson V es la gamma de 1/x y la Weibull invertida es la Weibull de 1/x.
- **Parámetros enteros**: la Erlang toma, entre los dos enteros vecinos de la forma de la gamma, el de
  mayor verosimilitud. La binomial negativa busca el número entero de éxitos (hasta 1 000 000) que
  maximiza la verosimilitud de perfil, calculada sobre la tabla de frecuencias. Si la varianza no supera
  la media, no se estima.
- **Uniforme**: se extiende R/(n − 1) más allá del mínimo y del máximo, sin bajar de 0. Con el mínimo y
  el máximo exactos, A² sería infinito.

Los estadísticos se comparan con umbrales orientativos de 1,358 para √n·D y 2,492 para A². Una prueba
formal requiere calibración para la familia y el método de estimación. En las discretas, D compara
las dos funciones escalonadas en cada entero de 0 al máximo y se omite A². Consulta las notas de
NIST sobre [Kolmogórov–Smirnov](https://www.itl.nist.gov/div898/handbook/eda/section3/eda35g.htm) y
[Anderson–Darling](https://www.itl.nist.gov/div898/handbook/eda/section3/eda35e.htm).

A² toma ln F y
ln(1 − F) calculados directamente, para no perder cifras en la cola derecha. Si para algún dato F vale
0 o 1, A² es infinito. Las discretas solo se ajustan si todos los datos
son enteros y el mayor no pasa de 1 000 000. Con ceros quedan fuera las familias que toman el
logaritmo o el inverso de x. La normal se ajusta sin truncar: el editor ya dice qué parte se vuelve a
sortear. «Usar» redondea a 6 cifras significativas; el orden y las pruebas usan los valores exactos.

Funciones nuevas en `SpecialFunctions` (`SpecialFunctionTests`): digamma, comparada con valores
exactos como ψ(1) = −γ y ψ(1/2) = −γ − 2 ln 2; gamma incompleta regularizada P y Q, por serie y
fracción continua; y la cola de la normal.

Verificación (`FitEstimatorTests`, `FitDiscreteTests`, `DistributionFitTests`):

- Las muestras de parámetros conocidos vienen de un generador propio de las pruebas, independiente
  del motor. Cada familia recupera sus parámetros dentro de 4 errores estándar de la información
  observada.
- En la estimación, ln L no sube al mover cada parámetro una millonésima hacia los dos lados: es el
  máximo, no una aproximación.
- Las colas derechas de la función de supervivencia se comparan con referencias de 50 cifras.
- K–S y A² de [0,5; 1; 2] contra la exponencial de media 1 coinciden con el cálculo a mano.
- Con 2 000 datos de cada familia, la que los generó queda primera. La lognormal de forma 0,5 es la
  excepción: la gaussiana inversa, de asimetría casi igual, le gana por menos de 2 puntos.
- Pasar los datos a milisegundos da el mismo orden, A² y K–S, con escalas mil veces mayores.
- Se prueban los casos límite: ceros, datos casi constantes, todos iguales, enteros mayores que un
  millón y una Laplace que no sirve como tiempo.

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
