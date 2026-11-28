# Incremento 5: proyectos JSON versionados

## Usar los proyectos

Desde la raíz del repositorio, PowerShell:

```powershell
./scripts/Run-Example.ps1 -Scenario persistence
./scripts/Open-Project.ps1 -Path samples/projects/reference.sim.json
```

El primer comando guarda `artifacts/reference.sim.json`, lo abre y compara configuración/resultados
con una corrida original. El segundo abre el ejemplo incluido y ejecuta hasta su horizonte. La
referencia produce cuatro salidas, permanencia media 4 s y WIP medio 0,4 al horizonte de 40 s.
La ruta de Open-Project se interpreta respecto al directorio desde el que se invoca el script.

El proyecto guarda nombre, red, orden de nodos/rutas, tiempos, capacidades, prioridades, pesos,
semilla, horizonte y límites del motor. Abrirlo crea una definición inmutable; CreateRun crea
estado nuevo, con reloj cero y sus propios generadores aleatorios. Se preserva la reproducción
del modelo con la misma versión del motor/runtime, semilla y orden declarado.

## Formatos v1 y v2

Desde el incremento 6 el escritor genera v2. El lector mantiene v1 y v2. V2 exige el array `layout`
(puede estar vacío), con entradas `{nodeId,x,y}` de coordenadas visuales finitas entre 0 y 1.000.000.
Se rechazan identificadores repetidos o ajenos a la red. Se permite guardar posiciones solo de una
parte de los nodos; el editor completa las ausentes. V1 no admite layout y continúa leyéndose
sin pérdida de parámetros. El ejemplo histórico incluido sigue siendo v1 para comprobar compatibilidad.

El ejemplo completo está en `samples/projects/reference.sim.json`. La envoltura tiene:

| Campo | Contenido |
|---|---|
| format | Literal exacto `simulador-project`. |
| version | Entero 1 o 2; el escritor genera 2. |
| name | Nombre no vacío del proyecto, Unicode. |
| run | horizon, seed, maxEventsAtSameTime, maxTransfersAtSameTime. |
| nodes | Array ordenado de nodos y su configuración. |

Los tiempos y el horizonte están en segundos. Horizon admite cero y debe ser finito/no negativo;
los límites son enteros positivos y seed es un entero con signo. Las cantidades de fuente son
enteros de 64 bits. Los identificadores se conservan exactamente y se comparan ordinalmente.

Cada nodo tiene id y kind. Los valores de kind son `source`, `queue`, `processor`, `sink`.
Cada fuente/cola/procesador lleva su configuración con el mismo nombre y routing. Una salida
solo lleva id/kind. Configuraciones ajenas al tipo deben estar ausentes o ser null.

- Source: firstArrivalTime, arrivalInterval, count, priority.
- Queue: capacity y discipline; capacity=null significa ilimitada y se escribe explícitamente.
  Capacidad finita positiva; discipline es `fifo` o `priority`.
- Processor: processingTime.
- Routing: rule y routes. rule es `fixed`, `roundRobin`, `shortestQueue` o `weighted`.
  Cada ruta lleva targetId y weight, preservados en su orden.

Las propiedades distinguen mayúsculas y minúsculas. Los valores enumerados son los literales
exactos anteriores: se rechazan enteros, cadenas numéricas, nombres combinados y variantes de
capitalización. Un conversor explícito evita la interpretación permisiva de enums de .NET.

Se escribe UTF-8 indentado y se acepta UTF-8 con BOM. El orden de propiedades no afecta la lectura,
pero el de nodos/rutas sí tiene significado. Se rechazan propiedades duplicadas/desconocidas,
obligatorias ausentes, null no permitido, tipos incorrectos, comentarios y comas finales. La
profundidad máxima del parser es 32; no hay un límite comercial de cantidad de nodos.

El lector valida primero la forma JSON, luego marcador/versión y finalmente la validez del modelo.
Una versión no admitida se rechaza; si su estructura también cambia puede fallar ya en la primera
etapa. No se migra ni se descarta información desconocida silenciosamente. Una evolución del
formato tendrá que incorporar un lector/migración explícitos y sus pruebas.

## Capas y contratos

- Model/Engine permanecen independientes de archivos y JSON, sin cambios en este incremento.
- Application define SimulationProject, RunSettings, IProjectStore, ProjectFormatException y
  ProjectService. Este último abre/guarda mediante el contrato y crea corridas con los parámetros.
- Infrastructure implementa el codec JSON y el almacén de archivos. Los tipos de documento y su
  mapeador están separados del dominio; el archivo no contiene nombres CLR, `$type` ni estado interno.
- La consola y Desktop componen los módulos sobre Application, manteniendo esa separación.

JsonProjectCodec trabaja con streams del llamador y los deja abiertos. WriteAsync escribe desde
la posición actual; el llamador controla truncado y flush. ReadAsync puede consumir bytes antes de
fallar. El codec evita crear una cadena gigante con todo el archivo; aun así, la definición y los
tipos temporales de documento requieren memoria O(nodos + rutas). La lectura valida completamente
antes de devolver un proyecto. Los codecs y el almacén no contienen una corrida activa.

## Integridad y cancelación

JsonProjectStore resuelve la ruta una vez y requiere que la carpeta padre exista. Crea un temporal
único en esa misma carpeta con CreateNew, valida/serializa, vacía buffers y solicita Flush(true).
Cierra el archivo y confirma mediante renombrado con reemplazo, sin truncar el destino en el sitio.
Un error previo conserva la versión anterior. Se limpia únicamente el temporal que esta operación
consiguió crear; una denegación de limpieza del sistema puede dejar ese temporal, sin ocultar el
error original. Las garantías finales del renombrado y su durabilidad dependen del sistema de archivos.

La cancelación es cooperativa: se comprueba antes de E/S, durante serialización/mapeo y justo antes
del commit. Después de ese último punto el guardado puede completarse. El flush final a disco es
síncrono; el futuro host de escritorio deberá ejecutar estas operaciones fuera del hilo visual.
El lector permite compartir borrado para que un renombrado pueda conservar una lectura consistente
del archivo anterior. En guardados concurrentes al mismo destino, el último commit válido gana;
no hay control de revisiones o fusión de cambios.

ProjectFormatException diferencia InvalidJson, UnsupportedVersion e InvalidProject, con JsonPath
cuando está disponible. IOException, UnauthorizedAccessException y cancelación mantienen su tipo;
no se disfrazan de proyecto corrupto. Guardar un objeto inválido desde código produce un error de
argumento. Las pruebas comprueban que se conserva el archivo anterior ante validación fallida,
cancelación previa y reemplazo denegado por un bloqueo de Windows.

## Evidencia y alcance

Se verifican las cuatro políticas, parámetros y orden, Unicode/BOM, reserialización determinista,
resultados completos antes/después de guardar, rechazo estricto de formas anidadas, E/S fallida y
cancelación durante lectura/escritura sin cerrar streams del llamador. Un modelo de 2.002 nodos
se guarda, se abre y completa una entidad. Los tests usan carpetas únicas y limpieza acotada.

El ejemplo guardado describe una simulación nueva. Checkpoints, entidades activas, resultados,
historiales y posiciones del futuro editor se incorporarán como capacidades separadas cuando
corresponda; no se infieren al abrir este formato. El siguiente incremento es el primer editor 2D.

Referencias de API: [opciones JSON estrictas y duplicados de .NET 10](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-10/libraries)
y [Flush a disco](https://learn.microsoft.com/en-us/dotnet/api/system.io.filestream.flush).
