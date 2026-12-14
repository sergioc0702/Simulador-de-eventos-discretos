# SIMETRA Education

**Versión candidata 1.0.0-RC1.4** · En validación antes del lanzamiento estable.

![SIMETRA Education · Simula. Analiza. Optimiza.](docs/brand/Banner.png)

Simulador de eventos discretos para Windows, desarrollado en C# y WPF sobre .NET 10.
Permite construir plantas en 2D y 3D, configurar sus equipos, simular el movimiento
de piezas y comparar resultados. La interfaz organiza el trabajo en **Construir**, **Simulación**
y **Analizar**.

Consulta la [validación de los incrementos 41 a 60](docs/VALIDATION-41-60.md) para reproducir los ensayos y abrir los modelos de contraste de una etapa, dos etapas y una cola con seis llegadas.

## 1.0.0-RC1.4 · SIMETRA Education

Consulta la [guía de instalación y desinstalación](docs/SIMETRA-RC1.4.md) para Windows x64. La candidata incluye cuatro ejercicios de referencia. El manual del editor sigue disponible en [docs/EDITOR.md](docs/EDITOR.md).

## 1.0.0-RC1.3 · Fluidez en 2D y 3D

El plano reutiliza dibujos durante la edición. En equipos con capacidad gráfica limitada, la vista 3D ajusta automáticamente el detalle durante el movimiento. Consulta las [mediciones y sus límites](docs/VALIDATION-RC1.3.md).

## 1.0.0-RC1.2 · Casos para el aula

Abre los [cuatro ejercicios con resultados de referencia](docs/VALIDATION-RC1.2.md) desde Archivo → Abrir. Incluyen un autolavado, una ventanilla y dos configuraciones de personal. La guía explica cómo contrastar los resultados con SimPy, FlexSim y teoría de colas.

## 1.0.0-RC1.1 · Auditoría funcional

Esta candidata mejora los diagnósticos de conexiones, conserva los cambios de función de las estaciones y mantiene el formato de proyecto 33. Consulta el [informe funcional](docs/AUDIT-RC1.1.md) y la [planta de los 33 objetos](samples/projects/auditoria-33.sim.json).

## 0.9.9.2 · Tu primera simulación

Pulsa **Empezar guía** en la franja superior. En ocho pasos construirás una línea y verás cuántas piezas salen. Si prefieres explorar el ejemplo que ya está abierto, pulsa **Cerrar**. Puedes volver desde **Ayuda → Mi primera simulación**.

En **Archivo → Nuevo desde plantilla** encontrarás siete prácticas agrupadas por nivel. Consulta la [guía para estudiantes](docs/EDITOR.md#tu-primera-simulación) y las [mediciones de fluidez](docs/VALIDATION-0992.md).

## 0.9.9.1 · Validación de la planta completa

Para mostrar el movimiento en clase, selecciona **1×** o **2×** antes de ejecutar. Usa **Máxima** para obtener resultados pronto. A esa velocidad la planta se actualiza cada 200 ms.

En **Archivo → Abrir**, selecciona [Auditoría de los 33 objetos](samples/projects/auditoria-33.sim.json). Usa **Ajustar** y ejecuta a velocidad máxima. A los 5000 segundos se esperan **22 salidas**, cuatro viajes de transporte y cero entidades pendientes. El modelo reúne cinco circuitos independientes con unidades distintas. Consulta la [guía de validación](docs/VALIDATION-0991.md) para interpretar cada salida y repetir los ensayos.

## 0.9.9 · Búsqueda, rendimiento y compatibilidad

En **Construir**, busca por palabras en la biblioteca. Prueba `fluido tuberia`, `valve` o `robot`. **Enter** agrega el primer resultado y **Esc** borra el filtro. El inventario permite combinar el nombre del equipo con su identificador para localizarlo en la planta.

Esta entrega conserva el formato de proyecto hasta la versión 33. Consulta la [validación de la 0.9.9](docs/VALIDATION-099.md) para ver las mediciones por vista y el alcance de las pruebas.

## 0.9.8.2 · Personas y fluidos

Abre **Archivo → Nuevo desde plantilla** y elige **Personas en una senda** o **Tanque y válvula**. Ejecuta a velocidad **1×** y selecciona la senda o el tanque para ver su ocupación.

- [Personas en una senda](samples/projects/personas.sim.json) muestra 16 personas que recorren 10 m a 1,25 m/s. El trayecto sin bloqueos dura 8 s.
- [Tanque y válvula](samples/projects/fluidos.sim.json) recibe 16 L. El tanque admite 6 L, la válvula tarda 2 s por litro y la tubería añade 6 s de recorrido. Marca **Válvula cerrada** antes de ejecutar para observar cómo se llena el tanque.

Cada entidad representa una persona o un litro. Consulta los [supuestos y límites del modelo](docs/EDITOR.md#personas-y-fluidos).

## 0.9.8.1 · Robot industrial, puente grúa y elevador

Abre **Archivo → Nuevo desde plantilla → Robot, puente grúa y elevador**. En **3D**, elige velocidad **1×** y pulsa **Ejecutar** para ver los tres mecanismos. La [línea de ejemplo](samples/projects/manipulacion.sim.json) entrega las piezas a los 22, 34 y 46 segundos. Para construir otra línea, busca **Manipulación** en la biblioteca.

Las tres estaciones trabajan en una posición fija con una pieza por ciclo. El recorrido local se representa en la vista 3D. El tiempo de traslado se configura en el inspector y se mantiene al mover un equipo en el plano.

## Novedades de la 0.9.8

Desde **Construir → Editar → Preferencias** elige el tema claro, oscuro o del sistema, el tamaño del texto, la cuadrícula 2D y el fondo 3D. Puedes recordar los paneles y elegir la velocidad inicial. Los ajustes son locales y se guardan al pulsar **Aplicar**. Consulta el [manual](docs/EDITOR.md).

## Novedades de la 0.9.7

Abre **Simulación → Tablero** y pulsa **+** para elegir Producción, Recursos, Cuellos de botella o un tablero en blanco. Cada pestaña guarda sus tarjetas con el proyecto. Selecciona un equipo en la planta para añadir un indicador y elige una presentación compatible. El menú **⋯** de la tarjeta exporta una imagen PNG y el del tablero genera un informe HTML independiente.

## Novedades de la 0.9.6.1

Abre **Configuración → Corrida** y elige segundos, minutos, horas o días. Para una máquina concreta, selecciona **Tiempo en → Minutos** y escribe `5` en **Tiempo de proceso**. El mismo campo admite `5 min` o `00:05:00`. Cambiar de unidad conserva la duración. Puedes mostrar el reloj como **HH:MM:SS**.

Consulta el [manual del editor](docs/EDITOR.md) para conocer los formatos y las excepciones.

## Novedades de la 0.9.6

Pulsa **↗** en la cabecera de **Biblioteca y Modelo**, **Propiedades** o **Configuración** para mover ese panel a una ventana independiente. **↙** o cerrar la ventana lo devuelve a su lugar. La distribución inicial se mantiene y **Vista → Restablecer distribución** reúne todos los paneles.

## Novedades de la 0.9.5

En **Construir → 3D**, arrastra cualquiera de los 33 objetos desde la biblioteca hasta el suelo. La miniatura anticipa dónde se colocará. Usa **Mover 3D** para corregir su posición y **Conectar** para ver las flechas de las rutas y elegir origen y destino. Pulsa **Esc** para salir de Conectar. Los cambios y el historial se comparten con el plano 2D.

## Novedades de la 0.9.4

El inspector se adapta a los 33 objetos de la biblioteca. En **Construir**, selecciona un objeto para editar los ajustes básicos. **Más opciones** muestra las pestañas completas y **Volver a lo básico** recupera la vista sencilla. Haz doble clic en el plano o en la vista 3D para ampliar el editor. Cambiar de pestaña conserva los valores pendientes.

En **Simulación**, activa **Ficha** y selecciona un objeto para consultar las mediciones de la primera réplica. Despliega **Más indicadores** para consultar las tasas y los promedios adicionales. El [manual del editor](docs/EDITOR.md) explica qué muestra cada pestaña.

## Novedades de la 0.9.3

**Construir → Biblioteca** presenta miniaturas generadas con los modelos de la planta. Los 33 objetos tienen una representación propia. La entrada usa una tolva, la cola una mesa de rodillos, la máquina una cabina con panel de control y la salida un palé de cajas. En 3D, el contorno turquesa identifica el equipo seleccionado.

## Ventana principal de la 0.9.2

La barra superior muestra el nombre del proyecto y el estado de guardado. Los siete menús siguen disponibles al cambiar de modo. Abre **Datos → Tablas** para editar datos, **Análisis → Tablero de indicadores** para ver las tarjetas o **Ayuda → Atajos de teclado** para consultar los controles. En ventanas estrechas, Archivo y Editar conservan las acciones que se ocultan en la barra.

## Tema industrial de la 0.9.1

El nuevo tema industrial usa azul petróleo en la cabecera y turquesa en las selecciones. Los iconos vectoriales acompañan las acciones de archivo, edición y simulación. Se mantienen los atajos y la distribución de los paneles. El [sistema visual](DESIGN.md) describe los colores y componentes.

## Validación de la 0.9

En **Construir → Diagnóstico**, revisa qué equipos quedan fuera del recorrido de las piezas.
El panel señala los puertos pendientes y, al completarlos, comprueba si cada equipo se puede
alcanzar desde una entrada y tiene un camino a una salida. Usa **Ir al elemento** para localizarlo.

Las tarjetas de planta y el tablero calculan las estadísticas de los equipos solicitados.
Consulta las [pruebas de validación y rendimiento](docs/DEVELOPMENT.md).

## Editor y recuperación de la 0.8

En **Construir → Archivo → Nuevo desde plantilla** puedes empezar con una línea de producción,
dos variantes de cola o tres máquinas con un operario compartido. Para alinear o distribuir
varios equipos, usa **Editar → Organizar selección**.

Cada 30 segundos el editor comprueba si hay cambios y guarda una copia local cuando está libre
y el proyecto es válido. Tras un cierre inesperado, usa **Archivo → Recuperar copia**.
Consulta el [manual del editor](docs/EDITOR.md) para conocer los límites de la recuperación.

## Tablero de la 0.7

En **Simulación → Tablero**, selecciona la salida y usa **Añadir** para incluir **Piezas recibidas**
y **Tasa acumulada por hora**. Puedes combinar tarjetas de varios equipos, cambiar sus títulos
y ordenarlas. Al guardar el proyecto se conservan el tablero y los indicadores fijados en la planta.
Cada corrida empieza con las mediciones en blanco.

## Indicadores sobre la planta

**Simulación → Indicadores** muestra estadísticas sobre los objetos en 2D y 3D.
Selecciona un equipo y pulsa **Fijar** para conservar su tarjeta al elegir otro. Las tarjetas
siguen a la planta al cambiar de vista y se reinician con la corrida. Consulta el [manual del editor](docs/EDITOR.md).

Prueba la [línea de referencia](samples/projects/reference.sim.json) con sus valores originales.
Al terminar los 40 segundos, la salida habrá recibido 4 piezas, equivalentes a **360 por hora**.
La máquina tendrá **40 % de utilización**. Selecciónala y pulsa **Ver Gantt** para examinar
sus intervalos de actividad.

La siguiente entrega propuesta es la 0.9.8.2, dedicada a personas y fluidos.

## Operarios y recursos desde la 0.5

Los grupos fijos y móviles pueden atender solicitudes por prioridad. Las máquinas y sus etapas
pueden pedir operarios con distinta urgencia. Los recursos compartidos admiten tres reglas de
asignación. Consulta la ocupación, los operarios asignados y las solicitudes pendientes en
**Simulación → Diagnóstico → Recursos**.

Abre [Tres máquinas y un operario](samples/projects/prioridad-operarios.sim.json) y avanza
tres eventos con **Paso**. En el segundo 2, la máquina «inicio» ocupa al único operario.
«urgente» pidió ayuda después de «normal», pero su prioridad −1 le da el siguiente turno.
Cambia el grupo «equipo» a **Orden de solicitud** y repite para comparar el orden.

## Puertos y conexiones desde la 0.4

Selecciona un equipo en 2D para ver los números de salida e ingreso. Pulsa una flecha para
editar su ruta o cambiar el orden de las conexiones. En **Simulación → Diagnóstico → Conexiones**
puedes consultar las entregas por ruta, ver desde cuándo espera cada salida y resaltar el
sentido de circulación en 2D o 3D.

Prueba el [ejemplo de espera circular](samples/projects/espera-circular.sim.json).
Al avanzar tres eventos, la primera máquina espera mientras la segunda trabaja.
Al terminar el cuarto evento las dos se esperan entre sí. El monitor identifica el ciclo
y quedan dos piezas pendientes. Consulta el [manual del editor](docs/EDITOR.md).

## Producción desde la 0.3

La 0.3 incorporó **colas por grupos, separación de piezas, procesamiento por lotes y etapas ordenables**.

[Instalación](#instalación-desde-el-código-fuente) · [Primer uso](#primer-uso) · [Actualizar](#actualizar-la-aplicación) · [Manual del editor](docs/EDITOR.md) · [Hoja de ruta](docs/ROADMAP.md)

### Qué objeto elegir

En **Construir → Biblioteca** puedes buscar y colocar 13 opciones de producción. La vista 3D
usa geometría propia para distinguir las estaciones por su forma. Se conserva el catálogo alternativo
de [Kenney Factory Kit](src/Simulador.Desktop/Models/CREDITOS.txt) con licencia CC0.

| Necesidad | Objeto | Qué configurar |
|---|---|---|
| Crear y retirar piezas | Entrada y Salida | Intervalos, grupos, tipos y total de llegadas en la entrada |
| Esperar antes de avanzar | Cola | Capacidad, orden, tamaño del grupo y plazo de liberación |
| Trabajar una pieza por puesto | Máquina y Procesador paralelo | Tiempo de servicio y puestos independientes |
| Procesar varias piezas juntas | Procesador por lotes | Tamaño y espera máxima antes de iniciar un ciclo incompleto |
| Ejecutar operaciones consecutivas | Multiprocesador | Proceso base, orden de etapas, tiempos y equipos |
| Armar o dividir un producto | Ensambladora y Separadora | Receta por origen y tipo, transformación o copias |
| Conservar las piezas dentro de una caja | Empacadora y Desempacadora | Contenedor, extracción parcial, orden y destino de la caja |
| Distribuir el flujo | Inspector de calidad y Clasificador | Pesos de aprobación, rechazo y reproceso o rutas por tipo |

La cola libera piezas hacia el siguiente equipo según su capacidad. El procesador por lotes
atiende al grupo en un ciclo compartido.

## Instalación desde el código fuente

### 1. Preparar Windows

La publicación incluida en los scripts genera una aplicación para **Windows x64**. El desarrollo
y las pruebas de escritorio se realizan en Windows.

Instala el **SDK de .NET 10 para Windows x64**. El repositorio solicita **10.0.404** en
[`global.json`](global.json) y permite revisiones posteriores de la misma banda 10.0.4xx mediante
`latestPatch`. Elige el SDK correspondiente en la página oficial de descarga.
[Descargar .NET 10](https://dotnet.microsoft.com/es-es/download/dotnet/10.0).

Abre una ventana nueva de PowerShell después de instalarlo y comprueba los SDK disponibles.

```powershell
dotnet --list-sdks
```

Para obtener el código puedes usar Git o descargar el ZIP del repositorio. La primera compilación
y publicación requieren conexión a Internet para restaurar las dependencias de compilación y
pruebas y los componentes de .NET necesarios para la versión portátil.

### 2. Obtener el proyecto

Con Git instalado, ejecuta en PowerShell desde la carpeta donde quieras guardar el proyecto.

```powershell
git clone https://github.com/sergioc0702/Simulador-de-eventos-discretos.git Simulador
Set-Location .\Simulador
```

También puedes descargar el código con **Code → Download ZIP** en GitHub, extraerlo y abrir
PowerShell en la carpeta extraída. Debe contener `Simulador.slnx`, `global.json` y `scripts`.
Ejecuta los siguientes comandos desde esa carpeta.

### 3. Generar la aplicación portátil

```powershell
dotnet --version
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Publish-Desktop.ps1
```

El primer comando comprueba que el SDK seleccionado es compatible con el proyecto. El segundo
compila la aplicación en modo Release y genera la carpeta `artifacts/desktop-history`.
Espera a que termine correctamente.

### 4. Abrir el simulador

Haz doble clic en **`Abrir-Simulador.cmd`**, situado en la raíz del proyecto, o ejecútalo desde
PowerShell.

```powershell
.\Abrir-Simulador.cmd
```

El lanzador abre `artifacts/desktop-history/Simulador.Desktop.exe`. También puedes abrir ese
ejecutable directamente.

## Ejecutar una copia portátil en otro equipo

Una vez generada la aplicación, copia o comprime **todo el contenido** de
`artifacts/desktop-history`. En el otro equipo Windows x64, extrae la carpeta completa en una
ubicación donde puedas escribir y abre `Simulador.Desktop.exe`.

La publicación incluye el runtime de .NET. En el equipo de destino basta con conservar juntos el
ejecutable, sus bibliotecas y las carpetas generadas. Puedes crear un acceso directo al ejecutable
desde el Explorador de archivos.

El ZIP de código fuente de GitHub contiene los archivos para compilar. La carpeta portátil se
genera al ejecutar el paso de publicación anterior.

## Primer uso

1. En **Construir**, abre **Archivo → Abrir** y selecciona
   [`samples/projects/reference.sim.json`](samples/projects/reference.sim.json).
2. Revisa la línea de entrada, cola, máquina y salida. Abre **Propiedades** para configurar un
   equipo o **Configuración** para cambiar el horizonte y la semilla de la corrida.
3. Pulsa **Ejecutar**. Puedes pausar, continuar o avanzar un evento con **Paso**.
4. Abre **Analizar** para consultar resultados y guardar el informe.
5. Usa **Guardar como** para conservar tu propio proyecto en una carpeta de tu elección.

El ejemplo de referencia termina con cuatro salidas, espera media cero y permanencia media de
cuatro segundos. La [guía del editor](docs/EDITOR.md) describe los paneles, los equipos y las
opciones de simulación.

### Prueba de la 0.3

Puedes abrir los dos proyectos desde **Archivo → Abrir** o reproducir los pasos siguientes.

| Proyecto de ejemplo | Salidas a los 40 s | Pendientes | Permanencia media |
|---|---:|---:|---:|
| [Grupo de tres sin plazo](samples/projects/ejemplo-cola-0.sim.json) | 3 | 1 | 18 s |
| [Grupo de tres con plazo de 5 s](samples/projects/ejemplo-cola-5.sim.json) | 4 | 0 | 9 s |

En el primer caso el simulador indica estancamiento porque la última pieza espera un grupo que
ya no puede completarse. La permanencia media solo incluye las piezas terminadas.

1. Abre una copia de la línea de referencia. Conserva las llegadas en los segundos 0, 10, 20 y 30,
   el servicio de 4 segundos y el horizonte de 40 segundos.
2. Selecciona la cola, conserva FIFO y fija el tamaño de grupo en **3**. Deja el plazo vacío,
   aplica los cambios y ejecuta desde el inicio.
3. Comprueba **3 salidas**. El grupo se libera en el segundo 20 y las piezas terminan en
   los segundos 24, 28 y 32. La cuarta pieza queda en la cola.
4. Fija el plazo de la cola en **5 segundos** y reinicia. Cada pieza sale de la cola antes
   de la siguiente llegada. La última termina en el segundo 39 y obtienes **4 salidas**.

## Actualizar la aplicación

En una copia obtenida con Git y con los cambios propios guardados, actualiza el código.

```powershell
git pull --ff-only
```

Cierra el simulador antes de volver a publicar.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Publish-Desktop.ps1
```

Si utilizas el ZIP, extrae la versión nueva en otra carpeta y repite los pasos de publicación.
Guarda tus proyectos en una ubicación propia para poder abrirlos desde la versión actualizada.

## Solución de problemas de instalación

| Situación | Cómo resolverla |
|---|---|
| PowerShell indica que no encuentra `dotnet`. | Instala el SDK y abre una ventana nueva de PowerShell. Comprueba `dotnet --list-sdks`. |
| Aparece un mensaje de SDK incompatible o de `global.json`. | Instala el SDK 10.0.404 o una revisión posterior de 10.0.4xx y ejecuta `dotnet --version` desde la raíz del proyecto. |
| `Abrir-Simulador.cmd` pide publicar primero. | Ejecuta `scripts/Publish-Desktop.ps1` con el comando del paso 3 y espera a que finalice correctamente. |
| Se bloquea la ejecución de un script de PowerShell. | Usa los comandos completos de esta guía con `-NoProfile -ExecutionPolicy Bypass -File`. |
| Falla la restauración de dependencias. | Comprueba la conexión a Internet y el acceso a NuGet desde tu red. Vuelve a ejecutar la publicación y revisa el primer error mostrado. |
| La publicación no puede reemplazar un archivo. | Cierra las instancias del simulador que usen esa carpeta y vuelve a publicar. |
| La copia portátil pide una biblioteca o archivo faltante. | Vuelve a extraer o copiar la carpeta completa de publicación y ejecuta la aplicación desde ella. |

Si la aplicación no consigue arrancar, revisa `artifacts/desktop-startup-error.txt` en la carpeta
de trabajo, si se ha generado, para consultar el detalle del error.

## Ejecutar desde el código

Para trabajar en el proyecto, también puedes compilar y abrir el editor directamente.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Desktop.ps1
```

## Ejecutar las comprobaciones

Requiere el SDK .NET indicado en `global.json` y acceso a NuGet para la primera restauración.
Los scripts resuelven `../../../work/dotnet/dotnet.exe` desde la carpeta `scripts` si existe;
en caso contrario usan el `dotnet` disponible en PATH.

Desde esta carpeta, en PowerShell:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Verify.ps1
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

`NetworkDefinition` permite conectar múltiples fuentes, colas, máquinas y salidas.
Las colas admiten FIFO, LIFO, prioridad, orden aleatorio y orden por atributo. Una vez formado
un grupo, las nuevas llegadas respetan su orden aunque el destino esté bloqueado.
La entrada puede esperar a que salga el grupo anterior o continuar generando llegadas independientes.

Hay diez reglas de salida. Puedes elegir un destino fijo, alternar, buscar la cola más corta,
usar pesos, tipo, atributo o expresión, elegir el primer destino libre, sortear entre los libres
o separar piezas y original. Consulta [Redes y bloqueo](docs/NETWORK.md).

## Estadísticas disponibles

**Analizar** reúne producción, permanencia, esperas, contenido, utilización y comparación de
escenarios. En el Gantt de una máquina de un puesto puedes consultar los tiempos por etapa.
Si dos escenarios comparten semillas y el pareo es incompleto, se muestra la diferencia de
medias sin intervalo de confianza. Con semillas disjuntas se usa Welch cuando hay datos
suficientes. Consulta [Estadísticas](docs/STATISTICS.md).

## Proyectos disponibles

La numeración de las entregas y la del formato de archivo son independientes. La 0.9.8.2 admite hasta la **versión 33 del JSON** para personas y fluidos. Las estaciones de manipulación requieren la 32. Los tableros avanzados requieren la 31, las unidades la 30 y el tablero básico la 29. Las reglas de asignación requieren la 28. Separar destinos requiere la 27. Las opciones avanzadas de producción
de la 0.2 requieren la versión 26 cuando se usan. Consulta [Persistencia](docs/PERSISTENCE.md).

Se escriben proyectos JSON con la versión mínima que conserva sus funciones y se leen las versiones
anteriores admitidas, con nombre, red y configuración de corrida (semilla, horizonte y límites).
Las posiciones visuales son independientes de la simulación. La carga conserva orden y parámetros, valida antes de devolver el proyecto y crea
corridas nuevas. El guardado utiliza un temporal en la misma carpeta y reemplaza al final; un fallo
previo conserva el archivo anterior. Ver `docs/PERSISTENCE.md` para formato y garantías.

El ejemplo incluido es `samples/projects/reference.sim.json`. Run-Example con Scenario persistence
guarda una copia en artifacts, la reabre y comprueba que reproduce los resultados originales.

## Hoja de ruta

Consulta las funciones disponibles y las entregas pendientes en [docs/ROADMAP.md](docs/ROADMAP.md).
