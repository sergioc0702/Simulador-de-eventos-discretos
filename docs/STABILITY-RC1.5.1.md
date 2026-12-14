# RC1.5.1 · Estabilidad en clase

[Documentación](README.md) · [Guía de prácticas](CLASSROOM.md) · [Instalar](SIMETRA-RC1.4.md)

## Cómo repetir la auditoría

En **Archivo → Abrir**, elige un proyecto de la tabla y conserva las unidades en segundos. Antes de ejecutar, predice la última salida. Ejecuta en 2D, cambia a 3D, reinicia y compara el resultado. Guarda una copia en Documentos y comprueba que al abrirla puedes avanzar por eventos y pausar.

| Ejercicio | Salidas | Última salida (s) | Qué se comprueba |
|---|---:|---:|---|
| [Banco](../samples/projects/rc151-banco.sim.json) | 4 | 20 | Llegadas cada 3 s y servicio de 5 s en una ventanilla. |
| [Supermercado](../samples/projects/rc151-supermercado.sim.json) | 6 | 16 | Una fila alimenta dos puestos de 5 s. La segunda caja comienza en el segundo 1. |
| [Quesería](../samples/projects/rc151-queso.sim.json) | 6 | 17 | Seis porciones en dos lotes de tres, con prensado individual. |
| [Ensamble](../samples/projects/rc151-ensamble.sim.json) | 3 | 12 | Tres bases y tres tapas forman tres productos. |
| [Restaurante](../samples/projects/rc151-restaurante.sim.json) | 2 | 12 | La plancha y el horno requieren al mismo cocinero durante 6 s. |
| [Almacén](../samples/projects/rc151-almacen.sim.json) | 2 | 27 | El carro recorre 22 m en dos viajes, carga y descarga. |
| [Avería](../samples/projects/rc151-averia.sim.json) | 1 | 10 | La máquina trabaja 8 s y permanece 2 s en reparación. |
| [Calidad](../samples/projects/rc151-calidad.sim.json) | 4 | 4 | Tres piezas aceptadas y una rechazada. El tipo de entrada fija el resultado. |
| [Hospital](../samples/projects/rc151-hospital.sim.json) | 3 | 17 | Triaje de 2 s, cola y consulta de 5 s. |
| [Líquidos](../samples/projects/fluidos.sim.json) | 16 | 38 | Un litro por entidad atraviesa tanque, válvula y tubería. |

Son modelos didácticos simplificados. Por ejemplo, en la quesería las piezas representan porciones y los tiempos son ilustrativos. Los resultados de referencia provienen de la lógica de estos modelos. Las comparaciones externas se documentan por separado en [RC1.2](VALIDATION-RC1.2.md).

### Dos resultados que conviene discutir

- En la quesería el primer lote llega al prensado en el segundo 7. El puesto recibe sus piezas en 7, 8 y 9. Hasta entregar la tercera, el equipo por lotes sigue ocupado. El segundo lote empieza en 9. Las salidas son 8, 9, 10, 15, 16 y 17.
- En el almacén el primer artículo espera 2 s. El carro recorre 4 m para recogerlo, carga durante 1 s y recorre 6 m hasta la salida. El artículo se contabiliza en 13. Después de descargar durante 1 s, el carro vuelve 6 m, carga durante 1 s y recorre otros 6 m. La segunda entrega se registra en 27 y la descarga termina en 28.

## Velocidad y estabilidad

Se inyectó una espera de 200 ms en el reloj de presentación a 2000×. Antes de la corrección, el primer avance visible llegó a 400 s. Ahora la sesión con imágenes y velocidad definida limita la recuperación a dos intervalos de 60 Hz por avance, unos 66,67 s simulados a 2000×. La simulación puede tardar más en un equipo saturado. No se omiten eventos. La ejecución a velocidad máxima conserva su comportamiento. Esta prueba reproduce un mecanismo capaz de causar saltos, sin atribuirle automáticamente el fallo intermitente observado en RC1.3.

## Cobertura y límites

- `StabilityAuditTests` abre los diez archivos, verifica salidas, último tiempo y trabajo pendiente, guarda, reabre, avanza un evento, pausa a la mitad del tiempo de la última salida y continúa. Compara el número de eventos, las estadísticas y cada finalización con una corrida directa.
- `ClassroomProjectsSurviveViewSwitchesAndReplay` usa la ventana WPF y los comandos de ejecución en 2D y 3D. Compara resultados y revisa las conexiones. No equivale a que un estudiante haya construido el modelo sin ayuda.
- `ReleaseAuditTests` y `FullPlantAuditTests` mantienen la cobertura de edición, recuperación y repetición de la planta con 44 instancias de los 33 tipos del catálogo.

## Primer recorrido con gráficos por software

Se midieron dos recorridos sucesivos por vista, con 10 objetos, ventana de 1000 × 620, 12 s simulados a 2×, zoom en 2D y giro en 3D. A diferencia de RC1.3, se incluyeron los primeros 750 ms de animación. El tiempo de arranque del ejecutable queda fuera. Para repetirlo, usa las [instrucciones de RC1.3](VALIDATION-RC1.3.md) añadiendo `$env:SIMULADOR_INICIO = '1'` al entorno y retirando esa variable después.

| Configuración | 2D cambios/s, primera y segunda | 3D cambios/s, primera y segunda |
|---|---:|---:|
| Inicial | 18,2 y 25,5 | 14,9 y 14,9 |
| Resolución reducida desde 10 objetos, descartada | 16,9 y 24,5 | 13,2 y 12,0 |
| RC1.5.1 con umbral de 20 objetos | 32,4 y 45,3 | 17,7 y 16,0 |

En la candidata, el percentil 95 de los intervalos 2D fue de 98,8 y 54,3 ms. En 3D fue de 127,0 y 113,4 ms. Persisten tirones durante el segundo recorrido 3D. La carga varió entre ensayos y la resolución 2D no cambió. Las diferencias entre series no bastan para atribuir una mejora al ajuste del reloj. La revisión de rendimiento queda abierta para RC1.5.4.

## Verificación

La suite Release aprobó 2106 pruebas, con 0 omisiones, 0 advertencias y 0 errores. Esta auditoría local no acredita el rendimiento de otro computador ni la aceptación con estudiantes.
