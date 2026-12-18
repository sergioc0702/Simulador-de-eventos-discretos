# Arquitectura y decisiones

[Documentación](README.md) · [Inicio](../README.md)

[Abrir el mapa interactivo de SIMETRA](arquitectura.html)

Desde GitHub, descarga el HTML y ábrelo en un navegador. Funciona sin conexión.

- **Aplicación** muestra los cinco proyectos principales. Las flechas van del proyecto que declara una referencia hacia su dependencia.
- **Solución completa** añade las pruebas, las mediciones de rendimiento y el ejemplo. Las líneas naranjas salen de esos proyectos.
- **Archivos** muestra los archivos C# y XAML por carpeta. Las líneas indican pertenencia. Un archivo compartido puede aparecer en varios proyectos.

Haz doble clic en un proyecto o busca un archivo por nombre. Arrastra los nodos para reorganizarlos y usa la rueda para ampliar. **Presentar** oculta el panel y **Exportar SVG** guarda el diagrama completo de la vista elegida.

El mapa refleja las referencias directas declaradas en los proyectos de `Simulador.slnx`. No evalúa condiciones de MSBuild ni registra llamadas durante una simulación. Para actualizarlo tras cambiar proyectos o archivos, incorpora los archivos nuevos al índice de Git y ejecuta desde la raíz del repositorio lo siguiente.

```powershell
powershell -NoProfile -File scripts/Update-Architecture.ps1
python scripts/check-architecture.py
```

<details>
<summary>Contenido</summary>

- [Límites](#límites)
- [Diagnóstico de la corrida](#diagnóstico-de-la-corrida)
- [Contrato temporal](#contrato-temporal)
- [Ejecución, cancelación y fallos](#ejecución-cancelación-y-fallos)
- [Memoria y optimización](#memoria-y-optimización)
- [Medición B2](#medición-b2)
- [Referencias técnicas](#referencias-técnicas)

</details>

## Límites

Desktop depende de Application e Infrastructure. Infrastructure depende de Application y Model.
Application depende de Engine y Model. Engine depende de Model.
Model no depende de otros proyectos.
El motor no conoce archivos, ventanas, gráficos, SQL ni controles WPF. Ningún estado mutable es
global. Model contiene definiciones inmutables de línea, red, elementos y rutas.
SimulationOptions es configuración del motor, no del modelo.

Desde el incremento 3 solo hay un motor de flujo: NetworkRun. El antiguo adaptador ProductionLineRun
salió del producto y vive en tests/Shared/ProductionLineFixture.cs, enlazado solo en las pruebas del
motor y en los benchmarks. Model conserva SourceDefinition, QueueDefinition y ProcessorDefinition
en NodeSettings.cs porque los usan los nodos de red. Los estados de nodos
en Engine/Flow separan almacenamiento, procesamiento y selección de destinos. No hay dos algoritmos
de producción paralelos. Transferencias y notificaciones son iterativas y locales al grafo;
ver NETWORK.md para capacidades, contrapresión, arbitraje y protección de ciclos instantáneos.

El incremento 4 añade acumuladores pequeños en Engine/Statistics, actualizados por cambios de
contenido/estado. Las consultas incluyen el tramo hasta Now sin mutar. No hay muestreo, historial,
dependencias externas ni estado compartido. STATISTICS.md documenta la precisión y los contratos.

El incremento 5 incorpora Application para proyectos/configuración, IProjectStore y coordinación de
corridas. Infrastructure depende de Application/Model e implementa JSON/E/S; Engine y Model no conocen
esas capas. Los documentos de archivo tienen tipos/mapeo propios y literales explícitos. PERSISTENCE.md
documenta formato, integridad, errores y cancelación.

Application coordina proyectos y crea corridas; Infrastructure implementa su contrato de archivos.
Desktop envía comandos a EditorDocument y entrega una definición congelada a ProjectRunner.
El incremento 6 añade WPF, sin referencias desde Model/Engine hacia gráficos. ProjectRunner crea,
ejecuta y consulta el motor en un solo trabajador; Desktop recibe una instantánea al terminar.
Infrastructure se compone en el host: App.xaml.cs es la raíz de composición y crea
ProjectService(JsonProjectStore); MainWindow y MainViewModel lo reciben por constructor, de modo que
las pruebas pueden inyectar otro IProjectStore. Los tipos de edición/ejecución no conocen JSON ni WPF.
ProjectService solo abre y guarda: no entrega corridas mutables. Ejecutar es responsabilidad de
ProjectRunner, que devuelve un ExecutionResult con la instantánea final. Desde el incremento 20 la
ventana usa RunSession: avanza la réplica 1 por tramos de eventos (`NetworkRun.Advance`, que no
mueve el reloj) o de a un evento, publica una instantánea como mucho cada 200 ms y atiende la pausa
entre tramos; al horizonte delega en ProjectRunner las réplicas 2…n, de modo que el resultado es
idéntico al de correr de una vez. Con una velocidad elegida (incremento 21) la sesión corre cada
cuadro hasta inicio + velocidad × tiempo real y deja el reloj en ese instante con RunUntil: las
estadísticas se actualizan en los eventos y solo se leen en las instantáneas, así que mover el reloj
entre eventos no altera nada (lo comprueba una prueba). `NetworkRun.GetMotion()` da lo que se mueve
en ese instante (piezas en cintas, vehículos, avance de máquinas) y se publica junto a la instantánea.
Desde el incremento 28 ProjectRunner y RunSession detienen además el reloj en los 200 límites de la
serie (`SeriesRecorder`, sin eventos nuevos); `Application.Analysis` arma las tablas CSV y compara
escenarios sin conocer WPF ni el motor.
Desde el incremento 30 `PlantScene` (Application) describe la planta en 3D como cajas en metros
(`SceneObject`: qué es, dónde, cuánto mide, ángulo, rol, tipo de pieza y baliza) a partir del proyecto,
la instantánea y el movimiento, sin tipos de WPF; `Desktop/Rendering` la convierte en mallas
(`SceneModelBuilder`, una malla por material con el elemento de cada caja para la selección), lee
modelos OBJ (`ObjReader`, `ModelCatalog` con respaldo) y `PlantView3D` la muestra. Cambiar de dibujante
no toca la escena ni el motor.
ProjectLayout vive en Application porque la posición visual no afecta el modelo de simulación.
EditorHistory mantiene hasta 100 operaciones reversibles de edición (EditorChange), con revisiones
para identificar el punto guardado. Las entradas retienen solo posiciones y definiciones afectadas;
no proyectos completos ni instantáneas de corrida. La restauración reconstruye colecciones de la
definición actual, compartiendo definiciones inmutables no modificadas. El historial no se serializa.
El plano, inspector, comandos, diálogos y coordinación tienen archivos separados; ver EDITOR.md.
Las operaciones de grupo usan el mismo historial: NodeChange mezcla nodos por índices en una pasada,
MoveChange actualiza el layout una vez por grupo. EditorFragment conserva una selección inmutable con
rutas internas/posiciones relativas; Desktop retiene un solo fragmento como portapapeles interno.
ResultsViewModel presenta la última instantánea (métricas y filas) y MainViewModel solo le entrega
o limpia el resultado. MainViewModel.Editing agrupa selección/comandos de edición; GraphSurface.Input agrupa gestos y
captura de ratón, separado del dibujo. La selección FrozenSet pertenece a la vista y no al archivo.
El estado de ejecución y las semillas de rutas pertenecen a cada corrida. Engine/Randomness contiene
RandomStream (xoshiro256** sembrado con SplitMix64) y StreamSeed, que deriva un flujo por
(semilla maestra, Id de nodo, propósito). Los propósitos Arrival y Service quedan reservados para las
distribuciones, de modo que cada consumo tenga su propio flujo y no desplace los números de otro.
Distribution (Model) solo describe parámetros; DistributionSampler (Engine/Randomness) muestrea con
el RandomStream de cada nodo. Entrada usa el flujo Arrival y Máquina el flujo Service. Las constantes
toman un camino directo sin despacho ni consumo de números. Un retraso muestreado demasiado pequeño
para avanzar el reloj se redondea a Now; los constantes conservan la protección de AfterDelay.
En el escritorio, DistributionEditorViewModel edita una duración y lo usan Entrada y Máquina.

## Diagnóstico de la corrida

El calendario de una corrida observada asocia cada evento con su actividad y el elemento que
lo programó. Los metadatos usan la secuencia del calendario, sin alterar sus claves ni el
orden de ejecución. `RunRecording` guarda la bitácora acotada cuando se activa. `RunSession`
publica hasta 100 próximos eventos y una copia de la bitácora cuando queda detenida. Las
transferencias instantáneas siguen siendo parte del callback que las inicia.

Sin puntos de parada, `RunSession` usa el avance por tramos. Cuando hay puntos activos
evalúa después de cada evento y pausa antes del siguiente. Las condiciones se enlazan a
lecturas de estado y el analizador rechaza funciones aleatorias. Las réplicas automáticas
conservan el calendario sin inspección. Desktop usa copias publicadas y no consulta el
motor mientras está ejecutando.

## Contrato temporal

- `double` representa segundos. Se rechazan NaN, infinitos y tiempos anteriores al reloj.
- `Schedule(time, callback, priority)` utiliza tiempos absolutos. Se puede programar en Now.
- Orden lexicográfico `(time, priority, sequence)`: menor primero. Sequence es único por corrida.
- Un evento nuevo en Now compite por prioridad con los eventos que aún están pendientes.
  No puede retroceder a ejecutarse antes de un callback ya terminado.
- `RunUntil(T)` tiene horizonte exclusivo y al terminar normalmente establece Now=T incluso
  con el calendario vacío. Ejecutar de nuevo hasta T no procesa eventos en T.
- `Step()` ejecuta el siguiente evento aunque su tiempo coincida con el horizonte anterior.
- Si no hay eventos, Step devuelve false sin avanzar el reloj.
- Las sumas temporales futuras deberán validar resultados finitos mediante Schedule. Se usará
  igualdad exacta para eventos en el mismo instante; no se introduce un epsilon oculto.

Se usa PriorityQueue de .NET con clave compuesta porque por sí sola no garantiza FIFO en empates.
Enqueue/Dequeue tienen coste O(log n); Peek O(1). El almacenamiento crece con el máximo de
eventos pendientes. No hay objetos separados por evento: callback y clave se almacenan por valor
en la cola. Las capturas de lambdas del consumidor sí pueden asignar memoria.

## Ejecución, cancelación y fallos

Una instancia tiene un único propietario y no es thread-safe. Los callbacks son síncronos, breves,
y pueden programar eventos; no pueden llamar recursivamente Step o RunUntil.
La cancelación se comprueba antes de cada extracción y antes de avanzar al horizonte, nunca
dentro del callback. El consumidor puede continuar con otro token. La pausa usa este límite:
`Advance(horizonte, máximo)` ejecuta como mucho un número de eventos antes del horizonte sin mover
el reloj, y `NextEventTime` dice cuándo es el siguiente; no hace falta un segundo planificador.

Si falla un callback, se propaga la excepción original, Now queda en ese evento y IsFaulted pasa
a true. Ese evento se considera intentado, no completado: ProcessedCount no lo incluye.
No se intenta deshacer efectos ni continuar con estado parcialmente modificado. Consultar
contadores sigue permitido; Schedule, Step y RunUntil quedan bloqueados. Crear otra corrida
es la recuperación admitida.

La protección ante ausencia de avance cuenta eventos en un mismo instante a través de múltiples
llamadas. El límite predeterminado es 1.000.000, configurable y positivo. Superarlo genera
SimulationLimitExceededException y marca fallo antes de extraer el evento siguiente. El límite
puede señalar una carga legítima muy grande, por lo que el mensaje indica instante y umbral.

## Memoria y optimización

Se conserva el calendario pendiente y contadores, no una lista de eventos completados. Dequeue
libera referencias a callbacks terminados; el array interno puede conservar capacidad hasta
descartar la corrida. No se usa GC.Collect en el motor ni se prometen liberaciones instantáneas
de memoria residente. El benchmark usa GC explícito solo para establecer su línea base.

No se incorporan pools, paralelismo, unsafe, frameworks de mensajería ni un sistema de plugins.
Cualquier optimización adicional deberá acompañarse de perfil o benchmark antes/después y
pruebas que preserven el contrato.

## Medición B2

Proceso Release x64, calentamiento de 20.000 eventos, y calendario nuevo con 10.000 eventos en
t=0. Cada callback agenda el mismo delegado en Now+1. Horizonte exclusivo 100 segundos:
exactamente 1.000.000 callbacks completados y 10.000 pendientes al terminar. No hay entidades
físicas, aleatoriedad, gráficos ni trazas. Se realizan cinco procesos nuevos para evitar confundir
repeticiones con una misma instancia retenida.

Se registra tiempo, eventos/s, asignaciones en el hilo de ejecución, colecciones GC, memoria
privada inicial/final, working set inicial/final y pico working set de toda la vida del proceso.
Ese pico incluye calentamiento y arranque; no es pico de memoria privada. Las asignaciones de
fase incluyen la instrumentación ligera indicada en el código. Esto es una línea base del
calendario, no demuestra capacidad ni consumo del futuro editor y no compara con FlexSim.

El JSON registra sistema, CPU, RAM, runtime, SDK y hashes de ejecutable y motor. No imponer
umbrales de milisegundos en las pruebas unitarias: comparar resultados en condiciones equivalentes.

## Referencias técnicas

- [PriorityQueue y empates](https://learn.microsoft.com/en-us/dotnet/api/system.collections.generic.priorityqueue-2)
- [Instalación local de .NET](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-install-script)
- [Memoria privada](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.process.privatememorysize64)
- [Working set](https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.process.workingset64)
