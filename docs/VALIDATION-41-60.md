# Validación de incrementos 41 a 60

[Documentación](README.md) · [Inicio](../README.md)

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

## Comparación directa con FlexSim 2026

El 13 de diciembre de 2026 se ejecutaron dos copias de `Auditoria-Recursos.fsm` con FlexScript externo y se leyeron los tres proyectos locales desde Simulador.Sample. Se mantuvo intacto el modelo original (SHA-256 `81BFA735DBA8034339D322D091729D846C20A010D79FAEDF67C5E3F2B87CCE67`). Se usó la [interfaz de ejecución externa de FlexSim](https://docs.flexsim.com/en/22.1/Reference/DeveloperAdvancedUser/ControllingFlexSimExternally/ControllingFlexSimExternally.html).

En ambas herramientas se configuraron llegadas fijas desde cero, capacidad uno, sin preparación, transporte ni calentamiento. Se observó el intervalo [0, 90) s. En FlexSim se detuvo el avance por eventos cuando una fuente auxiliar ajena a las ramas medidas alcanzó los 90 s. Las llegadas siguientes de las fuentes medidas se aplazaron fuera de la ventana. Se registraron los cambios de contador al avanzar cada evento. Varias filas del mismo instante corresponden a eventos simultáneos.

| Proyecto local | Llegadas (s) | Salidas en ambos (s) | Permanencia media (s) | Contenido medio | Utilización |
|---|---|---|---:|---:|---:|
| [Processor](../samples/projects/contraste-1.sim.json) | 0, 30, 60 | 10, 40, 70 | 10 | 0,333333 | 33,33 % |
| [MultiProcessor, dos etapas de 10 s](../samples/projects/contraste-2.sim.json) | 0, 30, 60 | 20, 50, 80 | 20 | 0,666667 | 66,67 % |
| [Queue y Processor](../samples/projects/contraste-3.sim.json) | 0, 5, 10, 15, 20, 25 | 10, 20, 30, 40, 50, 60 | 22,5 | 1,5 | 66,67 % |

La utilización se calculó con el tiempo de proceso acumulado en FlexSim (30, 60 y 60 s) sobre 90 s. En el tercer caso, la cola registró 12,5 s de espera y 0,833333 piezas en promedio. Se sumaron los valores de cola y máquina para comparar el sistema completo. Los tres proyectos terminaron sin pendientes. Las pruebas de motor en `IncrementAcceptanceTests` comprueban las salidas y las medias de estas configuraciones. La coincidencia a la precisión indicada solo abarca estos escenarios deterministas.

Evidencia de FlexSim para las [salidas de una y dos etapas](benchmarks/flexsim-stats-events.csv), sus [estadísticas](benchmarks/flexsim-stats-metrics.csv), los [eventos con cola](benchmarks/flexsim-queue-events.csv) y las [estadísticas con cola](benchmarks/flexsim-queue-metrics.csv).

## Rendimiento del editor tras la optimización

Medianas de tres armados completos por vista antes y después en el mismo equipo, con la prueba de memoria independiente activa. Base `bf47756`. Se mantuvieron la resolución, 120 objetos, 100 conexiones y el refresco después de cada operación.

| Vista | Antes (ms) | Después (ms) | Reducción |
|---|---|---|---|
| 2D | 3104,95 / 3044,38 / 2866,63 | 2580,90 / 2517,20 / 2653,69 | 15,2 % |
| 3D | 5152,03 / 4359,85 / 5188,36 | 3822,14 / 4044,29 / 4225,97 | 21,5 % |

El plano conserva un dibujo por equipo estático mientras coincidan el objeto, su rectángulo, la escala y el tema. La escena reutiliza grupos de hasta 16 equipos sin cambios y conserva la asociación de geometrías para selección. Se descartó una caché adicional de reglas y cuadrícula (mediana 2637,56 ms). Estas cifras miden edición, sin extrapolar a fotogramas por segundo o a velocidad del motor.

## Duración y reproducción

Para comprobar la memoria durante 24 horas reales, ejecutar el benchmark con `--soak 86400` y conservar su salida CSV. Mantiene una sola red, añade mil piezas por ciclo y duerme un segundo entre ciclos. Comprueba conservación, agenda y permanencia, y anota memoria privada, administrada y residente cada 60 ciclos. Solo la fila final OK confirma el fin de la corrida. Hay que revisar la tendencia de memoria aparte. No mide la memoria del editor WPF.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Verify.ps1
./scripts/Measure.ps1 -Scenario calendar -Repetitions 3
./scripts/Measure.ps1 -Scenario line -Repetitions 3
./scripts/Measure-PlantEditing.ps1 -Vista 2D -Repeticiones 3
./scripts/Measure-PlantEditing.ps1 -Vista 3D -Repeticiones 3
dotnet run --no-build -c Release --project benchmarks/Simulador.Benchmarks -- --soak 86400 > memory.csv
```
