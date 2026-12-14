# 0.9.9.2 · Primera simulación

[Documentación](README.md) · [Inicio](../README.md)

## Recorrido guiado

La prueba recorre la guía completa, deshace y rehace la entrada, valida las conexiones y comprueba cuatro salidas. También comprueba la cancelación al cambiar de proyecto, el mensaje de planta vacía y la recuperación después de conectar manualmente dos objetos incorrectos. Se revisaron las capturas del ejecutable con las opciones `--capture-welcome` y `--capture-lesson-compact` en ventanas de 1360 × 820 y 1000 × 620.

Para la prueba con estudiantes, partir de la bienvenida y pedir que construyan una línea y expliquen la diferencia entre espera y permanencia. Registrar el tiempo hasta ver cuatro salidas, cuántas veces necesitaron ayuda y qué paso causó dudas. El objetivo de menos de cinco minutos aún requiere observación con personas.

## Fluidez

Dos series locales en una ventana de 1000 × 620. Cada fila de la planta combina llegada de personas, senda, cola, máquina y salida. Se ejecutaron 12 segundos simulados a 2× con zoom en el plano y giro de cámara en 3D. Se excluyeron los primeros 750 ms de cada recorrido. Las columnas de intervalos miden la separación entre cambios de movimiento. El percentil 95 indica el tiempo que no superó el 95 % de los intervalos.

| Serie | Objetos | Vista | Composiciones WPF/s | Cambios/s | p95 (ms) | Máximo (ms) | Pausas > 50 ms |
|---|---:|---|---:|---:|---:|---:|---:|
| 1 | 10 | 2D | 48,9 | 46,1 | 63,0 | 82,6 | 21 |
| 1 | 10 | 3D | 55,7 | 52,8 | 35,7 | 66,8 | 4 |
| 1 | 25 | 2D | 55,6 | 54,3 | 33,2 | 43,1 | 0 |
| 1 | 25 | 3D | 58,7 | 55,1 | 29,6 | 48,3 | 0 |
| 1 | 50 | 2D | 58,5 | 55,8 | 26,2 | 38,9 | 0 |
| 1 | 50 | 3D | 58,3 | 55,1 | 27,8 | 32,5 | 0 |
| 1 | 100 | 2D | 57,2 | 55,1 | 28,6 | 41,9 | 0 |
| 1 | 100 | 3D | 57,0 | 52,6 | 30,2 | 45,4 | 0 |
| 2 | 10 | 2D | 53,3 | 51,3 | 43,0 | 70,8 | 7 |
| 2 | 10 | 3D | 57,0 | 53,7 | 32,5 | 48,7 | 0 |
| 2 | 25 | 2D | 54,5 | 53,5 | 32,9 | 50,1 | 1 |
| 2 | 25 | 3D | 58,9 | 55,8 | 26,7 | 34,0 | 0 |
| 2 | 50 | 2D | 58,5 | 56,0 | 27,4 | 40,2 | 0 |
| 2 | 50 | 3D | 59,1 | 55,5 | 27,8 | 33,7 | 0 |
| 2 | 100 | 2D | 57,4 | 56,6 | 25,6 | 39,8 | 0 |
| 2 | 100 | 3D | 57,6 | 53,9 | 29,6 | 42,5 | 0 |

La mayor variación apareció en el primer escenario de 10 objetos. El orden fue fijo y no se aisló el coste de arranque. Estos datos miden actualizaciones de WPF en una planta concreta. No representan los fotogramas físicos del monitor ni garantizan fluidez en cualquier equipo.

## Repetición en PowerShell

Deja visible la ventana durante el ensayo. El archivo acumula una fila por escenario.

```powershell
$env:SIMULADOR_MEDICION = "$PWD/fluidez-aula.txt"
$env:SIMULADOR_ESCALA = '1'
try {
    dotnet test tests/Simulador.Desktop.Tests -c Release --filter FullyQualifiedName~ClassroomMotion
} finally {
    Remove-Item Env:SIMULADOR_MEDICION, Env:SIMULADOR_ESCALA
}
```
