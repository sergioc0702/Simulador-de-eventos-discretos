# Simulador

Simulador de eventos discretos con un primer editor de planta 2D para Windows. Incluye calendario y una primera línea
generador → cola → máquina → salida y redes con capacidad, bloqueo y rutas, ejecutables por consola.
El editor permite crear, mover, conectar y configurar elementos, ejecutar y consultar resultados.
Incluye deshacer/rehacer de hasta 100 pasos, selección múltiple y copiar/pegar grupos.
Todavía no contiene animación de entidades ni instalador.

## Abrir el editor

En Windows, haz doble clic en `Abrir-Simulador.cmd`. La versión portátil ya está preparada en este equipo.
Para ejecutar desde el código, usa `scripts/Run-Desktop.ps1` desde PowerShell; utiliza el SDK local.
También puedes abrir `artifacts/desktop-history/Simulador.Desktop.exe` si se ha publicado la versión portátil.
Guía de uso, alcance y decisiones: `docs/EDITOR.md`.
Para reconstruir la versión portátil: `./scripts/Publish-Desktop.ps1`.

## Ejecutar las comprobaciones

Requiere el SDK .NET indicado en `global.json` y acceso a NuGet para la primera restauración.
Los scripts usan una instalación local en `../../work/dotnet` si existe; si no, el `dotnet` del PATH
(el SDK 10.0.404 está instalado en el sistema).

Desde esta carpeta, en PowerShell:

```powershell
./scripts/Verify.ps1
./scripts/Run-Example.ps1
./scripts/Run-Example.ps1 -Scenario network
./scripts/Run-Example.ps1 -Scenario stochastic
./scripts/Run-Example.ps1 -Scenario persistence
./scripts/Open-Project.ps1 -Path samples/projects/reference.sim.json
./scripts/Measure.ps1 -Repetitions 5
./scripts/Measure.ps1 -Scenario line -Repetitions 5
./scripts/Measure.ps1 -Scenario bounded -Repetitions 5
./scripts/Measure-Editor.ps1 -Repetitions 5
```

Con el SDK disponible en PATH también puedes usar:

```powershell
dotnet build Simulador.slnx -c Release
dotnet test tests/Simulador.Engine.Tests -c Release
dotnet run --project benchmarks/Simulador.Benchmarks -c Release
dotnet run --project samples/Simulador.Sample -c Release
```

`Measure.ps1` escribe resultados JSON en `artifacts/`, fuera del control de versiones.
Una medición de referencia revisada se conserva en `docs/benchmarks/`.

## API mínima

```csharp
using Simulador.Engine;

var simulation = new Simulation();
simulation.Schedule(1, current =>
{
    Console.WriteLine(current.Now);
    current.Schedule(2, _ => Console.WriteLine("Segundo evento"));
});

simulation.RunUntil(2); // Ejecuta t=1. Conserva el evento t=2.
simulation.Step();      // Ejecuta t=2.
```

`Schedule` recibe tiempo absoluto en segundos y prioridad opcional: números menores primero.
`Step` ejecuta como máximo un evento. `RunUntil(T)` procesa tiempos menores que T y avanza a T
si termina normalmente. Devuelve el número de eventos ejecutados en esa invocación.

La cancelación mediante `CancellationToken` lanza `OperationCanceledException` entre eventos;
conserva el reloj y el calendario para continuar con un token nuevo. No interrumpe un callback
en ejecución. Un callback que falla deja la corrida inutilizable porque podría haber mutado
parcialmente el modelo. `ProcessedCount` cuenta solo callbacks terminados correctamente.

Cada corrida tiene un único propietario: no se permite acceso concurrente al motor ni ejecución
recursiva. Otro hilo sí puede solicitar cancelación a través del token. En el incremento de
escritorio, la interfaz enviará comandos al propietario del motor y recibirá instantáneas.

## Estructura

| Proyecto | Responsabilidad |
|---|---|
| `Simulador.Model` | Definiciones inmutables de elementos, redes y rutas; validación. |
| `Simulador.Engine` | Calendario y estados por corrida; transferencias, bloqueo y selección de destinos. |
| `Simulador.Application` | Proyecto, configuración de ejecución, contrato de almacenamiento y coordinación. |
| `Simulador.Infrastructure` | Formato JSON versionado, validación de archivos y guardado por temporal/reemplazo. |
| `Simulador.Desktop` | Interfaz WPF, plano 2D, propiedades, comandos y resultados. |
| `Simulador.Application.Tests` | Edición, entradas numéricas y ejecución independiente de la interfaz. |
| `Simulador.Desktop.Tests` | Coherencia de edición, selección y resultados en Windows. |
| `Simulador.Engine.Tests` | Pruebas del comportamiento público, sin mocks. |
| `Simulador.Persistence.Tests` | Formato, reproducción, errores de E/S, cancelación e integridad de archivos. |
| `Simulador.Benchmarks` | Carga fija y mediciones reproducibles, sin interfaz. |
| `Simulador.Editor.Benchmarks` | Edición de grupos sobre 5.000 nodos, sin interfaz ni corrida. |
| `Simulador.Sample` | Ejemplo de consola con resultados verificables. |

Application e Infrastructure se incorporaron con responsabilidades reales de proyectos/archivos;
Desktop utiliza esos contratos y no modifica el motor. El motor usa únicamente la biblioteca estándar de .NET; xUnit es dependencia
de pruebas. Consulta `docs/ARCHITECTURE.md` y `docs/DEVELOPMENT.md`.

## Línea básica disponible

Una línea es una `NetworkDefinition` de cuatro nodos (entrada → cola → máquina → salida) ejecutada
con `NetworkRun`, el mismo motor de las redes generales. `NetworkRun` crea estado propio y usa el
calendario existente. Admite Step, RunUntil, cancelación y GetSnapshot. No expone el calendario
interno: el consumidor no puede alterar el reloj a espaldas del modelo. El adaptador histórico
`ProductionLineRun` ya no forma parte del producto; queda en `tests/Shared` como utilidad de pruebas.
La línea de referencia tiene llegadas en 0, 10, 20 y 30 segundos, proceso de 4 y horizonte 40:
cuatro salidas, espera cero, permanencia media de 4 y utilización del 40 %. Ejecuta Run-Example.ps1
para verla. La cola es ilimitada por defecto y el procesador atiende una entidad a la vez.
El intervalo entre llegadas y el tiempo de proceso son distribuciones: constante, uniforme,
exponencial, triangular, normal truncada en 0 o empírica (valores con peso). Cada entrada y cada
máquina tienen su propio flujo aleatorio, así que cambiar el servicio no cambia las llegadas.
`Run-Example.ps1 -Scenario stochastic` compara una cola M/M/1 con la teoría. Terminar servicio tiene precedencia sobre nuevas llegadas en el mismo instante.

Las medias de espera y permanencia incluyen solo entidades completadas. La utilización incluye
servicio parcial hasta el reloj actual e inactividad desde t=0. La instantánea conserva contadores
y solo los identificadores actual y último completado; no guarda un historial de entidades.
Consulta `docs/PRODUCTION-LINE.md` para la referencia inicial y `docs/NETWORK.md` para el motor actual.

## Redes y bloqueo disponibles

`NetworkDefinition` permite conectar múltiples fuentes, colas, máquinas y salidas. `QueueDefinition`
acepta capacidad positiva o null para ilimitada, y disciplina FIFO/prioridad. Una máquina terminada
conserva la entidad cuando el destino está lleno. La fuente bloqueada retiene una entidad y pausa
las llegadas; el siguiente intervalo empieza al liberarla. No se descartan entidades.

Rutas disponibles: destino fijo, alternancia entre disponibles, cola disponible más corta y pesos
con semilla reproducible. Los resultados separan trabajo y bloqueo; IsStalled informa de entidades
retenidas sin eventos futuros. Las restricciones y la semántica están en `docs/NETWORK.md`.

## Estadísticas disponibles

Los ejemplos muestran contenido medio y máximo por nodo, WIP global, producción por segundo y
permanencia. También se miden tiempos de cola vacía/llena y servicio/bloqueo/inactividad de máquinas,
sin guardar historial ni muestrear periódicamente. Las medias por entidad incluyen solo completadas;
los promedios temporales también incluyen las pendientes. Ver `docs/STATISTICS.md`.

## Proyectos disponibles

Se escriben proyectos JSON v4 y se leen v1 a v4 con nombre, red y configuración de corrida (semilla, horizonte
y límites). V2 añade posiciones visuales, independientes de la simulación. La carga conserva orden y parámetros, valida antes de devolver el proyecto y crea
corridas nuevas. El guardado utiliza un temporal en la misma carpeta y reemplaza al final; un fallo
previo conserva el archivo anterior. Ver `docs/PERSISTENCE.md` para formato y garantías.

El ejemplo incluido es `samples/projects/reference.sim.json`. Run-Example con Scenario persistence
guarda una copia en artifacts, la reabre y comprueba que reproduce los resultados originales.

## Siguiente incremento

Añadir controles de visualización de la corrida: pausa, continuar y avance por eventos. La animación,
los experimentos, el calentamiento y los checkpoints se incorporarán en etapas posteriores.
La hoja de ruta y las entregas pendientes están en `docs/ROADMAP.md`.
