# Gráficas de curso: plan de implementación

> **Para agentes:** este plan lo ejecuta Codex en su worktree, después del incremento 43, siguiendo
> `docs/superpowers/plans/2026-12-05-coordinacion-codex.md`. Pasos con casillas (`- [ ]`); márcalas
> al terminarlas. Antes de empezar, compara los nombres de archivo de este plan con el código de
> `programa-flexsim` (Claude habrá integrado otros incrementos) y anota las diferencias abajo.

**Objetivo:** Gantt de estados, recorrido de una pieza, histogramas, salida por hora y por tipo,
diagrama de flujo, distancias y costos para la corrida observada, en Analizar y en el informe.

**Arquitectura:** el motor ofrece un registro opcional (`Simulador.Engine.Recording`) que guarda
tramos de actividad, pasos, terminadas y flujo con tiempos exactos. La capa de aplicación convierte el
registro en datos de gráfica (`CourseCharts`) y calcula costos (`CostSheet`). Desktop dibuja con
controles propios, como `SeriesChart`; el informe HTML suma SVG.

**Tecnología:** .NET 10, C#, WPF, xUnit. Sin paquetes nuevos.

**Diseño:** `docs/superpowers/specs/2026-12-05-course-charts-design.md`.

## Restricciones globales

- Rama `codex/inc-49-graficas` desde la punta de `programa-flexsim` tras integrar el 43.
- Verify en verde después de cada tarea; L1 (`scripts/Compare-L1.ps1`) con −3 % como máximo.
- Mismos resultados con y sin registro; el registro no consume números aleatorios.
- Límites por omisión: 500 000 tramos, 1 000 000 pasos, 1 000 000 terminadas.
- Costos con la versión de formato siguiente a la más alta de `programa-flexsim` (13 si el 43 tomó la
  12). Importes ≥ 0 y finitos.
- Gráficas: una escala por gráfica, colores de `MachineStates.Keys` y `PartColors` en orden fijo,
  texto en colores de texto, leyenda con dos series o más, información al pasar el ratón y vista de
  tabla.
- Interfaz y documentos en español; código en inglés.

## Puntos a vigilar en la revisión

1. **Corrida larga.** Un horizonte de días con miles de piezas llega al límite: la gráfica se dibuja con
   lo que hay, dice dónde se recortó y la interfaz no se congela (dibujo acotado: como mucho 2000
   tramos por fila; los vecinos de menos de un píxel se juntan). Prueba en las tareas 1 y 6.
2. **Leer el registro mientras corre.** Solo con la corrida en pausa o terminada; nada se lee desde el
   hilo de la interfaz mientras el motor escribe. Prueba en la tarea 5.
3. **Reiniciar o cambiar el modelo.** Al reiniciar la corrida o editar la planta, las gráficas de la
   corrida anterior desaparecen o dicen que son de la corrida anterior; nunca mezclan elementos que ya
   no existen. Prueba en la tarea 6.
4. **Máquinas de varios puestos y lotes.** El Gantt sigue la baliza (una fila por máquina); la barra de
   estados usa fracciones normalizadas. La diferencia se explica en `STATISTICS.md` y la prueba de
   igualdad se hace solo con un puesto. Prueba en la tarea 1.
5. **Pieza que nunca termina.** El recorrido de una pieza que sigue en el sistema muestra «sigue en
   {elemento}» sin hora de salida. Prueba en la tarea 3.

---

### Tarea 1: registro y actividad de máquinas

**Archivos:**
- Crear: `src/Simulador.Engine/Recording/RunRecording.cs`, `src/Simulador.Engine/Recording/RecordingLimits.cs`,
  `src/Simulador.Engine/Recording/MachineActivity.cs`
- Modificar: `src/Simulador.Engine/NetworkRun.cs`, `src/Simulador.Engine/Flow/ProcessorState.cs`
- Prueba: `tests/Simulador.Engine.Tests/RecordingTests.cs`

**Interfaces que produce:**
- `public enum MachineActivity { Idle, Working, SettingUp, Blocked, Down, OffShift }`
- `public readonly record struct ActivitySpan(double Start, double End, MachineActivity Activity)`
- `public sealed record RecordingLimits(int MaxSpans = 500_000, int MaxPassages = 1_000_000, int MaxCompletions = 1_000_000)`
- `public sealed class RunRecording` con `IReadOnlyList<ActivitySpan> Activity(string machineId)`,
  `double? SpansCutAt`, `double? PassagesCutAt`, `double? CompletionsCutAt`.
- `NetworkRun.StartRecording(RecordingLimits? limits = null)`, `NetworkRun.Recording` (`RunRecording?`).

- [x] **Paso 1: pruebas que fallan.**
  - `RecordingMustStartBeforeTheFirstEvent`: después de `Step()` → `InvalidOperationException`.
  - `RecordingDoesNotChangeResults`: la línea de `ProductionLineFixture` con averías y turnos, semilla
    42, con y sin registro: snapshots iguales.
  - `ActivitySpansAreContiguous`: cada máquina tiene tramos con `Start` del siguiente = `End` del
    anterior, el primero empieza en 0, el último termina en `Now`, sin dos iguales seguidos.
  - `ActivityMatchesThePlantLight`: recorriendo con `Step()`, la actividad del tramo abierto coincide
    con `PlantScene` (la baliza) de cada máquina en ese instante.
  - `ActivityTotalsMatchTheStateBar`: en máquinas de un puesto, la suma por actividad / tiempo es igual
    a la fracción de `MachineStates.From(snapshot)` (±1e-9). (Esta prueba va en
    `tests/Simulador.Application.Tests` si necesita `MachineStates`.)
  - `SpansStopAtTheLimit`: con `MaxSpans = 10`, hay 10 tramos, `SpansCutAt` tiene el instante y la
    corrida termina bien.
- [x] **Paso 2:** ejecutar y ver que fallan.
- [x] **Paso 3: implementar.** `ProcessorState` calcula su actividad con la precedencia del diseño y
  avisa al registro solo si cambió (`Run.Recording?.…`). Sin registro: una comprobación de null.
- [x] **Paso 4:** pruebas en verde, Verify y `scripts/Compare-L1.ps1`.
- [x] **Paso 5:** commit `feat: registro de la corrida con actividad de máquinas`.

### Tarea 2: pasos, terminadas y flujo

**Archivos:**
- Modificar: `src/Simulador.Engine/Recording/RunRecording.cs`, `src/Simulador.Engine/Flow/NodeState.cs`,
  `src/Simulador.Engine/NetworkRun.cs` (salida de piezas), `src/Simulador.Engine/Flow/RoutingState.cs` (o
  donde se confirma el traslado)
- Prueba: `tests/Simulador.Engine.Tests/RecordingTests.cs`

**Interfaces que produce:**
- `public readonly record struct Passage(long EntityId, int Type, string NodeId, double Entered, double Left)`
  (`Left` es `NaN` mientras la pieza sigue ahí).
- `public readonly record struct Completion(long EntityId, int Type, double Created, double Completed, double Waiting)`
- `public readonly record struct FlowCount(string From, string To, long Count)`
- `RunRecording.Passages`, `RunRecording.Completions`, `RunRecording.Flows`.

- [x] **Paso 1: pruebas que fallan.**
  - `PassagesFollowTheRouting`: entrada → cola → máquina «Según tipo» → dos salidas: cada pieza tipo 1
    pasa por entrada, cola, máquina y salida 1, con entrada ≤ salida en cada paso.
  - `CompletionsMatchTheStatistics`: número de terminadas = `CompletedCount`; media de
    `Completed − Created` de las terminadas después del calentamiento = la del resultado de la ventana
    (±1e-9).
  - `FlowsAddUpToWhatEachElementReceived`: para cada elemento, la suma de `Count` que llega =
    `ReceivedCount`.
  - Con transportador y con ensamblar/separar: las piezas consumidas o creadas dentro no rompen las
    cuentas (las consumidas no aparecen como terminadas).
- [x] **Paso 2:** ejecutar y ver que fallan.
- [x] **Paso 3: implementar** con avisos `Run.Recording?.…` en entrada, salida, terminada y traslado.
- [x] **Paso 4:** pruebas en verde, Verify y L1.
- [x] **Paso 5:** commit `feat: pasos, terminadas y flujo en el registro`.

### Tarea 3: datos de las gráficas

**Archivos:**
- Crear: `src/Simulador.Application/Analysis/CourseCharts.cs`
- Prueba: `tests/Simulador.Application.Tests/CourseChartsTests.cs`

**Interfaces que produce** (todas estáticas en `CourseCharts`):
- `IReadOnlyList<GanttRow> Gantt(RunRecording recording, IEnumerable<string> machineIds)`;
  `GanttRow(string Id, IReadOnlyList<GanttBar> Bars)`, `GanttBar(double Start, double End, MachineStateKey State)`.
- `PartTrace? Trace(RunRecording recording, long entityId)` y `long? LongestStay(RunRecording, double warmUp)`;
  `PartTrace(long EntityId, int Type, IReadOnlyList<TraceStep> Steps)`,
  `TraceStep(string NodeId, double Entered, double? Left)`.
- `Histogram Histogram(IReadOnlyList<double> values)`; `Histogram(IReadOnlyList<HistogramBin> Bins,
  int Count, double Mean, double P50, double P90, double P95)`, `HistogramBin(double From, double To, int Count)`.
  Ancho de Freedman–Diaconis con 5 a 40 barras (Sturges si el rango intercuartil es 0; una barra si
  todos los valores son iguales). Percentiles por interpolación lineal (tipo 7).
- `OutputTable OutputByPeriod(RunRecording recording, double horizon, double warmUp)`;
  período de 3600 s, u horizonte/20 si el horizonte es menor de 7200 s.
- `FlowDiagram Flow(RunRecording recording, NetworkDefinition network)`: columnas por profundidad
  desde las entradas (camino más largo sin repetir elementos; los ciclos se cortan en el orden de la
  lista de elementos).
- `IReadOnlyList<DistanceRow> Distances(NetworkSnapshot snapshot)`.

- [x] **Paso 1: pruebas que fallan** con cifras exactas: histograma de `[1, 2, 2, 3, 10]` (barras,
  media 3,6, P50 2), percentiles de 1..100 (P90 = 90,1), salida por hora de terminadas conocidas,
  Sankey de una red en Y con cuentas conocidas, recorrido de una pieza que sigue en el sistema
  (`Left == null` en el último paso), Gantt que convierte cada `MachineActivity` en su
  `MachineStateKey`.
- [x] **Paso 2:** ejecutar y ver que fallan.
- [x] **Paso 3: implementar.**
- [x] **Paso 4:** pruebas en verde; Verify.
- [x] **Paso 5:** commit `feat: datos de las gráficas de curso`.

### Tarea 4: costos

**Archivos:**
- Crear: `src/Simulador.Model/CostDefinition.cs`, `src/Simulador.Application/Analysis/CostSheet.cs`
- Modificar: `src/Simulador.Model/FlowNodeDefinition.cs`, `src/Simulador.Model/NetworkDefinition.cs`,
  `src/Simulador.Infrastructure/Projects/ProjectDocument.cs`, `ProjectDocumentMapper.cs`,
  inspector (`InspectorViewModel` y `MainWindow.xaml`)
- Prueba: `tests/Simulador.Application.Tests/CostSheetTests.cs`,
  `tests/Simulador.Persistence.Tests/CostFormatTests.cs`, `tests/Simulador.Desktop.Tests/CostEditorTests.cs`

**Interfaces que produce:**
- `public sealed record CostDefinition(double PerHourWorking = 0, double PerHourIdle = 0, double PerPart = 0, double PerPartHour = 0, double PerMetre = 0)`;
  `FlowNodeDefinition.Cost { get; init; }`.
- `CostSheet.From(SimulationProject project, NetworkSnapshot window)` →
  `CostSheet(IReadOnlyList<CostRow> Rows, double Total, double PerCompletedPart)`;
  `CostRow(string Id, double Amount, string Detail)`.
- En experimentos: total y por pieza por réplica, con la `Estimate` de siempre.

- [x] **Paso 1: pruebas que fallan.**
  - Validación: un campo que no corresponde al elemento (por ejemplo `PerMetre` en una máquina) o un
    importe negativo o infinito → `ArgumentException` con mensaje en español.
  - Cifras a mano: máquina de 1 puesto, 2 h trabajando y 1 h libre en la ventana, 30 piezas, con 10
    por hora trabajando, 2 por hora libre y 0,5 por pieza → 20 + 2 + 15 = 37. Cola con contenido medio
    4 durante 3 h a 0,1 por pieza·hora → 1,2. Transportadores: metros × por metro.
  - Ida y vuelta del archivo; rechazo antes de su versión con «Los costos requieren la versión N.» y
    la ruta `$.nodes[i].cost`; un proyecto sin costos no cambia de versión.
  - Inspector: solo muestra los campos del elemento; aplicar con texto inválido da el error del campo.
- [x] **Paso 2:** ejecutar y ver que fallan.
- [x] **Paso 3: implementar.**
- [x] **Paso 4:** pruebas en verde; Verify.
- [x] **Paso 5:** commit `feat: costos por elemento`.

### Tarea 5: registrar la corrida observada

**Archivos:**
- Modificar: `src/Simulador.Application/Execution/RunSession.cs` (y `ProjectRunFactory.cs` si es
  donde se crea la corrida)
- Prueba: `tests/Simulador.Application.Tests/RunSessionTests.cs`

**Interfaces que produce:** `RunSession.Recording` (`RunRecording?`): copia tomada en el hilo de la
corrida al pausar o terminar; null mientras corre o si no hay corrida.

- [x] **Paso 1: pruebas que fallan.**
  - Después de `RunAsync` hasta terminar, `Recording` no es null y tiene tramos de cada máquina.
  - Mientras corre, `Recording` es la copia de la última pausa (o null), nunca el registro vivo.
  - `Experiment`, `VariantBatch` y el optimizador no registran (sus resultados no cambian y no
    guardan memoria del registro).
- [x] **Paso 2:** ejecutar y ver que fallan.
- [x] **Paso 3: implementar.**
- [x] **Paso 4:** pruebas en verde; Verify.
- [x] **Paso 5:** commit `feat: la corrida observada guarda su registro`.

### Tarea 6: gráficas en Analizar

**Archivos:**
- Crear: controles en `src/Simulador.Desktop/Controls/` (`GanttChart.cs`, `HistogramChart.cs`,
  `StackedBarChart.cs`, `FlowDiagramView.cs`) y `src/Simulador.Desktop/ViewModels/CourseChartsViewModel.cs`
- Modificar: `MainWindow.xaml` (sección «Gráficas de la corrida» en Analizar), `MainViewModel.Analysis.cs`
- Prueba: `tests/Simulador.Desktop.Tests/CourseChartsTests.cs`

**Interfaces:** consume las tareas 3 a 5.

- [x] **Paso 1: pruebas que fallan** (sobre el view model y los controles medidos sin ventana, como
  `LiveChartsTests`):
  - Con una corrida terminada, las siete pestañas tienen datos; sin corrida, cada una dice «Ejecuta
    el modelo para ver esta gráfica.»
  - Elegir otra pieza cambia el recorrido; una pieza que no existe da «No hay una pieza con ese número
    en esta corrida.»
  - Reiniciar la corrida o editar la planta vacía las gráficas.
  - El Gantt con 100 000 tramos dibuja como mucho 2000 rectángulos por fila.
  - Con el registro recortado aparece el aviso del diseño.
- [x] **Paso 2:** ejecutar y ver que fallan.
- [x] **Paso 3: implementar** con el estilo de `SeriesChart` y `MachineStateBar`; información al pasar
  el ratón y tabla de cada gráfica.
- [x] **Paso 4:** pruebas en verde; Verify. Abrir la aplicación con `samples/projects/reference.sim.json`,
  correr y revisar cada pestaña en tamaño normal y en pantalla completa (textos sin cortar, colores de
  estados iguales a la barra).
- [x] **Paso 5:** commit `feat: gráficas de curso en Analizar`.

### Tarea 7: informe HTML

**Archivos:**
- Modificar: `src/Simulador.Application/Analysis/ResultsReport.cs`, `ResultsReport.Charts.cs`
- Prueba: `tests/Simulador.Application.Tests/ResultsReportTests.cs`

- [x] **Paso 1: pruebas que fallan.** Con registro: el informe contiene las figuras «Estados de las
  máquinas en el tiempo», «Tiempo en el sistema», «Salida por hora y por tipo», «Flujo entre
  elementos» y la tabla «Costos»; con más de 30 máquinas, 30 filas y la nota; sin registro, el informe
  es el de hoy.
- [x] **Paso 2:** ejecutar y ver que fallan.
- [x] **Paso 3: implementar.**
- [x] **Paso 4:** pruebas en verde; Verify.
- [x] **Paso 5:** commit `feat: gráficas de curso en el informe`.

### Tarea 8: documentos e integración

- [x] **Paso 1:** `STATISTICS.md` (qué mide cada gráfica, ventana, diferencia Gantt/barra en máquinas
  de varios puestos, método del histograma), `EDITOR.md` (dónde están y cómo se leen),
  `PERSISTENCE.md` (versión de costos), `DEVELOPMENT.md` («## Incremento 49: gráficas de curso») y
  `ROADMAP.md`.
- [x] **Paso 2:** Verify en verde y `scripts/Compare-L1.ps1 -BaseRef programa-flexsim` (15 pares).
- [x] **Paso 3:** commit `docs: incremento 49`.
- [x] **Paso 4:** integrar según la coordinación y avisar al usuario.

## Notas de ejecución

*(Codex escribe aquí lo que no encaje con el código y la decisión que tomó.)*

- Se compararon las rutas con la base de integración del 43. La baliza se obtiene con
  `PlantScene.Contents` y las barras con `MachineStates.From`. Se usa la misma precedencia
  aunque una máquina de varios puestos tenga varias actividades simultáneas.
- El registro lee la hora actual del calendario para cerrar la vista del último tramo. Esto
  incluye el avance hasta el horizonte, aunque allí no se ejecute un evento.
- El flujo se cuenta al entregar la pieza al receptor, también con transportador. El recorrido
  registra la estancia en el vehículo, sin sumar un tramo artificial al flujo de conexiones.
  En las entradas, `ReceivedCount` cuenta creaciones y no corresponde a una conexión entrante.
- Los operarios ya publicaban distancia, pero no viajes. Se cuenta cada caminata completada,
  incluida la vuelta a la base. Para horizontes de más de 10 000 horas, la tabla omite las horas
  vacías conservando cada intervalo de una hora con salidas y su posición en el eje.
- Los costos de una ventana restan los contadores acumulados de dos instantáneas. Las máquinas
  cuentan piezas al terminar el trabajo, aunque queden bloqueadas antes de enviarlas. Los lotes
  cuentan sus piezas de entrada, al igual que ensamblar y separar.
- En Verify, la prueba previa de velocidad observó un solo cuadro intermedio en dos ejecuciones
  con la corrida de 0,1 s reales. Se amplió a 1 s conservando la misma comprobación de cuadros
  intermedios y resultado final.
- `ProjectRunFactory` sigue creando corridas sin registro. Solo `RunSession` lo activa y entrega
  una copia al detenerse. La interfaz recibe `null` mientras corre, como dispone el contrato.
- Las siete gráficas se agrupan en un control propio del modo Analizar. El Gantt dibuja solo las
  filas visibles y agrupa tramos subpíxel por duración. La tabla del Gantt muestra los totales
  exactos por máquina y actividad, y el puntero conserva el intervalo original.
- Los colores del catálogo se comparten con las piezas y las series sin color usan una paleta
  estable por número de tipo.
- Con `reference.sim.json` se revisaron las siete pestañas en la ventana normal y maximizada
  (F11 amplía el plano en Construir y Ejecutar). Los colores de Estados coinciden y la tabla
  del Gantt mostró 16 s procesando y 24 s libre, el 40 % y 60 % de la barra. La referencia no
  configura costos ni transporte, por lo que esas pestañas mostraron su estado vacío.
- El informe de curso se mantiene en su archivo parcial propio. Comparte los datos, la paleta y
  la reducción de tramos subpíxel con las gráficas de escritorio.
- La revisión reprodujo tres diferencias de medición. Los vehículos ahora publican solo los
  metros ya recorridos y se cuenta cada caminata en cuanto termina. La tabla de salida acaba al
  pausar o recortar. Para una sola réplica observada, la barra de fin de corrida usa los tramos
  donde la máquina tiene un puesto. Las réplicas, los puestos paralelos y los registros recortados
  conservan los acumuladores anteriores.
