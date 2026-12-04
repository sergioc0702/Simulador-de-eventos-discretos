# Flujos aleatorios reproducibles

Alcance autorizado: el usuario pidió el paso 1 de la hoja de ruta, la base aleatoria, antes de
añadir distribuciones. No incluye distribuciones, cambios de interfaz ni del formato JSON.

## Problema

- `RoutingState` usa `System.Random(seed)`. .NET no documenta que la secuencia de una semilla se
  mantenga entre versiones del runtime; el plan exige reproducir resultados con la misma semilla.
- La semilla de cada nodo es `seed * 397 ^ índice`. Reordenar nodos en el editor cambia los números
  de nodos que no se tocaron, y semillas consecutivas producen flujos poco separados.
- Las distribuciones necesitarán varios flujos por nodo (llegadas, servicio, rutas) que no se
  interfieran: añadir un consumo en uno no debe desplazar los números de otro.

## Enfoque

Se comparan PCG32, xoshiro256** y mantener `System.Random`. Se elige **xoshiro256\*\*** con
siembra por **SplitMix64**: algoritmo publicado con vectores de referencia, 256 bits de estado,
salida de 64 bits, rápido y sin asignaciones; 30 líneas sin dependencias externas.

- `RandomStream` (Engine/Randomness): struct mutable interno con `NextUInt64()` y `NextDouble()`
  en [0, 1) usando los 53 bits altos. Nunca estado todo cero (garantizado por SplitMix64).
- `StreamSeed.Derive(int masterSeed, string nodeId, StreamPurpose purpose)`: combina semilla
  maestra, Id del nodo (FNV-1a de 64 bits sobre UTF-8, estable entre procesos, a diferencia de
  `string.GetHashCode`) y propósito mediante SplitMix64. Propósitos iniciales: `Routing`;
  `Arrival` y `Service` se reservan para el paso de distribuciones.
- `NetworkRun` deriva la semilla de rutas de cada nodo por Id. La API pública no cambia:
  `NetworkRun(definition, int seed = 42, ...)` y `RunSettings.Seed`.

## Contrato

- Misma versión del motor, misma semilla maestra y mismo modelo → misma secuencia, en cualquier
  versión de .NET y proceso.
- Reordenar nodos o añadir nodos nuevos no cambia los números de los nodos existentes.
  Renombrar un nodo sí cambia su flujo (su identidad cambió).
- Un mismo nodo con distinto propósito obtiene flujos distintos.
- Los resultados con reparto por pesos cambian respecto a la versión anterior; se documenta en
  DEVELOPMENT.md. Ninguna prueba ni medición de referencia dependía de valores exactos de
  `System.Random`; los benchmarks existentes no usan reparto por pesos.

## Pruebas

- Vectores fijos: SplitMix64 desde semilla 0; xoshiro256** con estado {1, 2, 3, 4}; primeros
  valores de `NextDouble` para una semilla conocida. Calculados con la implementación de
  referencia, independiente del código C#.
- `NextDouble` siempre en [0, 1); misma semilla → misma secuencia.
- FNV-1a de Ids ASCII y no ASCII con valores fijos; Ids distintos y propósitos distintos dan
  semillas distintas.
- Red: invertir el orden de declaración de nodos no altera a qué destino fue cada entidad de un
  reparto por pesos; añadir un nodo no relacionado tampoco.
- Las pruebas existentes de reparto (rango, peso cero, prioridad/bloqueo) siguen pasando.
