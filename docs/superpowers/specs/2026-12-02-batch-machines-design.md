# Máquinas por lotes (Nivel 1, cuarta pieza)

## Objetivo

Hornos, autoclaves, lavadoras o empaquetadoras: la máquina junta varias piezas y las procesa juntas.

## Modelo

`ProcessorDefinition.Batch`: opcional, `BatchDefinition(Size, MaxWait)`.

- `Size` (entero ≥ 1): piezas por lote. Sin lote, la máquina se comporta como hasta ahora (lote de 1).
- `MaxWait` (segundos, opcional): si el lote no se completa en ese tiempo desde la entrada de la
  primera pieza, arranca con las que tenga. Sin `MaxWait` espera hasta completar el lote.

## Comportamiento

- Fases: juntando → (preparación) → proceso → entrega → libre. Recibe solo mientras junta.
- Un único tiempo de proceso por lote. El tipo del lote, para tiempos por tipo y preparación, es el
  de la primera pieza que entró.
- Al terminar entrega las piezas en orden de llegada; mientras quede alguna no recibe. Si el destino
  está lleno, la máquina queda bloqueada con las restantes.
- Una avería durante la espera del lote suspende el plazo: si vence durante la avería, el lote
  arranca al repararse. Proceso y preparación se interrumpen y reanudan como antes.
- Estados excluyentes: juntando lote, preparando, procesando, bloqueada, libre y en avería; suman
  el tiempo observado. Nuevos campos: `CollectingTime` e `IsCollecting`; `BatchCount` cuenta lotes
  procesados. La utilización sigue siendo tiempo de proceso / tiempo observado.

## Formato de proyecto

`processor.batch: {"size": 4, "maxWait": 30}` (`maxWait` opcional), en la versión 4, aún sin
publicar; las versiones 1–3 lo rechazan.

## Editor

Máquina: casilla «Procesa por lotes», «Piezas por lote» y «Espera máxima (s)» (vacío = esperar a
completar). Planta y tabla muestran «Juntando lote».

## Fuera de alcance

Máquinas con varias piezas en paralelo e independientes (capacidad > 1 sin lote): se hará aparte.
