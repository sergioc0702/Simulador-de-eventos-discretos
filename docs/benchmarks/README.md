# Línea base del calendario

Los hashes identifican los binarios medidos. El SDK incorpora la revisión Git en la versión
informativa: recompilar después de un commit puede cambiar un hash aunque no cambie el código
del motor. Las referencias históricas no se sobrescriben para forzar coincidencias con compilaciones nuevas.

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

## Línea de producción, incremento 2

Datos en `production-line-baseline.json`, con hashes de los binarios medidos. La línea base del
calendario anterior se conserva como registro histórico del incremento 1 (commit f61eeff);
no se exige que sus hashes coincidan con los del motor ampliado.

Mismo equipo y runtime. Cinco procesos Release, cada uno con calentamiento de 10.000 entidades
y fase medida de un millón de entidades: intervalo 1 s, proceso 0,5 s, horizonte 1.000.000 s.
Se verifican un millón de salidas, dos millones de eventos y ninguna entidad o evento pendiente.

| Medida L1 | Resultado |
|---|---:|
| Tiempo mediano | 296,30 ms |
| Tiempo mínimo–máximo | 289,89–306,81 ms |
| Mayor pico working set de proceso observado | 26.525.696 bytes (25,30 MiB) |
| Asignaciones durante preparación | 768 bytes por proceso |
| Asignaciones durante fase medida, incluida instrumentación | 232 bytes por proceso |

La carga L1 mantiene una población activa pequeña y como máximo dos eventos pendientes. Que un
millón de entidades pasen por la línea no significa un millón de entidades simultáneas. Una cola
congestionada consume memoria proporcional a quienes esperan; L1 no mide ese caso ni la futura UI.

Reproducir con `./scripts/Measure.ps1 -Scenario line -Repetitions 5`.

## Motor de redes, incremento 3

Se conserva la medición anterior como referencia histórica; el adaptador ahora utiliza NetworkRun.
Datos actuales: `network-line-baseline.json` (L1) y `bounded-line-baseline.json` (BL1). Mismo equipo,
runtime y esquema de cinco procesos con calentamiento, Release, sin renderizado ni trazas.

| Medida | L1, cola ilimitada | BL1, cola de capacidad 1 y contrapresión |
|---|---:|---:|
| Entidades completadas | 1.000.000 | 1.000.000 |
| Eventos de calendario | 2.000.000 | 2.000.000 |
| Tiempo mediano | 650,73 ms | 561,25 ms |
| Tiempo mínimo–máximo | 623,18–710,78 ms | 500,68–615,59 ms |
| Mayor pico working set observado | 28.139.520 bytes (26,84 MiB) | 28.094.464 bytes (26,79 MiB) |
| Asignaciones de preparación | 5.656 bytes | 5.656 bytes |
| Asignaciones durante fase medida, incluida instrumentación | 504 bytes | 504 bytes |

L1 conserva las verificaciones anteriores. BL1 usa intervalo cero, servicio 0,5 y como máximo tres
entidades simultáneas: fuente retenida, cola y máquina. Comprueba un millón de salidas, ninguna
entidad pendiente, utilización 0,5, espera media de cola 0,5−0,5/N y permanencia 1,5−1,5/N.

La capa general de rutas/notificaciones añade coste respecto al motor fijo del incremento 2:
no se presenta como una mejora de velocidad. Estas corridas no son un experimento aislado de CPU,
pero permiten registrar el coste y detectar regresiones. El almacenamiento sigue dependiendo de
entidades activas y nodos, sin asignaciones proporcionales a cada entidad completada en estas cargas.
No se ha medido todavía el futuro editor. No introducir un segundo motor rápido que duplique reglas
para recuperar tiempo sin antes perfilar el núcleo común.

Reproducir BL1: `./scripts/Measure.ps1 -Scenario bounded -Repetitions 5`.

## Estadísticas por eventos, incremento 4

Datos: `statistics-line-baseline.json` y `statistics-bounded-baseline.json`. Se repiten L1/BL1,
cinco procesos Release por caso, con calentamiento, un millón de entidades y dos millones de eventos.
Se verifican además contenido medio/máximo, producción, inactividad y banderas de validez.

| Medida | L1 | BL1 |
|---|---:|---:|
| Tiempo mediano | 960,17 ms | 961,39 ms |
| Tiempo mínimo–máximo | 847,06–1.020,25 ms | 945,81–1.008,79 ms |
| Mayor pico working set observado | 28.631.040 bytes (27,30 MiB) | 29.155.328 bytes (27,80 MiB) |
| Asignaciones de preparación | 6.136 bytes | 6.136 bytes |
| Asignaciones durante fase medida, incluida instrumentación | 504 bytes | 504 bytes |
| WIP medio medido | ≈0,500000000002 | 1,4999985 |
| Cola media medida | 0 | 0,4999995 |

Las estadísticas añaden CPU y almacenamiento fijo por nodo respecto al incremento 3. No se afirma
una mejora de velocidad: se conserva la serie histórica y el coste explícito. La fase medida
mantiene 504 bytes de asignación total, incluida instrumentación; no son 504 objetos
ni bytes por entidad. No se guarda el historial de un millón de entidades.

El pequeño error de redondeo de L1 se verifica con tolerancia absoluta 1e-9; no se exige igualdad
exacta de acumulaciones double de un millón de cambios. En estas cargas el WIP es acotado; no se
extrapola a un millón de entidades vivas simultáneas ni a la memoria del futuro editor.
