# 0.9.9.1 · Auditoría de integración

[Documentación](README.md) · [Inicio](../README.md)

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

## Fluidez para clases

Se usó la plantilla Personas en una senda a 1× durante seis segundos en una ventana de 1000 × 620. Se descartaron los primeros 750 ms. En 2D se varió el zoom de forma continua y en 3D se giró la cámara. Se contó cada instante de composición de WPF y, por separado, los instantes con un tiempo de movimiento distinto. El percentil 95 indica el intervalo que no supera el 95 % de los cambios. Una pausa de más de 50 ms se cuenta una vez, sea cual sea su duración.

| Vista | Composición/s | Cambios de movimiento/s | Intervalo p95 | Máximo | Pausas > 50 ms |
|---|---:|---:|---:|---:|---:|
| 2D inicial | 55,1 | 28,4 | 54,5 ms | 77,0 ms | 21 |
| 2D actual | 55,7 | 51,7 | 39,7 ms | 53,4 ms | 3 |
| 3D inicial | 58,5 | 29,5 | 47,8 ms | 51,2 ms | 1 |
| 3D actual | 58,3 | 55,8 | 27,6 ms | 41,4 ms | 0 |

El motor apunta a 60 actualizaciones por segundo a velocidad fija. La vista recoge la última imagen disponible al componer, y las tablas y los comandos se refrescan cada 200 ms. Esta medición local de WPF no cuenta los fotogramas físicos del monitor ni garantiza el mismo rendimiento con otras plantas.

Para repetir la medición desde PowerShell, deja la ventana visible durante la prueba.

```powershell
$env:SIMULADOR_MEDICION = "$PWD/fluidez.txt"
try {
    dotnet test tests/Simulador.Desktop.Tests -c Release --filter FullyQualifiedName~ClassroomMotion
} finally {
    Remove-Item Env:SIMULADOR_MEDICION
}
```

## Ensayo prolongado retirado

Se detuvo por decisión de alcance. La última muestra completa registró 545 segundos, 1 080 000 eventos y 540 000 salidas en estado RUN. El ensayo no concluyó y se retiró como requisito de distribución educativa.
