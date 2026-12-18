# SIMETRA Education · 1.0.0-RC1.5.2

[Documentación](README.md) · [Inicio](../README.md)

Si descargaste el código fuente desde GitHub, sigue primero la [guía de compilación](BUILD.md). Esta guía presupone que ya tienes el instalador.

## Instalar en Windows x64

1. Guarda el archivo **Simetra-Setup-RC1.5.2.exe**. Esta candidata local aún no tiene firma digital. Windows puede mostrar una advertencia.
2. Abre el instalador y pulsa **Instalar**. Usa tu cuenta de Windows y el menú Inicio. El instalador necesita .NET Framework 4.8 y los accesos directos de Windows Script Host. La aplicación incluye el runtime de .NET 10.
3. Busca **SIMETRA Education RC1.5.2** en Inicio. Comprueba la versión en **Ayuda → Acerca de SIMETRA**.
4. Abre **Ayuda → Mi primera simulación** o usa **Archivo → Abrir** para cargar uno de los [cuatro ejercicios de referencia](VALIDATION-RC1.2.md) o de los [diez de estabilidad](STABILITY-RC1.5.1.md) de la carpeta siguiente.

```text
%LOCALAPPDATA%\Programs\SIMETRA Education RC1.5.2\Ejercicios
```

## Abrir y guardar

Guarda tus trabajos en Documentos. **Guardar como** propone la extensión .simetra. Abre estos archivos con doble clic después de instalar. Si Windows ya tiene otra aplicación seleccionada, usa **Abrir con → SIMETRA** o **Archivo → Abrir**. La versión portátil permite abrir archivos desde el menú sin registrar asociaciones.

**Guardar** conserva el nombre de un proyecto anterior. Los proyectos .sim.json se mantienen compatibles. Las preferencias y la recuperación siguen en %LOCALAPPDATA%\Simulador.

## Desinstalar

Cierra SIMETRA y busca **SIMETRA Education RC1.5.2** en **Configuración → Aplicaciones → Aplicaciones instaladas**. Pulsa **Desinstalar**. La retirada compara el contenido de los archivos instalados con el paquete y conserva los archivos modificados y los proyectos añadidos. Si quedaron archivos, guárdalos en otra carpeta antes de volver a instalar. También puedes ejecutar Desinstalar.exe en la carpeta de instalación. Es una copia del paquete y puede quedar temporalmente en la carpeta temporal de Windows al terminar.

## Preparar el paquete

Desde la raíz, en Windows x64 con el SDK del proyecto y .NET Framework 4.8, ejecuta lo siguiente.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Build-Installer.ps1
```

Se genera `artifacts/Simetra-Setup-RC1.5.2.exe` y se indica la ruta de la versión portátil. Conserva completa la carpeta portátil. El ensayo automático usa una carpeta temporal para instalar, comprobar los accesos de Inicio y escritorio y el registro en una clave temporal, rechazar una segunda instalación y desinstalar conservando un proyecto de prueba. No modifica el menú Inicio del usuario durante el ensayo. Falta comprobar el proceso interactivo en un segundo equipo.

## Recursos visuales

Se conservaron los siete PNG originales de SIMETRA proporcionados por el usuario en `src/Simulador.Desktop/Brand` y `docs/brand`. El icono ICO combina diez tamaños de 16 a 256 px. La pantalla de inicio muestra la zona central del arte y la versión del ensamblado. El banner original hace referencia a la versión objetivo 1.0.0. La versión actual sigue siendo candidata.
