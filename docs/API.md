# Motor de simulación en C#

[Documentación](README.md) · [Compilación](BUILD.md) · [Arquitectura](ARCHITECTURE.md)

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

`NetworkDefinition` permite conectar múltiples fuentes, colas, máquinas y salidas.
Las colas admiten FIFO, LIFO, prioridad, orden aleatorio y orden por atributo. Una vez formado
un grupo, las nuevas llegadas respetan su orden aunque el destino esté bloqueado.
La entrada puede esperar a que salga el grupo anterior o continuar generando llegadas independientes.

Hay diez reglas de salida. Puedes elegir un destino fijo, alternar, buscar la cola más corta,
usar pesos, tipo, atributo o expresión, elegir el primer destino libre, sortear entre los libres
o separar piezas y original. Consulta [Redes y bloqueo](NETWORK.md).

## Estadísticas disponibles

**Analizar** reúne producción, permanencia, esperas, contenido, utilización y comparación de
escenarios. En el Gantt de una máquina de un puesto puedes consultar los tiempos por etapa.
Si dos escenarios comparten semillas y el pareo es incompleto, se muestra la diferencia de
medias sin intervalo de confianza. Con semillas disjuntas se usa Welch cuando hay datos
suficientes. Consulta [Estadísticas](STATISTICS.md).

## Proyectos disponibles

La numeración de las entregas y la del formato de archivo son independientes. La RC1.4 admite hasta la **versión 33 del JSON** para personas y fluidos. Las estaciones de manipulación requieren la 32. Los tableros avanzados requieren la 31, las unidades la 30 y el tablero básico la 29. Las reglas de asignación requieren la 28. Separar destinos requiere la 27. Las opciones avanzadas de producción
de la 0.2 requieren la versión 26 cuando se usan. Consulta [Persistencia](PERSISTENCE.md).

Se escriben proyectos JSON con la versión mínima que conserva sus funciones y se leen las versiones
anteriores admitidas, con nombre, red y configuración de corrida (semilla, horizonte y límites).
Las posiciones pueden afectar los tiempos de desplazamiento si el modelo usa distancias de la planta. La carga conserva orden y parámetros, valida antes de devolver el proyecto y crea
corridas nuevas. El guardado utiliza un temporal en la misma carpeta y reemplaza al final; un fallo
previo conserva el archivo anterior. Ver `docs/PERSISTENCE.md` para formato y garantías.

El ejemplo incluido es `samples/projects/reference.sim.json`. Run-Example con Scenario persistence
guarda una copia en artifacts, la reabre y comprueba que reproduce los resultados originales.
