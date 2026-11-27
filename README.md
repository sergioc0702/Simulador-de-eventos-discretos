# Simulador

Primer incremento de un simulador de eventos discretos para una futura planta 2D.
Este incremento es una biblioteca ejecutable mediante pruebas y un benchmark de consola;
todavía no contiene máquinas, editor, animación ni instalador.

## Ejecutar las comprobaciones

Requiere el SDK .NET indicado en `global.json` y acceso a NuGet para la primera restauración.
Se preparó una instalación local en `../../work/dotnet`, sin modificar PATH ni instalar globalmente.
Los scripts la usan si existe; al mover el repositorio, usan `dotnet` del PATH.

Desde esta carpeta, en PowerShell:

```powershell
./scripts/Verify.ps1
./scripts/Measure.ps1 -Repetitions 5
```

Con el SDK disponible en PATH también puedes usar:

```powershell
dotnet build Simulador.slnx -c Release
dotnet test tests/Simulador.Engine.Tests -c Release
dotnet run --project benchmarks/Simulador.Benchmarks -c Release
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
| `Simulador.Model` | Límite para definiciones de modelos; vacío hasta implementar elementos reales. |
| `Simulador.Engine` | Reloj, calendario, ejecución y protección ante fallos. |
| `Simulador.Engine.Tests` | Pruebas del comportamiento público, sin mocks. |
| `Simulador.Benchmarks` | Carga fija y mediciones reproducibles, sin interfaz. |

No se han creado módulos Application, Infrastructure o Desktop vacíos. Se incorporarán cuando
tengan trabajo real. El motor usa únicamente la biblioteca estándar de .NET; xUnit es dependencia
de pruebas. Consulta `docs/ARCHITECTURE.md` y `docs/DEVELOPMENT.md`.

## Siguiente incremento

Implementar generador, cola, máquina y salida sobre este calendario. La aceptación será una línea
con llegadas en 0, 10, 20 y 30 segundos, proceso de 4 y horizonte 40: cuatro salidas,
espera cero y utilización del 40 %. No se ha implementado todavía.
