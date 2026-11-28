# Arquitectura y decisiones

## Límites

Dependencias: Engine → Model; Application → Engine/Model; Infrastructure → Application/Model.
Tests de motor y benchmarks dependen de Engine; tests de persistencia dependen de Infrastructure.
Model no depende de otros proyectos.
El motor no conoce archivos, ventanas, gráficos, SQL ni controles WPF. Ningún estado mutable es
global. Model contiene definiciones inmutables de línea, red, elementos y rutas.
SimulationOptions es configuración del motor, no del modelo.

Desde el incremento 3, ProductionLineRun es un adaptador sobre NetworkRun. Los estados de nodos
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
Infrastructure se compone en el host; los tipos de edición/ejecución no conocen JSON ni WPF.
ProjectLayout vive en Application porque la posición visual no afecta el modelo de simulación.
EditorHistory mantiene hasta 100 operaciones reversibles de edición (EditorChange), con revisiones
para identificar el punto guardado. Las entradas retienen solo posiciones y definiciones afectadas;
no proyectos completos ni instantáneas de corrida. La restauración reconstruye colecciones de la
definición actual, compartiendo definiciones inmutables no modificadas. El historial no se serializa.
El plano, inspector, comandos, diálogos y coordinación tienen archivos separados; ver EDITOR.md.
Las operaciones de grupo usan el mismo historial: NodeChange mezcla nodos por índices en una pasada,
MoveChange actualiza el layout una vez por grupo. EditorFragment conserva una selección inmutable con
rutas internas/posiciones relativas; Desktop retiene un solo fragmento como portapapeles interno.
MainViewModel.Editing agrupa selección/comandos de edición; GraphSurface.Input agrupa gestos y
captura de ratón, separado del dibujo. La selección FrozenSet pertenece a la vista y no al archivo.
El estado de ejecución y las semillas de rutas pertenecen a cada corrida. Las distribuciones
de llegadas se incorporarán por separado, manteniendo determinista el calendario.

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
dentro del callback. El consumidor puede continuar con otro token. La pausa futura utilizará
este límite entre callbacks; no hace falta un segundo planificador.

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
