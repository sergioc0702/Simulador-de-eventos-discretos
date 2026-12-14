# SIMETRA Education

<!-- impeccable:product-schema 1 -->

## Platform

Aplicación de escritorio para Windows x64. La interfaz está en español.

## Stack

C#, .NET 10 y WPF. El motor se ejecuta localmente y se puede utilizar desde una aplicación de consola. Consulta la [arquitectura](docs/ARCHITECTURE.md).

## Users

Estudiantes que aprenden a modelar y docentes que preparan ejercicios reproducibles de simulación de eventos discretos.

## Product Purpose

Permitir que una clase formule una hipótesis, construya un modelo, ejecute escenarios y explique sus resultados. La [práctica inicial](docs/CLASSROOM.md) compara dos tiempos de servicio con las mismas llegadas.

## Operating Context

Sesiones educativas en equipos de capacidades gráficas distintas. La aplicación conserva el mismo modelo en las vistas 2D y 3D. La distribución para Windows x64 incluye el runtime de .NET 10.

## Capabilities and Constraints

Biblioteca de 33 tipos de objetos, edición, ejecución por eventos, recursos, transporte, estadísticas, experimentos y proyectos JSON. La escala práctica depende de la planta y del equipo. El alcance de las comparaciones externas se limita a los escenarios documentados.

## Evidence on Hand

- [Auditoría funcional](docs/AUDIT-RC1.1.md)
- [Comparación con SimPy, FlexSim y teoría de colas](docs/VALIDATION-RC1.2.md)
- [Mediciones de fluidez](docs/VALIDATION-RC1.3.md)

## Product Principles

- Mantener visibles las acciones de construir, simular y analizar.
- Separar la definición del modelo, la corrida, los archivos y la interfaz.
- Proteger el trabajo del estudiante y explicar cómo resolver errores.
- Comprobar las estadísticas con ejercicios reproducibles.

## Open Decisions

La [hoja de ruta](docs/ROADMAP.md) reserva la aceptación con estudiantes y en otro equipo para la RC1.5. La RC1.4 sigue siendo una candidata sin firma digital.
