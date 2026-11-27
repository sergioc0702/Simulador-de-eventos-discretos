# Línea base del calendario

Medición realizada el 27 de noviembre de 2026 sobre AMD Ryzen 5 5500U, 12 procesadores lógicos,
16.456.007.680 bytes de RAM física, Windows x64 y .NET 10.0.15, SDK 10.0.404.
Datos completos y hashes del motor y benchmark: `calendar-baseline.json`.

Cinco procesos independientes, cada uno con calentamiento de 20.000 eventos y fase medida de
1.000.000 eventos completados, manteniendo 10.000 pendientes. Compilación Release, sin interfaz,
sin aleatoriedad y sin trazas.

| Medida | Resultado |
|---|---:|
| Tiempo mediano | 446,50 ms |
| Tiempo mínimo–máximo | 368,99–540,33 ms |
| Rendimiento mediano | 2.239.664 eventos/s |
| Mayor pico working set de proceso observado | 27.844.608 bytes (26,55 MiB) |
| Memoria privada final, mínimo–máximo | 9.265.152–9.310.208 bytes |
| Asignaciones durante preparación del calendario | 1.048.904 bytes por proceso |
| Asignaciones de fase medida, incluida instrumentación | 232 bytes por proceso |
| Colecciones GC durante fase medida | 0 en las cinco ejecuciones |

El pico working set pertenece a toda la vida del proceso, incluido arranque y calentamiento.
No es pico de memoria privada. Las asignaciones del hilo no representan memoria total del proceso.
El calendario conserva capacidad de su cola; memoria privada o residente no equivale a bytes vivos.

Este benchmark mide únicamente el planificador. No prueba rendimiento de máquinas, entidades
físicas, WPF, bandas o gráficos, ni permite una comparación directa con FlexSim.
No añadir umbrales rígidos de velocidad a los tests. Para comparar cambios, usar la misma carga,
máquina y configuración, conservar los JSON y considerar la variabilidad entre repeticiones.

Reproducir desde la raíz con `./scripts/Measure.ps1 -Repetitions 5`.
