# Réplicas y calentamiento (Nivel 1, sexta pieza)

## Objetivo

Una sola corrida con azar da un número que depende de la semilla, y el arranque con la planta vacía
sesga las medias. Se añaden varias corridas independientes (réplicas) y un periodo de calentamiento
que no se mide, y los resultados se informan como media ± semiancho del intervalo de confianza del 95 %.

## Modelo

`RunSettings` gana dos propiedades opcionales:

- `WarmUp` (segundos, por defecto 0): finito, ≥ 0 y menor que el horizonte cuando es mayor que cero.
- `Replications` (por defecto 1): entero entre 1 y 1000.

Con 1 réplica y sin calentamiento todo se comporta exactamente como hasta ahora.

## Ejecución

- La réplica k (1, 2, …) usa la semilla `Seed + k − 1`, con desbordamiento circular. La réplica 1 es
  la corrida de siempre. Los flujos se derivan con SplitMix64, así que semillas contiguas dan
  números independientes.
- Cada réplica corre hasta `WarmUp`, guarda su instantánea, sigue hasta el horizonte y resta. Al
  calentamiento no se le borra nada: las piezas en proceso siguen su curso, pero lo medido es solo
  el intervalo [WarmUp, Horizon]. El motor no cambia.
- Las réplicas se ejecutan en paralelo y el resultado no depende del orden ni de los núcleos.
- Detener cancela todas; se conservan las réplicas ya terminadas. Si una falla, el experimento se
  detiene con «Réplica k: mensaje». Si alguna queda estancada se avisa; sus medidas siguen siendo
  válidas hasta el horizonte.

## Medidas por réplica (solo en el periodo medido, de duración L = Horizon − WarmUp)

- Global: salidas, salidas por hora, en el sistema medio (promedio en el tiempo), espera media y
  permanencia media de las entidades que salieron en el periodo.
- Por elemento: transferidas (recibidas para la salida), contenido medio y, en máquinas,
  utilización, fracción en avería y fracción preparando.
- Por tipo: creadas, completadas, consumidas, en el sistema al final, permanencia y espera medias.

Las medias por entidad se obtienen de las acumuladas: (m₂·n₂ − m₁·n₁)/(n₂ − n₁); las temporales,
de las integrales m·t. Sin salidas en el periodo, la media no existe («—»). El máximo de contenido
no se puede restar y no se informa en este modo.

## Resumen

Para cada medida: media de las réplicas en que existe, y semiancho t₀,₉₇₅(n − 1)·s/√n (cuantil de
Student: tabla exacta hasta 30 grados de libertad y desarrollo de Cornish-Fisher después). Con una
sola réplica no hay intervalo.

## Formato de proyecto

`run.warmUp` y `run.replications`, opcionales en la versión 4 (se omiten con sus valores por
defecto); las versiones 1–3 los rechazan.

## Editor

Pestaña Proyecto: «Calentamiento (s)» y «Réplicas». Con más de una réplica o con calentamiento, las
tarjetas y las tablas muestran «media ± semiancho» del periodo medido, una nota explica qué es, y
una pestaña «Réplicas» lista cada réplica. El estado y el contenido de la planta son los de la
réplica 1 al final.
