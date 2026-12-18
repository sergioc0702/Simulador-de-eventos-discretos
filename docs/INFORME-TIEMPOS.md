# Informe de pruebas · Unidades de tiempo en SIMETRA Education

**Objetivo.** Verificar que elegir otra unidad conserva la duración de los procesos y distinguir este cambio de una modificación de capacidad productiva.

## Alcance y método

Se usó la versión de desarrollo basada en RC1.5.2 para Windows x64. La interfaz sustituye la etiqueta abreviada por Predeterminado y el nombre completo de la unidad. Se mantuvo el motor en segundos. Se probaron el selector de escritorio, una planta con 44 instancias de 33 tipos y un modelo educativo de panadería.

La jornada de ocho horas y el equipo de ocho trabajadores se inspiraron en [Mustika’s Bakery Project, PPB, página 7](https://www.ppbgroup.com/images/pages/investor-relations/investor_update/2006/ppb-investor-update-2006-2qtr.pdf#page=7). La disposición, los tiempos, las capacidades y los resultados son del ejercicio. La simulación representa una bandeja por minuto, semilla 42, inicio vacío y corte a los 28 800 segundos.

## Resultados del selector

Se tomó una duración exacta de 43 200 segundos para comprobar el campo de entrada. Por separado se cambió la unidad del horno de 900 segundos y se ejecutó cada turno. Se compararon los estados finales de los nodos con la corrida original.

| Opción | Lectura de 12 horas | Despachadas | Cola final |
|---|---:|---:|---:|
| Predeterminado (segundos) | 43 200 | 392 | 14 |
| Segundos | 43 200 | 392 | 14 |
| Minutos | 720 | 392 | 14 |
| Horas | 12 | 392 | 14 |
| Días | 0,5 | 392 | 14 |

La etiqueta heredada se actualizó al cambiar la unidad global entre segundos, minutos, horas y días. El reloj 01:30:00 produjo 5400 segundos. En la planta de referencia se probaron las cuatro unidades explícitas en las 44 instancias, con aplicación, deshacer, rehacer, autoguardado y recuperación. Las cuatro ejecuciones recuperadas conservaron las 22 salidas y los estados finales de los nodos.

## Contraste de producción

Se modificó únicamente el tiempo de Empacar. Al bajar de 62 a 50 segundos, la producción subió de 392 a 405 bandejas, un 3,32 %. La cola al cierre pasó de 14 a cero. A las cuatro horas se habían despachado 160 y 165 respectivamente. La utilización de Empacar en el turno bajó del 85,01 % al 70,85 %. Con menos tiempo por bandeja, la estación pudo atender más unidades y quedar libre durante más tiempo.

## Conclusión y límites

Las cinco selecciones conservaron el resultado del caso de prueba. Cambiar la duración de empaque sí modificó el flujo. Este turno determinista permite comprobar la aritmética y practicar con los controles. Para estimar el rendimiento de una panadería real habría que medir sus tiempos y validar la variabilidad entre jornadas.

La verificación general en Release aprobó 2119 pruebas sin errores ni advertencias. Para repetirla, ejecutar scripts/Verify.ps1. Las comprobaciones específicas están en TimeUnitChangesConvertDraftsAndKeepExplicitDurations, EachInstanceSurvivesInspectorEditUndoAndRedo y BakeryShiftKeepsOutputAcrossOvenUnits.
