# Validación de incrementos 41 a 60

13 de diciembre de 2026 · Windows x64 · .NET 10.0.15 · Release · base `6c1ad6c`

Se ejecutó la suite completa antes y después de añadir casos de integración. El producto, el formato de archivo y el motor permanecieron sin cambios. El alcance se compara con el [programa de capacidades](superpowers/specs/2026-12-05-flexsim-capabilities-program-design.md).

## Evidencia por incremento

Las clases indicadas se ejecutan con `scripts/Verify.ps1`. La cobertura corresponde a los casos codificados. No implica equivalencia general con FlexSim ni cubre todas las combinaciones posibles de objetos.

| Inc. | Comprobación | Pruebas de referencia |
|---|---|---|
| 41 | Momentos y distribuciones, 19 expresiones de la línea de queso | DistributionFamilyTests, CheeseTimeTests |
| 42 | Ajuste con datos conocidos y transferencia al inspector. Umbrales de bondad de ajuste orientativos | FitEstimatorTests, FitDiscreteTests, DistributionFitEditorTests |
| 43 | Reglas de envío, selección y extracción desde destino | RoutingRuleTests, PullTests |
| 44 | Etapas, reparación, armado y conservación de contenido | ProcessingStageTests, ContainerTests, AssemblySplitTests |
| 45 | Despacho, prioridades y ocupación durante averías. La interrupción se limita a trayectos elegibles | OperatorDispatchTests, OperatorTests |
| 46 | Calendario, turnos y pausa de un lote con dos operarios | ProjectCalendarTests, ShiftTests, IncrementAcceptanceTests |
| 47 | Disparadores, mensajes y temporizadores | LifecycleTriggerTests, TriggerTests |
| 48 | Agenda y repetición con bitácora | EventDiagnosticsTests, IncrementAcceptanceTests |
| 49 | Series, gráficas de curso y resultados. El flujo entre nodos no acredita un Sankey por hitos | CourseChartsTests, ResultsReportTests |
| 50 | Experimentos y optimización de un objetivo con restricciones | OptimizerTests, ExperimentTests, SavedExperimentsTests |
| 51 | Tablas compartidas, valores globales y llegadas | SharedTableTests, GlobalValueTests, ArrivalTableTests |
| 52 | Intercambio de hojas y edición de datos | ExcelTests, ExcelEditorTests |
| 53 | Lógica, fichas y recursos | ProcessTokenTests, LogicBlockTests |
| 54 | Inserción y persistencia de celdas | LibraryCommandTests, LibraryStoreTests |
| 55 | Calibración y persistencia de planos | CalibratedPlanTests, CalibratedPlanFormatTests |
| 56 | Posición compartida y edición en 3D | PlantMove3DTests, Plant3DTests |
| 57 | Sensores, estaciones y cinta bloqueada antes de ensamblar | ConveyorPointTests, IncrementAcceptanceTests |
| 58 | Dos pedidos simultáneos para cuatro unidades con tres en stock y una reposición | StoragePickingTests |
| 59 | Exclusión de vehículos y operarios en pasillos | AisleTrafficTests |
| 60 | Reserva, recarga y dos AGV con un cargador y un tramo exclusivo | AgvTests, IncrementAcceptanceTests |

## Ensayos adicionales

- En cada línea de 10, 100, 500 y 1000 nodos, las 100 piezas terminaron sin trabajo ni eventos pendientes. Con una máquina de un segundo por nodo intermedio, la permanencia media fue de 8, 98, 498 y 998 segundos. Se comprobó el horizonte exclusivo justo antes de la primera salida.
- Se ejecutaron 100 semillas con llegadas y procesos exponenciales, 300 piezas por semilla. Cada corrida se repitió con registro e inspección activos. Coincidieron exactamente las salidas, los eventos procesados y la permanencia media de cada par. Las 100 medias fueron distintas.
- Al averiarse la máquina conservó ambos operarios hasta completar la pieza. En un ensayo aparte un lote de dos piezas completó seis segundos de proceso en dos turnos y salió a los 12 s. La cinta bloqueada por falta del segundo componente terminó seis ensamblajes. Los dos AGV completaron ocho entregas. Se muestreó la ocupación cada 0,5 s.
- Se generaron imágenes 2D y 3D a 1000 × 620 con 10, 100, 500 y 1000 objetos en pares entrada-salida. Se verificó variedad de píxeles y uso del mismo proyecto. Esta prueba detecta imágenes en blanco. No mide fluidez de navegación ni verifica visualmente cada objeto.
- El recorrido de las fichas del catálogo cubre los 24 objetos en claro y oscuro. La suite también incluye guardado, recuperación, plantillas y archivos anteriores.

## Mediciones locales

Medianas de tres ejecuciones por escenario. Son mediciones absolutas de la revisión actual. Para atribuir una regresión a un cambio de motor se necesita la comparación pareada L1.

| Escenario | Resultado |
|---|---:|
| Calendario B2, 1 millón de eventos | 3.518.341 eventos/s |
| Línea L1, 2 millones de eventos y 1 millón de piezas | 2.726.080 eventos/s |
| Armado de 20 líneas, 120 objetos y 100 conexiones, 2D | 2.888,97 ms |
| Mismo armado en 3D | 5.236,68 ms |

En las ejecuciones de duración mediana, actualizar WPF consumió 2.632,91 ms en 2D y 4.957,34 ms en 3D. Conviene perfilar el refresco del editor antes de optimizar el motor. Los tiempos corresponden a la secuencia completa de construcción.

## Modelos preparados para comparar

Ejecutados desde el lector de proyectos con semilla 42, sin calentamiento, llegadas en 0, 30 y 60 s y horizonte exclusivo de 90 s. Para repetir en FlexSim usar Source → Processor o MultiProcessor → Sink, capacidad uno, preparación cero y sin transporte. Definir explícitamente la primera llegada en cero.

| Modelo | Salidas esperadas en segundos | Permanencia media observada | Contenido medio observado |
|---|---|---|---|
| [Una etapa](../samples/projects/contraste-1.sim.json) | 10, 40, 70 | 10 s | 1/3 |
| [Dos etapas](../samples/projects/contraste-2.sim.json) | 20, 50, 80 | 20 s | 2/3 |

Ambos terminaron con tres salidas, cero pendientes y estadísticas válidas. Estos microcasos aíslan el procesamiento sin reproducir las ramas de empaque de la planta externa.

## Límites y reproducción

En el registro externo del 12 de diciembre de FlexSim Express 26.0.3 se observaron 10 s de proceso simple y 20 s con dos etapas de 10 s. Se reprodujeron ambas duraciones con tres llegadas espaciadas 30 s en el simulador local. En FlexSim las llegadas eran aleatorias y las paradas manuales. Falta ejecutar en ambos programas una misma tabla de llegadas, horizonte, calentamiento y reglas de salida para comparar producción, espera, utilización y contenido. Esta ronda no ejecutó FlexSim.

Para comprobar la memoria durante 24 horas reales, ejecutar el benchmark con `--soak 86400` y conservar su salida CSV. Mantiene una sola red, añade mil piezas por ciclo y duerme un segundo entre ciclos. Comprueba conservación, agenda y permanencia, y anota memoria privada, administrada y residente cada 60 ciclos. Solo la fila final OK confirma el fin de la corrida. Hay que revisar la tendencia de memoria aparte. No mide la memoria del editor WPF.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Verify.ps1
./scripts/Measure.ps1 -Scenario calendar -Repetitions 3
./scripts/Measure.ps1 -Scenario line -Repetitions 3
./scripts/Measure-PlantEditing.ps1 -Vista 2D -Repeticiones 3
./scripts/Measure-PlantEditing.ps1 -Vista 3D -Repeticiones 3
dotnet run --no-build -c Release --project benchmarks/Simulador.Benchmarks -- --soak 86400 > memory.csv
```
