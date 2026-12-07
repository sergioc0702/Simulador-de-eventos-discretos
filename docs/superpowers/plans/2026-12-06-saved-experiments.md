# Incremento 50 · Experimentos guardados

Diseño en [Experimentos guardados](../specs/2026-12-06-saved-experiments-design.md). Ejecutar las tareas en orden, con las pruebas primero. Correr `scripts/Verify.ps1` antes de cada commit.

### Tarea 1: diseño, historial y formato

- [x] Escribir y ver fallar las pruebas de guardado, reproducción tras editar el proyecto, valores ausentes, historial y control de versión.
- [x] Agregar los registros de diseño y filas en Application, el historial y el formato v14 en Infrastructure.
- [x] Pasar las pruebas dirigidas y Verify con cero advertencias. Hacer el commit de la tarea.

### Tarea 2: búsqueda y restricciones

- [x] Escribir y ver fallar las pruebas de candidatos sin rejilla, enteros, orden determinista y combinaciones fuera de límites.
- [x] Compartir la evaluación entre los dos modos y aplicar las restricciones al seleccionar y comparar resultados.
- [x] Pasar las pruebas dirigidas y Verify con cero advertencias. Hacer el commit de la tarea.

### Tarea 3: acceso desde el escritorio

- [x] Escribir y ver fallar las pruebas de flujos de escritorio para guardar y repetir diseños y configurar restricciones.
- [x] Agregar la pestaña de experimentos, los controles del optimizador y el estado de las combinaciones.
- [x] Pasar las pruebas dirigidas y Verify con cero advertencias. Hacer el commit de la tarea.

### Tarea 4: manuales e integración

- [x] Actualizar el manual, la hoja de ruta y el registro de desarrollo, y verificar el flujo de escritorio.
- [x] Revisar el cambio, pasar Verify y hacer el commit.
- [x] Aplicar la coordinación con Verify y Compare-L1. Adelantar programa-flexsim si pasa el umbral.

## Notas de ejecución

Se parte de programa-flexsim en `8cb6e99`. El diseño general del programa asigna al 50 la reproducción de experimentos y la búsqueda sin rejilla con restricciones. Los mecanismos de variantes, ejecución y medición existentes sirven como base.

La revisión detectó que mostrar solo las réplicas dejaba el detalle del diseño inaccesible y que la búsqueda por patrones podía detenerse antes de alcanzar un límite cercano. Se agregaron vistas de elementos y series al panel propio, y la búsqueda prioriza la proximidad al límite entre combinaciones con el mismo número de incumplimientos. La columna de medidas propias agrupa valores con su nombre y muestra «sin valor» si falta alguno.

Verify aprobó 1602 pruebas con cero advertencias. Compare-L1 pasó en 15 pares con +1,6 % de razón pareada y medianas de 1 407 941 y 1 445 418 eventos/s. `programa-flexsim` avanzó a `c122bd4`.
