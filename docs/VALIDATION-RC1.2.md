# RC1.2 · Casos de referencia para el aula

[Documentación](README.md) · [Inicio](../README.md)

## Práctica de 10 minutos

En **Archivo → Abrir**, elige un proyecto de la tabla, conserva el horizonte y pulsa **Ejecutar**. Al terminar, revisa **Analizar**. Antes de pasar del tercero al cuarto, predice qué cambiará al añadir un operario. Todos los proyectos guardan tiempos en segundos.

| Proyecto | Horizonte | Resultado comprobado |
|---|---:|---|
| [Autolavado](../samples/projects/rc12-lavado.sim.json) | 1200 | 7 llegadas, 6 salidas, una en lavado. Espera media de los que salieron 150 s. |
| [Ventanilla](../samples/projects/rc12-fila.sim.json) | 1211 | 101 llegadas, 100 salidas. Espera media de quienes salieron 18,12489 s y permanencia 28,12489 s. |
| [Dos máquinas y un operario](../samples/projects/rc12-equipo1.sim.json) | 25 | Salidas a los 10 y 20 s. Permanencia media 15 s. Utilización del equipo 80 %. |
| [Dos máquinas y dos operarios](../samples/projects/rc12-equipo2.sim.json) | 25 | Ambas salidas a los 10 s. Permanencia media 10 s. Utilización del equipo 40 %. |

Las dos máquinas reciben una pieza cada una al inicio y requieren un operario durante 10 s. El trabajo total sigue siendo 20 segundos-persona. Con dos operarios hay 50 segundos-persona disponibles. Por eso cae la utilización aunque el último pedido termine antes.

## Autolavado de SimPy

Se reprodujeron las llegadas del [ejemplo publicado de SimPy 4.1.0](https://simpy.readthedocs.io/en/4.1.0/examples/carwash.html) con una tabla y una máquina de capacidad dos. Llegan cuatro autos al inicio y uno en cada minuto 5, 10 y 16. Cada lavado dura 5 minutos. Se observaron dos salidas en cada minuto 5, 10 y 15, como en el ejemplo. Las esperas de los seis autos terminados fueron 0, 0, 5, 5, 5 y 0 minutos. El último auto aporta cuatro minutos de trabajo al corte. La ocupación es (6 × 5 + 4) / 40 = 85 %. Las medias y la ocupación son cálculos propios sobre el ejemplo.

## Comparación directa con FlexSim 2026

Se ejecutaron tres ensayos sobre copias locales de Auditoria-Recursos.fsm, con SHA-256 del original 81BFA735DBA8034339D322D091729D846C20A010D79FAEDF67C5E3F2B87CCE67. Los tres [contrastes deterministas previos](VALIDATION-41-60.md) siguen cubiertos por IncrementAcceptanceTests.

- [Registro de ventanilla](benchmarks/flexsim-rc12.csv) y [FlexScript](benchmarks/flexsim-rc12.flexscript). Se generaron intervalos exponenciales de media 12,5 s en FlexSim, flujo 8, con servicio fijo de 10 s y cola FIFO de capacidad 10 000. El proyecto usa las 101 horas de llegada observadas y cola ilimitada. No se alcanzó el límite. Se compararon las 101 entradas, los 101 inicios de servicio y las 100 salidas, en orden, con tolerancia absoluta de 0,0000001 s. La última atención empieza a los 1210,956138802 s. Reproducir entradas aísla la lógica de cola de las diferencias entre generadores aleatorios.
- [Registro con un operario](benchmarks/flexsim-rc12-operator.csv) y [FlexScript](benchmarks/flexsim-rc12-operator.flexscript). [Registro con dos](benchmarks/flexsim-rc12-pair.csv) y [FlexScript](benchmarks/flexsim-rc12-pair.flexscript). Se contrastaron los tiempos de salida conjuntos antes de 25 s. Los CSV incluyen un evento posterior al corte que la prueba excluye. En FlexSim los objetos comparten ubicación y en el segundo ensayo cada máquina tiene un operario dedicado. En nuestros proyectos se usa un equipo sin desplazamientos, con una o dos personas. La equivalencia se limita a estas dos solicitudes simultáneas. La utilización se comprobó por cálculo.

Los CSV bastan para repetir las pruebas locales. Para regenerarlos hace falta el modelo original externo. Usa copias independientes y sustituye C:/REPLACE_ME/results.csv por una ruta nueva en cada script. Ejecuta sobre cada copia la [interfaz externa de FlexSim](https://docs.flexsim.com/en/22.1/Reference/DeveloperAdvancedUser/ControllingFlexSimExternally/ControllingFlexSimExternally.html) con /maintenance nogui_disablemsg_runscript /scriptpath y la ruta del script. El script termina su propia instancia.

## Comparación estacionaria

Se tomó el [ejercicio de ventanilla de SBS](https://www.sbs.ac.in/resources/mba/operation-research-applications/unit-3-transportation-assignment-and-queuing-models) con 8 llegadas por hora y servicio medio de 6 minutos por puesto. Se variaron el servicio y el número de puestos. Con λ = 8 y μ = 10 por hora, las [ecuaciones de colas](https://archive.dimacs.rutgers.edu/Workshops/ASIEconEpi/Slides/Queuing_Theory_Equations.pdf) dan Wq = λ / (μ(μ − λ)) en M/M/1 y la mitad en M/D/1. Para M/M/2 la probabilidad de esperar por Erlang C es 8/35 y Wq = (8/35) / (2μ − λ) horas. En todos los casos W = Wq + 6 minutos y Lq = λ Wq con Wq en horas.

| Servicio | Espera teórica (min) | Media e IC 95 % (min) | Permanencia (min) | Personas en cola | Utilización por puesto | Salidas/h |
|---|---:|---:|---:|---:|---:|---:|
| M/M/1, variable | 24 | 23,768 ± 0,740 | 29,774 | 3,179 | 80,30 % | 8,022 |
| M/D/1, fijo | 12 | 12,183 ± 0,490 | 18,183 | 1,630 | 80,23 % | 8,023 |
| M/M/2, variable | 1,143 | 1,160 ± 0,034 | 7,166 | 0,155 | 40,16 % | 8,022 |

Por escenario se usaron 20 semillas (1 a 20), calentamiento de 450 000 s y observación de 4 500 000 s por réplica. Se restaron acumulados al corte inicial. Espera y permanencia se miden por salidas, ocupación y longitud por tiempo. El intervalo aproximado usa la desviación entre réplicas y t de Student con 19 grados de libertad (2,093). Los tres intervalos incluyen su predicción. Las pruebas de regresión admiten 8 % de error relativo en espera, permanencia y cola, y 2 % en utilización y tasa. Estos márgenes son independientes del intervalo y se aplican al promedio de las réplicas.

## Repetición

Desde la raíz con .NET 10, ejecuta `dotnet test Simulador.slnx -c Release --filter "FullyQualifiedName~ReferenceCasesTests|FullyQualifiedName~ClassroomReferenceTests" --logger "console;verbosity=detailed"`. Los siete casos cubren los archivos de clase y las tres configuraciones estadísticas. Quedan fuera las rutas de operarios con desplazamiento, la equivalencia de secuencias pseudoaleatorias y la validación general de los 33 objetos frente a otros motores.
