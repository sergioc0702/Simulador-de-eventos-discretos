# Validación de la 0.9.9

[Documentación](README.md) · [Inicio](../README.md)

## Armado en el editor

Se comparó la base `657760f` con la entrega local en el mismo equipo. Cada repetición agrega 120 equipos, configura propiedades y crea 100 conexiones, con refresco de WPF tras cada operación. Las cifras representan el tiempo total de armado en milisegundos. La medición 2D se hizo antes de los últimos ajustes exclusivos de 3D.

| Vista | Tres tiempos iniciales | Tres tiempos finales | Mediana inicial | Mediana final |
|---|---|---|---:|---:|
| 2D | 2575,05 / 2487,43 / 2215,43 | 2208,38 / 2423,62 / 2273,50 | 2487,43 | 2273,50 |
| 3D | 3406,94 / 3176,19 / 3257,38 | 3343,87 / 3362,09 / 3340,55 | 3257,38 | 3343,87 |

La mediana disminuyó un 8,6 % en 2D y aumentó un 2,7 % en 3D. Las series se solapan. Tres mediciones por vista son insuficientes para concluir que el cambio se repetirá en otros equipos. El ensayo mide edición y deja fuera los FPS de navegación y simulación.

El plano reutiliza las reglas, la cuadrícula y la escala mientras se conserva la vista. En 3D se reutilizan la selección, los equipos y el contenido en reposo cuando siguen siendo válidos. El suelo pasó de seis caras a una por línea y base. En una planta cuadrada de 500 m se generan 812 vértices para el suelo frente a 4872. La primera variante 3D dio una mediana de 3497,05 ms. Con grupos de seis equipos dio 3460,61 ms. Se conservaron grupos de 16 y se simplificaron el suelo y las claves de materiales. Sigue pendiente mejorar el tiempo total de armado 3D.

## Uso y archivos

- Se comprueba el alta por teclado de cinco equipos y el borrado del filtro. La suite de escritorio también cubre el inspector de los 33 objetos, apariencia, selección, zoom, movimientos, ejecución y recuperación de plantillas.
- Se abre una línea mínima con cada número de versión de 1 a 33. La versión 2 incorpora la distribución espacial y desde la 3 el intervalo se expresa como distribución constante. Tras guardar y reabrir se verifican las cuatro salidas a los 0, 2, 4 y 6 segundos. La versión 34 se rechaza.
- La matriz comprueba el subconjunto común. La cobertura de funciones particulares depende de las pruebas específicas de persistencia. Se conserva el formato 33.

## Continuidad del motor

Durante 120 segundos reales la red completó 120 000 piezas y procesó 240 000 eventos. El estado final fue `OK`, sin piezas pendientes y con una permanencia media de 0,5 s. A los 59 y 120 segundos se registraron 692 248 bytes administrados y 10 268 672 bytes privados. Este ensayo corto no permite descartar fugas a largo plazo ni mide el editor WPF. El ensayo de 24 horas sigue pendiente.

## Reproducción

```powershell
./scripts/Verify.ps1
./scripts/Measure-PlantEditing.ps1 -Vista 2D -Repeticiones 3
./scripts/Measure-PlantEditing.ps1 -Vista 3D -Repeticiones 3
dotnet run --no-build -c Release --project benchmarks/Simulador.Benchmarks -- --soak 120
```
