# Simulador

Simulador de eventos discretos para una futura planta 2D. Incluye calendario y una primera línea
generador → cola FIFO → máquina → salida, ejecutable mediante un ejemplo de consola y pruebas.
Todavía no contiene editor, animación ni instalador.

## Ejecutar las comprobaciones

Requiere el SDK .NET indicado en `global.json` y acceso a NuGet para la primera restauración.
Se preparó una instalación local en `../../work/dotnet`, sin modificar PATH ni instalar globalmente.
Los scripts la usan si existe; al mover el repositorio, usan `dotnet` del PATH.

Desde esta carpeta, en PowerShell:

```powershell
./scripts/Verify.ps1
./scripts/Run-Example.ps1
./scripts/Measure.ps1 -Repetitions 5
./scripts/Measure.ps1 -Scenario line -Repetitions 5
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
| `Simulador.Model` | Definición inmutable de generador, cola, máquina, salida y línea. |
| `Simulador.Engine` | Reloj, calendario, ejecución y protección ante fallos. |
| `Simulador.Engine.Tests` | Pruebas del comportamiento público, sin mocks. |
| `Simulador.Benchmarks` | Carga fija y mediciones reproducibles, sin interfaz. |
| `Simulador.Sample` | Ejemplo de consola con resultados verificables. |

No se han creado módulos Application, Infrastructure o Desktop vacíos. Se incorporarán cuando
tengan trabajo real. El motor usa únicamente la biblioteca estándar de .NET; xUnit es dependencia
de pruebas. Consulta `docs/ARCHITECTURE.md` y `docs/DEVELOPMENT.md`.

## Línea básica disponible

`ProductionLineDefinition` combina cuatro definiciones inmutables. `ProductionLineRun` crea
estado propio y usa el calendario existente. Admite Step, RunUntil, cancelación y GetSnapshot.
No expone el calendario interno: el consumidor no puede alterar el reloj a espaldas de la línea.

La línea de referencia tiene llegadas en 0, 10, 20 y 30 segundos, proceso de 4 y horizonte 40:
cuatro salidas, espera cero, permanencia media de 4 y utilización del 40 %. Ejecuta Run-Example.ps1
para verla. Los tiempos son constantes, la cola es ilimitada y el procesador atiende una entidad
a la vez. Terminar servicio tiene precedencia sobre nuevas llegadas en el mismo instante.

Las medias de espera y permanencia incluyen solo entidades completadas. La utilización incluye
servicio parcial hasta el reloj actual e inactividad desde t=0. La instantánea conserva contadores
y solo los identificadores actual y último completado; no guarda un historial de entidades.
Consulta `docs/PRODUCTION-LINE.md` para los contratos y limitaciones.

## Siguiente incremento

Capacidades finitas, bloqueo y reglas de enrutamiento. No se han implementado todavía.
