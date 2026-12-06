# Medidas propias, parámetros generales, optimizador e hitos — diseño

> Implementado por Claude en esta misma rama. El usuario pidió hacer los tres bloques de una vez tras
> revisar el manual de FlexSim 2027 (experimentador, medidas de resultado, parámetros, *Milestone
> Collector*, *Tracked Variables*).

## Para qué

Hoy el simulador mide cuatro indicadores fijos por planta y unos pocos por elemento, los parámetros
solo controlan tres propiedades y los experimentos barren un parámetro a la vez. Para decidir cosas
reales («¿cuántos operarios y qué tamaño de cola minimizan el costo?») el usuario necesita:

1. decir qué número le importa (una **medida propia**);
2. poder variar casi cualquier número del modelo (**parámetros generales**);
3. probar combinaciones y que el programa **busque la mejor**, diciendo con honestidad estadística
   qué alternativas no se distinguen de ella;
4. medir **tiempos entre dos puntos** del recorrido y ver **cómo evoluciona** una medida en el tiempo.

## Bloque 1 — Parámetros generales

- **Valores libres.** Un parámetro puede no estar atado a ningún elemento: tiene nombre y valor y
  vive en la red como *valor global*. Cualquier expresión lo lee con `parametro.nombre` (rutas, tiempo
  de proceso, disparadores y medidas). Su valor no cambia durante la corrida.
- **Más destinos.** Además de operarios, velocidad de cinta y tiempo constante de máquina:
  capacidad de cola (si la cola tiene límite), puestos de máquina (sin lotes, ensamblaje ni
  separación), cantidad de vehículos e intervalo medio de llegada (constante o exponencial).
- Un elemento puede exponer varias propiedades, una vez cada una.
- Borrar o renombrar un valor libre que usa una expresión no se permite: el mensaje dice dónde se usa.

## Bloque 2 — Medidas propias y optimizador

### Medidas propias

- Lista del proyecto (máx. 20): nombre, expresión y objetivo (*maximizar*, *minimizar* o ninguno).
- Se evalúan en cada réplica sobre **lo medido después del calentamiento**, con el mismo lenguaje:
  - nombres sueltos = indicadores de la planta: `salidas_hora`, `terminadas`, `en_sistema`,
    `espera_media`, `permanencia_media`;
  - `tiempo` = segundos medidos;
  - `salidas(x)` = piezas que envió `x` en lo medido (las recibidas, si es una salida);
  - `contenido(x)` = contenido medio; `utilizacion(x)` = fracción ocupada (0 a 1);
  - `hito(nombre)` = duración media del hito;
  - `x.etiqueta` = valor de la etiqueta al final; `parametro.nombre` = valor del parámetro;
  - `min`, `max`, `abs`, `redondear`, `si`, operadores y comparaciones.
- No se permiten `pieza.…`, `esta.…` ni funciones aleatorias.
- Si en una réplica no se puede calcular (división entre cero, sin piezas terminadas), esa réplica no
  cuenta para la media, como pasa hoy con las medidas que no existen.
- `utilizacion` y `hito` solo valen en medidas; en las expresiones de elementos dan un error claro.
- Resultados: media ± IC 95 % en Analizar, en Escenarios (con su dirección de mejora), en el CSV y en
  el informe HTML. Cada medida tiene además su **serie** en 200 intervalos (la medida evaluada en cada
  intervalo): así se cubren las «variables seguidas».

### Barrido combinado

- El barrido admite hasta 3 parámetros; genera todas las combinaciones, como máximo 20 variantes
  (nombre `a = 1; b = 2`). Una sola acción de deshacer.

### Optimizador

- Objetivo: una medida con dirección (las de planta o una propia con objetivo).
- Variables: 1 a 3 parámetros con *desde*, *hasta* y *paso* (rejilla discreta).
- Presupuesto: máximo de combinaciones a probar (1 a 100, por omisión 30).
- Si la rejilla cabe en el presupuesto, se prueban todas. Si no, **búsqueda por patrones**: se parte
  del punto de la rejilla más cercano a los valores actuales; se prueban los vecinos (±1 paso en cada
  parámetro, en orden fijo) y se avanza al mejor mientras mejore; termina en un óptimo local o al
  agotar el presupuesto. Nunca se prueba dos veces la misma combinación.
- Cada combinación usa las réplicas y semillas del proyecto (números aleatorios comunes): las
  comparaciones son pareadas.
- **Selección con honestidad estadística.** Se compara el mejor con cada otra combinación con
  intervalos pareados corregidos por Bonferroni (95 % conjunto). Las que no son claramente peores
  forman el grupo «no se distinguen del mejor». Con una réplica no hay intervalos y se dice.
- El resultado se muestra en el panel (tabla de combinaciones probadas) y el mejor y su grupo (máx. 5)
  se registran en Escenarios.
- Reproducible: mismo modelo, semilla y presupuesto → mismas combinaciones y mismo resultado.
- Cancelable; lo probado hasta ese momento se conserva.

## Bloque 3 — Hitos

- Lista de la red (máx. 20): nombre, elemento *desde* y elemento *hasta*.
- La pieza marca la hora al **entrar** al elemento *desde* (al crearse, si es una entrada) y el hito se
  cumple al **entrar** al elemento *hasta*; después la marca se borra. Si vuelve a entrar al *desde*,
  la marca se renueva. Las piezas que nacen al ensamblar o separar heredan la marca de su origen.
- Resultados por réplica: hitos cumplidos y duración media (solo los cumplidos después del
  calentamiento); en Analizar, Escenarios (menos es mejor), CSV, informe y medidas (`hito(nombre)`).
- Coste: solo los elementos que participan en un hito pasan por la ruta de lógica propia; un modelo
  sin hitos no cambia.

## Archivos

Formato **v10**: `globals` y `milestones` en el proyecto (la red), `measures` en el proyecto y los
nuevos campos de parámetro (`queueCapacity`, `machineCapacity`, `transporterCount`, `arrivalMean`,
`value`). Los proyectos que no usan nada de esto se guardan en su versión de antes.

## Fuera de alcance

- Optimizar parámetros continuos sin rejilla, varios objetivos o restricciones.
- Ejecutar combinaciones en paralelo (las réplicas ya usan todos los núcleos).
- Variables seguidas sobre una pieza, histogramas y Gantt.
- Corrección por comparaciones múltiples en la pestaña Escenarios (solo en el optimizador).

## No debe pasar

- Resultados que dependan del número de núcleos o del orden.
- Que un modelo sin hitos ni medidas sea más lento: la línea L1 no cae más de un 3 %.
- Que un archivo antiguo deje de abrirse o cambie su resultado.
