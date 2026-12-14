# SIMETRA Education

![SIMETRA Education · Simula. Analiza. Optimiza.](docs/brand/Banner.png)

**1.0.0-RC1.5.1 · Windows x64 · Interfaz en español**

SIMETRA permite construir una planta en 2D, observarla en 3D y medir cómo cambian las colas, la producción y el uso de recursos. Está pensado para clases de simulación de eventos discretos e ingeniería industrial.

La [auditoría de estabilidad](docs/STABILITY-RC1.5.1.md) incluye diez ejercicios reproducibles. Esta candidata todavía requiere validación con estudiantes y en otro equipo. Consulta la [hoja de ruta](docs/ROADMAP.md).

## Empieza aquí

| Si quieres… | Abre |
|---|---|
| Instalar o quitar la aplicación con el instalador | [Guía de Windows](docs/SIMETRA-RC1.4.md) |
| Ejecutar el código descargado de GitHub | [Compilación y versión portátil](docs/BUILD.md) |
| Aprender a construir y conectar una planta | [Manual del editor](docs/EDITOR.md) |
| Preparar una clase con ejercicios resueltos | [Prácticas de aula](docs/CLASSROOM.md) |
| Comprobar resultados o rendimiento | [Validación matemática](docs/VALIDATION-RC1.2.md) y [fluidez 2D y 3D](docs/VALIDATION-RC1.3.md) |
| Consultar el motor, los archivos o las versiones | [Índice de documentación](docs/README.md) |

## Primera simulación

1. Abre **Ayuda → Mi primera simulación** y pulsa **Empezar guía**.
2. Construye y conecta **Entrada → Cola → Máquina → Salida**.
3. Pulsa **Ejecutar**. Al cabo de 40 segundos simulados deberían haber salido cuatro piezas.
4. Cambia el tiempo de proceso de 4 a 12 segundos y repite. ¿Por qué ahora salen tres? [Ver el cálculo](docs/CLASSROOM.md).

## Ejecutar desde el repositorio

Desde la raíz, en PowerShell de Windows x64, con el [SDK de .NET 10 indicado en global.json](global.json), ejecuta el siguiente comando.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Desktop.ps1
```

El ZIP de código fuente no incluye ejecutables. Para crear el instalador local, sigue la [guía de compilación](docs/BUILD.md). Guarda tus proyectos como `.sim.json` en una carpeta propia.

## Qué puedes modelar

- **Construir** con 33 tipos de objetos, plantillas, rutas, lotes, tiempos y distribuciones.
- **Simular** líneas de producción, desplazamientos de personas, fluidos y recursos compartidos. Puedes pausar, avanzar por eventos e inspeccionar bloqueos.
- **Analizar** esperas, permanencia, utilización, réplicas y escenarios. Puedes exportar CSV e informes HTML.

Consulta el [historial de versiones](docs/CHANGELOG.md), la [hoja de ruta](docs/ROADMAP.md) y los [créditos de los modelos 3D](src/Simulador.Desktop/Models/CREDITOS.txt).
