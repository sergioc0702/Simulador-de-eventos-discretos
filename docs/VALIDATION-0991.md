# 0.9.9.1 · Auditoría de integración

## Línea de control

[Proyecto de prueba](../samples/projects/auditoria-33.sim.json) en formato 33, con 44 instancias de los 33 tipos y perfiles del catálogo. El horizonte es de 5000 s. La prueba `FullPlantAuditTests` crea los objetos mediante el editor, ejecuta la planta, abre el ejemplo y repite la ejecución tras guardar y leer de nuevo. Compara la secuencia de tiempos de terminación dentro de cada semilla (42, 7 y 2026).

| Circuito | Interacciones verificadas | Resultado |
|---|---|---|
| Producción | Cola, cambio de tipo, espera de pares, adquisición y liberación de recurso, máquina con operario, cinta, transporte por pasillo, almacén, paralelo, lote, etapas, robot, grúa, elevador, inspección y clasificación | 4 viajes, 4 salidas entre producción y rechazo, 0 por tipo alternativo |
| Ensamble | Dos entradas sincronizadas, ensamble por receta y separación | 4 en salida_4 |
| Empaque | Cuatro productos y dos cajas, empaque y desempaque | 6 en salida_5 |
| Personas | Llegadas y senda | 4 en salida_6 |
| Fluidos | Entrada, tanque, válvula y tubería | 4 en salida_7 |

Se verifican 22 terminaciones y cero entidades pendientes. La suma es una comprobación del motor. Los circuitos no comparten unidad física. Esta prueba cubre los 33 objetos en combinaciones concretas y deja fuera otras combinaciones posibles de parámetros y conexiones.

## Rendimiento 3D

Medición local con `scripts/Measure-PlantEditing.ps1 -Vista 3D -Repeticiones 3` durante el ensayo de continuidad. El armado incluye 120 equipos, 100 conexiones y los refrescos de WPF. Se acumulan vértices, índices y normales en listas y luego se crean las colecciones WPF en una sola operación. Durante la ejecución se comparan los objetos visibles y los movimientos de manipuladores antes de sustituir la geometría.

| Código | Tres tiempos en ms | Mediana en ms |
|---|---|---:|
| Base 5471105 | 3543,84 / 3114,13 / 3671,69 | 3543,84 |
| Colecciones por lotes | 3458,86 / 3415,88 / 3177,95 | 3415,88 |
| Versión final | 3416,78 / 3229,85 / 3360,82 | 3360,82 |

Reducción observada del 5,2 % frente a la base medida en esta sesión. Las muestras se solapan y la mediana final es similar a los 3343,87 ms de la sesión anterior. No se midieron FPS. La prueba de escritorio comprueba que entre los segundos 1 y 2 de una operación de 12 s se reutiliza la misma capa, que al llegar otra entidad cambia y que se restablece al reiniciar.

## Continuidad de 24 horas

En curso desde el 13 de diciembre de 2026 a las 12:57:47 de Bogotá. El proceso independiente ejecuta `Simulador.Benchmarks.exe --soak 86400`. Se registran eventos, salidas y memoria del motor. El proceso de informe espera la salida del ensayo y escribe el resumen en `artifacts/soak-0991/report.md`. Una interrupción del equipo puede dejar el registro incompleto.

Para revisar el registro después del ensayo se puede repetir `./scripts/Report-Endurance.ps1 -Csv artifacts/soak-0991/results.csv`. El informe exige la fila final OK, al menos 86400 s, el recuento creciente de salidas y dos eventos por salida en esta línea. El motor también verifica permanencia, trabajo pendiente y agenda. Hay que examinar las medias iniciales y finales, los máximos y la serie completa de memoria por separado. Este ensayo no cubre la interfaz WPF.
