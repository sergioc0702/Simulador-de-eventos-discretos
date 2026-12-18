# Compilar y probar SIMETRA Education

[Inicio](../README.md) · [Documentación](README.md) · [Instalador](SIMETRA-RC1.4.md)

Elige esta guía si descargaste el código de GitHub. Si ya tienes el instalador, sigue la [guía para Windows](SIMETRA-RC1.4.md). Los comandos parten de la raíz del repositorio una vez descargado.

## Instalación desde el código fuente

### 1. Preparar Windows

La publicación incluida en los scripts genera una aplicación para **Windows x64**. El desarrollo
y las pruebas de escritorio se realizan en Windows.

Instala el **SDK de .NET 10 para Windows x64**. El repositorio solicita **10.0.404** en
[`global.json`](../global.json) y permite revisiones posteriores de la misma banda 10.0.4xx mediante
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

## Generar el instalador de la candidata

En PowerShell de Windows x64, con .NET Framework 4.8, ejecuta el siguiente comando.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Build-Installer.ps1
```

El script genera `artifacts/Simetra-Setup-RC1.5.2.exe` y prueba instalación y retirada en una carpeta temporal. Consulta los [requisitos y límites del instalador](SIMETRA-RC1.4.md).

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
