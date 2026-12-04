# Ensamblar y separar (Nivel 1, quinta pieza)

## Objetivo

Cambiar cuántas piezas hay en el sistema: juntar componentes en un producto (silla = asiento +
respaldo + 4 patas; caja con productos) o dividir una pieza en varias (desempacar, cortar).

## Decisión

Son funciones de la máquina, como el lote, no objetos nuevos: heredan averías, preparación, tiempos
por tipo, bloqueo y estadísticas sin duplicar lógica. Lote, ensamblaje y separación son excluyentes.

## Ensamblar

`ProcessorDefinition.Assembly = new AssemblyDefinition(outputType, params PartCount[] parts)`.

- La máquina acepta solo las piezas que la receta aún necesita; una pieza de un tipo ya completo
  espera en su origen (conviene una cola por componente). Una pieza de un tipo que no está en la
  receta hace fallar la corrida con un mensaje que nombra nodo y tipo.
- Con la receta completa: preparación (si hay) y proceso, usando el tipo resultante para tiempos
  por tipo y preparación. Al terminar, las piezas se consumen y sale un producto nuevo.
- El producto hereda de la pieza más antigua (menor instante de creación) la creación, la espera
  en colas y la prioridad, para que su permanencia mida desde el primer componente.

## Separar

`ProcessorDefinition.Split = new SplitDefinition(count, outputType)`.

- Recibe una pieza; tras el proceso salen `count` piezas, entregadas en orden.
- Sin tipo resultante: sale la original más `count − 1` copias del mismo tipo.
- Con tipo resultante: la original se consume y salen `count` piezas nuevas de ese tipo.
- Las piezas nuevas heredan creación, espera y prioridad de la original.

## Conteo

- `CreatedCount` sigue contando lo que crean las entradas. Nuevos: `GeneratedCount` (piezas que
  aparecen al ensamblar o separar) y `ConsumedCount` (piezas absorbidas).
- En el sistema = creadas + generadas − completadas − consumidas. `IsStalled` usa ese valor.
- Por tipo: `CreatedCount` incluye las generadas de ese tipo; nuevo `ConsumedCount`; en el sistema
  = creadas − completadas − consumidas.
- Los identificadores de entidad salen de un contador propio; sin ensamblaje ni separación son
  los mismos de antes.

## Formato de proyecto

`processor.assembly: {"outputType": 3, "parts": [{"type": 1, "count": 1}, ...]}` y
`processor.split: {"count": 12, "outputType": 5}` (`outputType` opcional), en la versión 4.

## Editor

Máquina: «Ensambla piezas» con receta `tipo:cantidad; ...` y tipo resultante; «Separa piezas» con
cantidad y tipo resultante opcional. Estados «Juntando piezas». Resultados por tipo: «Consumidas».
