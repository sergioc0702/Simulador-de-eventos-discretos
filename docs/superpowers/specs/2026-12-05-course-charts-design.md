# Incremento 49: gráficas de curso

*5 de diciembre de 2026. Parte del nivel 2 del programa
(`2026-12-05-flexsim-capabilities-program-design.md`). Lo implementa Codex después del 43; ver
`docs/superpowers/plans/2026-12-05-coordinacion-codex.md`.*

## Intención

Los cursos de simulación con FlexSim piden siempre las mismas gráficas para explicar una corrida:
el Gantt de estados de las máquinas, el recorrido de una pieza, histogramas de tiempos, la salida por
hora y por tipo, un diagrama de flujo entre elementos, la distancia que recorren vehículos y operarios
y los costos. Hoy tenemos series en 200 intervalos, barras de estados (fracciones) y el informe HTML;
faltan esas gráficas.

Prueba de aceptación del programa: las cifras de cada gráfica coinciden con las tablas de resultados.

## Qué se construye

### 1. Registro de la corrida (motor, opcional)

Un registro que se enciende antes del primer evento y guarda, con tiempos exactos (no muestreados):

- **Actividad de cada máquina**: tramos `(inicio, fin, actividad)` con
  `MachineActivity { Idle, Working, SettingUp, Blocked, Down, OffShift }` y la **misma precedencia**
  que la baliza del plano (`PlantScene.LightOf`): averiada, fuera de turno (si no procesa ni prepara),
  preparando, bloqueada o esperando transporte, procesando, libre. Tramos contiguos que cubren de 0 al
  instante actual; dos tramos seguidos nunca tienen la misma actividad.
- **Paso de cada pieza** por cada elemento: `(pieza, tipo, elemento, entrada, salida)`.
- **Piezas terminadas**: `(pieza, tipo, creada, terminada, espera)`.
- **Flujo por conexión**: cuántas piezas pasaron de cada elemento a cada destino.

Reglas:

- `NetworkRun.StartRecording(RecordingLimits?)` solo antes del primer evento; después lanza
  `InvalidOperationException`. `NetworkRun.Recording` devuelve el registro o null.
- Sin registro, el motor hace lo mismo que hoy: un `null` comprobado en cada punto de aviso. L1 sin
  pérdida (−3 % como máximo) y mismos resultados con o sin registro.
- Límites por omisión: 500 000 tramos, 1 000 000 pasos, 1 000 000 terminadas. Al llegar al límite de
  un tipo, deja de guardar ese tipo, anota el instante y la gráfica dice «Registro recortado en
  t = … s; se muestran los datos hasta ese instante.»
- El registro no consume números aleatorios ni cambia el orden de los eventos.

### 2. Cuándo se registra

- La corrida observada (modo Ejecutar, `RunSession`) registra siempre, con los límites de arriba.
- Los experimentos con réplicas, los barridos, el optimizador y el benchmark no registran.
- Las gráficas se calculan con la corrida en pausa o terminada; la copia del registro se toma en el
  hilo de la corrida, como la imagen de la planta.

### 3. Gráficas (modo Analizar, sección «Gráficas de la corrida»)

Sobre la última corrida observada. El calentamiento se sombrea y las cifras que lo excluyen lo dicen.

| Gráfica | Qué muestra | Debe coincidir con |
|---|---|---|
| **Estados (Gantt)** | Una fila por máquina con sus tramos de color (colores de `MachineStates.Keys`); al pasar el ratón, actividad, inicio, fin y duración | Para máquinas de un puesto, la suma de cada actividad / tiempo = la fracción de la barra de estados (±1e-9) |
| **Recorrido de una pieza** | Elegir el número de pieza (por omisión, la terminada con mayor tiempo en el sistema después del calentamiento); tabla y línea de tiempo: elemento, entró, salió, estancia | Su tiempo en el sistema = terminada − creada |
| **Histogramas** | Tiempo en el sistema y tiempo de espera de las piezas terminadas después del calentamiento, todas o por tipo; media, P50, P90, P95 | Media y número de piezas = las de la tabla de resultados de la misma ventana |
| **Salida por hora y por tipo** | Barras apiladas por tipo, una por hora (o por intervalo de horizonte/20 si el horizonte es menor de 2 h; la gráfica dice el ancho) | Suma por tipo = terminadas de ese tipo en la ventana |
| **Flujo entre elementos** | Diagrama de Sankey: columnas por profundidad desde las entradas, alto proporcional a lo recibido, cintas proporcionales a lo que pasó por cada conexión | Cada elemento: suma de cintas que llegan = `ReceivedCount` |
| **Distancia recorrida** | Por grupo de transportadores y de operarios que caminan: metros, viajes y metros por viaje | `Distance` y `Trips` del resultado |
| **Costos** | Tabla y barras por elemento, total, y costo por pieza terminada | Recalculado a mano con los tiempos del resultado |

Reglas de dibujo (las mismas del proyecto): una sola escala por gráfica, colores por tipo de
`PartColors` en orden fijo, texto en los colores de texto (no en el color de la serie), leyenda cuando
hay dos series o más, cuadrícula discreta, información al pasar el ratón. Cada gráfica tiene su vista
de tabla.

### 4. Costos

Un `CostDefinition` opcional por elemento (propiedad `Cost` de `FlowNodeDefinition`), con importes
≥ 0 en «unidades de costo» (el usuario decide la moneda):

| Elemento | Campos |
|---|---|
| Máquina | por hora trabajando, por hora libre, por pieza procesada |
| Cola, almacén | por pieza·hora (contenido medio × horas) |
| Entrada | por pieza creada |
| Salida | por pieza terminada |
| Grupo de operarios | por hora por operario ocupado, por hora por operario libre |
| Grupo de transportadores | por hora por vehículo ocupado, por hora por vehículo libre, por metro |

- Campos que no corresponden al elemento deben valer 0 (validación con mensaje en español).
- Se calcula sobre la ventana medida (después del calentamiento). En experimentos, el costo total y el
  costo por pieza se calculan por réplica y se muestran con media ± IC 95 %, como las demás cifras.
- Archivo: versión siguiente (13 si el 43 tomó la 12; ver la coordinación). Antes de esa versión, el
  lector rechaza `cost` con «Los costos requieren la versión 13.» y la ruta JSON.
- El inspector tiene una sección «Costos» con solo los campos del elemento.

### 5. Informe HTML

El informe suma, en SVG y con el mismo estilo: Gantt (hasta 30 máquinas; si hay más, las 30 de mayor
tiempo bloqueado o averiado y una nota), histograma del tiempo en el sistema, salida por hora y por
tipo, flujo entre elementos y tabla de costos.

## Fuera de este incremento

- Gráficas sobre réplicas (Gantt de una réplica elegida, histogramas juntando réplicas): después, con
  los experimentos guardados del incremento 50.
- Exportar el registro a CSV o Excel (incremento 52).
- La bitácora de eventos y los puntos de parada son el incremento 48; deberán reutilizar este registro
  en vez de crear otro.

## Pruebas de aceptación

1. Mismos resultados con y sin registro (misma semilla) y L1 dentro de −3 %.
2. Gantt: tramos contiguos, sin dos iguales seguidos, que cubren [0, ahora]; la actividad en el
   instante de cada evento coincide con la baliza del plano; totales iguales a la barra de estados en
   máquinas de un puesto.
3. Recorrido: la secuencia de elementos de una pieza sigue las reglas de envío del modelo de prueba.
4. Histogramas: media y conteo iguales a los resultados de la ventana.
5. Salida por hora: suma por tipo igual a las terminadas de la ventana.
6. Sankey: lo que llega a cada elemento = `ReceivedCount`.
7. Distancias iguales al resultado.
8. Costos: un modelo pequeño con cifras calculadas a mano; ida y vuelta del archivo; rechazo antes de
   su versión.
9. Recorte: con límites pequeños, el registro se detiene, lo dice y no falla.

## Documentos

`docs/STATISTICS.md` (qué mide cada gráfica y qué ventana usa), `docs/EDITOR.md` (dónde están y cómo
se leen), `docs/PERSISTENCE.md` (versión de costos), `docs/DEVELOPMENT.md` y `docs/ROADMAP.md`.
