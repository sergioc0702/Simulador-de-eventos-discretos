# Distribuciones de llegadas y de proceso

Alcance autorizado: el usuario pidió el paso 2 de la hoja de ruta. Se añade variabilidad al
intervalo entre llegadas de la Entrada y al tiempo de proceso de la Máquina. No incluye atributos,
tipos de producto, tablas/horarios de llegadas, ni cambiar cuándo empieza a contar el intervalo.

## Modelo

`Distribution` (Model) es un registro abstracto inmutable, sin aleatoriedad ni dependencias:

| Tipo | Parámetros | Regla de validez |
|---|---|---|
| Constante | valor | finito, ≥ 0 |
| Uniforme | mínimo, máximo | 0 ≤ mínimo ≤ máximo |
| Exponencial | media | finita, > 0 |
| Triangular | mínimo, moda, máximo | 0 ≤ mínimo ≤ moda ≤ máximo, mínimo < máximo |
| Normal truncada en 0 | media, desviación | media > 0, desviación ≥ 0 |
| Empírica discreta | puntos (valor, peso) | ≥ 1 punto, valores ≥ 0, pesos ≥ 0 y suma > 0 finita |

- `SourceDefinition.ArrivalInterval` y `ProcessorDefinition.ProcessingTime` pasan a ser
  `Distribution`. `FirstArrivalTime` sigue siendo un número fijo.
- Conversión implícita `double → Distribution` (constante): el código y los proyectos existentes
  siguen significando lo mismo; `new ProcessorDefinition(4)` es una constante de 4 s.
- La normal se trunca repitiendo el sorteo hasta obtener un valor ≥ 0. Con media > 0 se acepta al
  menos la mitad de los sorteos, así que siempre termina (en promedio menos de dos intentos). Su
  media real es algo mayor que el parámetro cuando la desviación es grande respecto a la media.
- La empírica tiene igualdad por valor (copia inmutable de los puntos).

## Motor

- `DistributionSampler` (Engine/Randomness) convierte una distribución y un `RandomStream` en un
  número. Constante no consume números aleatorios. Exponencial por inversa
  (−media·ln(1−u)); triangular por inversa; normal por Box-Muller; empírica por pesos acumulados.
- Cada Entrada usa el flujo `(semilla, Id, Arrival)` y cada Máquina `(semilla, Id, Service)`.
  Cambiar el tiempo de proceso no altera los intervalos de llegada: comparar escenarios usa los
  mismos números aleatorios donde corresponde.
- Un retraso muestreado positivo tan pequeño que no avanza el reloj (por redondeo en tiempos
  grandes) se trata como cero. Los retrasos constantes conservan la protección actual.
- El intervalo sigue contando desde que la entidad sale de la Entrada (comportamiento actual,
  documentado); cambiarlo es una decisión aparte.

## Archivo: versión 3

- El escritor genera versión 3. `arrivalInterval` y `processingTime` son objetos con `type` y sus
  parámetros: `{"type":"exponential","mean":1.25}`. Literales: `constant` (value), `uniform`
  (min, max), `exponential` (mean), `triangular` (min, mode, max), `normal` (mean, stdDev),
  `empirical` (points: [{value, weight}]).
- Versiones 1 y 2 se siguen leyendo: allí esos campos son números y equivalen a constantes.
- Estricto como el resto del formato: en v3 se rechaza un número suelto; en v1/v2 se rechaza un
  objeto; se rechazan tipos desconocidos, parámetros ausentes, ajenos al tipo, duplicados o null.

## Editor

- La Entrada y la Máquina muestran un selector de distribución y sus parámetros con etiquetas
  según el tipo; la empírica usa texto `valor:peso; valor:peso`. Mensajes de validación en
  español antes de aplicar. Los campos actuales (Intervalo, Tiempo de proceso) siguen siendo el
  primer parámetro, de modo que la edición de constantes no cambia.

## Pruebas

- Muestreo: media y varianza de 200.000 muestras dentro de tolerancia para cada tipo; límites
  (uniforme y triangular dentro del rango, normal ≥ 0, empírica solo valores declarados);
  reproducible con la misma semilla; constante sin consumir números.
- Validación de parámetros inválidos para cada tipo.
- Red: M/M/1 con λ = 0,8 y μ = 1 en un horizonte largo; utilización ≈ 0,8, permanencia media ≈ 5
  y cola media ≈ 3,2 con tolerancias justificadas (no exactitud de una corrida corta). Cambiar el
  servicio no cambia las llegadas. Las pruebas de constantes existentes no cambian.
- Archivo: ida y vuelta de cada tipo en v3; lectura de v1/v2; rechazos de formato.
- Editor: elegir tipo, aplicar, deshacer y mensajes de error.
