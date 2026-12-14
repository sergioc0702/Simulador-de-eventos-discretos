# RC1.3 · Fluidez en el aula

[Documentación](README.md) · [Inicio](../README.md)

## Qué cambia

- El plano traslada los dibujos de los equipos al desplazar la cámara. Al arrastrar una selección, los demás equipos conservan sus dibujos. Durante el zoom la cuadrícula y las reglas se dibujan directamente hasta que la escala y el origen se repiten. El cambio de tema, escala o DPI sigue renovando el dibujo cuando corresponde.
- En 3D, la superficie de entrada recibe el puntero. La aplicación consulta las mallas explícitamente para seleccionar, conectar y mover. En equipos con WPF de nivel 0 o 1, o con renderizado por software, la vista general en movimiento usa una resolución temporal del 60 % por eje desde 20 objetos. A partir de 50 usa también geometría simplificada con los colores por función. La cámara debe estar al menos a 35 unidades del objetivo. El texto y los controles quedan fuera de la reducción.
- Al acercar la cámara o tras 220 ms sin movimiento, vuelve el detalle habitual. No se cambian las distribuciones, la velocidad del motor ni los resultados. WPF de nivel 2 con aceleración mantiene los modelos completos. El nivel gráfico es una aproximación y puede incluir equipos integrados de distinta potencia.

## Cómo leer la medición

Ventana WPF visible de 1000 × 620, Windows x64, compilación Release. Cada fila de la planta tiene entrada de personas, senda, cola, máquina y salida. Se mueve el zoom en 2D y se gira la cámara en 3D durante 12 segundos simulados a velocidad 2×. Se descartan los primeros 750 ms de cada recorrido. Se mide el cambio de tiempo de la animación en callbacks de WPF, no la frecuencia física del monitor. El p95 es el intervalo que no supera el 95 % de los cambios. Una pausa es un intervalo mayor de 50 ms.

La referencia usa el producto de 702b2f5 con el mismo cambio de prueba para forzar software. Se probaron distintas estrategias. Quitar el suavizado por sí solo no produjo una mejora consistente. En planos pequeños se conservó el detalle porque simplificar desde 10 objetos empeoró el primer recorrido. Las mediciones son corridas locales, sensibles al arranque y la carga. Forzar software en la ventana permite ensayar sin aceleración gráfica, pero no reproduce un procesador lento, poca memoria ni un equipo físico de aula.

## Resultados

La tabla compara software antes y después. La última columna recoge una serie adicional en modo normal con la ruta acelerada, anterior al ajuste final de los umbrales de software.

| Objetos | Vista | Cambios/s antes → después | p95 ms antes → después | Pausas antes → después | Máximo ms después | Cambios/s normales |
|---|---|---:|---:|---:|---:|---:|
| 10 | 2D | 48,9 → 47,1 | 48,0 → 53,8 | 11 → 14 | 65,6 | 46,6 |
| 10 | 3D | 23,3 → 23,7 | 60,0 → 62,8 | 38 → 32 | 80,8 | 51,0 |
| 25 | 2D | 53,9 → 54,3 | 32,1 → 31,4 | 0 → 0 | 41,3 | 53,1 |
| 25 | 3D | 28,4 → 30,1 | 52,8 → 39,5 | 12 → 2 | 50,1 | 57,4 |
| 50 | 2D | 57,0 → 57,0 | 25,6 → 25,8 | 0 → 0 | 34,3 | 56,0 |
| 50 | 3D | 27,4 → 42,0 | 56,2 → 34,3 | 13 → 0 | 45,2 | 55,7 |
| 100 | 2D | 56,2 → 55,8 | 26,0 → 26,0 | 0 → 0 | 35,3 | 56,2 |
| 100 | 3D | 22,1 → 48,0 | 83,2 → 33,7 | 36 → 0 | 39,2 | 53,7 |

En software, la geometría simplificada estuvo activa en 223 de 223 muestras 3D con 50 objetos y 255 de 255 con 100. Con 25 solo se redujo la resolución. En el primer recorrido de 10 objetos persisten pausas en ambas vistas. El orden fue fijo, por lo que este ensayo no separa la influencia del arranque del coste de la escena. El zoom 2D se mantuvo cerca de su rendimiento inicial con 25 a 100 objetos. La prueba de desplazamiento del plano verifica que no se reconstruyen los dibujos al mover la cámara y que al volver se recuperan los mismos píxeles. No mide la latencia del ratón.

## Reproducción

En PowerShell, desde la raíz, con el SDK del proyecto. Ejecutar por separado y sin compilar otros proyectos durante el recorrido. El informe agrega una línea por escenario. Para medir el modo normal, usar 0 en SIMULADOR_SOFTWARE.

```powershell
$env:SIMULADOR_MEDICION = "$PWD/fluidez-rc13.txt"
$env:SIMULADOR_ESCALA = '1'
$env:SIMULADOR_SOFTWARE = '1'
try {
    dotnet test tests/Simulador.Desktop.Tests -c Release --filter FullyQualifiedName~ClassroomMotion
} finally {
    Remove-Item Env:SIMULADOR_MEDICION, Env:SIMULADOR_ESCALA, Env:SIMULADOR_SOFTWARE
}
```

Las pruebas de escritorio también comprueban la reutilización del plano tras desplazar y volver, los cambios de detalle al acercar y ocultar la escena, el retorno al detalle al detenerse y la edición en 3D. La validación en un segundo equipo queda para RC1.5.
