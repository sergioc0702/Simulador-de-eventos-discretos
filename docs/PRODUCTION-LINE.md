# Incremento 2: línea de producción básica

[Documentación](README.md) · [Inicio](../README.md)

Este documento conserva la referencia del incremento 2. Desde el incremento 3, ProductionLineRun
es un adaptador sobre el motor de redes (desde el incremento 7, solo como utilidad de pruebas en tests/Shared) y QueueDefinition admite capacidad/prioridad. Ver NETWORK.md
para la semántica actual de capacidad, source hold y rutas; la configuración predeterminada y los
resultados numéricos de esta referencia se mantienen.

## Alcance y límites

Se añade una topología fija Source → Queue → Processor → Sink sobre Simulation, sin cambiar
el contrato del calendario. El generador tiene primera llegada, intervalo constante y cantidad
finita; la máquina tiene proceso constante y atiende una entidad a la vez. Cola ilimitada FIFO
y salida inmediata. No se incluyen capacidades, bloqueo, redes, atributos, distribuciones o UI.

QueueDefinition y SinkDefinition son tipos sin parámetros en esta etapa: representan los elementos
de la línea y permiten que el modelo separe sus responsabilidades. No implementan extensiones
hipotéticas. ProductionLineDefinition es una plantilla fija, no el formato final de un grafo general;
las futuras redes se incorporarán de forma explícita sin sobrecargar esta clase con rutas opcionales.

## Definición y estado

Los registros de Model son inmutables y no contienen estado de ejecución. Validate rechaza
componentes nulos, tiempos negativos/no finitos y cantidades negativas. La copia `with` permite
crear otra configuración sin alterar una corrida existente. Cada ProductionLineRun conserva
su calendario, cola, trabajo actual y acumuladores privados. Su API pública es Step, RunUntil,
Now, PendingEventCount, IsFaulted y GetSnapshot. No se comparte estado entre instancias.

Las entidades son valores pequeños con identificador y tiempo de creación. Solo existen mientras
esperan o se procesan. Los identificadores empiezan en uno en cada corrida. La fuente agenda
una llegada siguiente cada vez; nunca carga todas las llegadas en el calendario. Un procesador
ocupado mantiene una finalización pendiente. Hay como máximo dos eventos pendientes en esta
topología, aunque la cola de entidades pueda crecer por congestión.

Los dos callbacks del motor se reutilizan durante toda la corrida, sin crear un delegado o un
objeto por evento. No hay pools ni referencias a entidades completadas. La cola puede retener
capacidad de su almacenamiento hasta descartar la corrida; no conserva entidades extraídas.

## Orden y tiempos

Finalizaciones tienen prioridad -1 y llegadas prioridad 0: al coincidir, se completa y se inicia
el primer trabajo en cola antes de recibir la llegada nueva. La espera FIFO nunca se adelanta
por una llegada. Las llegadas siguientes se programan respecto a la llegada anterior, no se
derivan de un contador multiplicado; pueden acumular redondeo de double.

Intervalo cero significa un lote finito de llegadas simultáneas. Proceso cero es válido y completa
en el mismo instante. Ambos respetan el límite configurable de eventos sin avance del calendario.
Un retraso positivo que se redondea al mismo instante, o cuyo resultado no es finito, falla con
un diagnóstico. No se sustituye silenciosamente por cero o un epsilon. Un desbordamiento futuro
puede detectarse durante la corrida, sin generar toda la agenda para validarla al inicio.

La cancelación y los fallos siguen las reglas del calendario. Si falla la programación durante
una llegada o un inicio, la entidad conserva su ubicación y los contadores siguen permitiendo
comprobar creadas = completadas + esperando + en proceso. Una corrida fallida solo sirve para
diagnóstico; no se continúa ni se exportan sus indicadores como resultados válidos.

## Estadísticas mínimas para aceptación

GetSnapshot es una lectura O(1) que no modifica acumuladores. Sus medias de espera y permanencia
incluyen solo entidades que llegaron a salida, no trabajos pendientes. La espera comienza al crear
la entidad y termina al iniciar servicio. La permanencia termina al completar servicio.

BusyTime suma servicio completado más el servicio parcial actual. Utilization = BusyTime / Now,
desde t=0 e incluyendo inactividad; en t=0 se devuelve cero. No se recorta automáticamente al último
evento. Los valores medios sin salidas son cero por convención, junto al contador explícito cero.
No hay todavía calentamiento, áreas de colas, varianzas, paneles o intervalos de confianza.
Las medias se actualizan incrementalmente: no se suman todas las duraciones antes de dividir,
evitando que una suma desborde aunque cada duración y su media sean finitas.

## Pruebas de aceptación

- Referencia: llegadas 0/10/20/30, proceso 4, horizonte 40 → 4 salidas, espera 0, permanencia 4,
  ocupado 16, utilización 0,4.
- Congestión: llegadas 0/1/2, proceso 3 → completan 3/6/9, esperas 0/2/4; al horizonte 10,
  medias de espera 2 y permanencia 5, ocupado 9 y utilización 0,9.
- Horizonte exclusivo: finalización en T queda pendiente hasta un Step o una corrida posterior.
- Lote de 100 y proceso cero: todas salen en t=0, sin eventos retenidos al terminar.
- Fuente vacía y retrasada, snapshots repetidos, definición compartida entre corridas,
  cancelación reanudable, tiempos inválidos y aritmética fuera de rango.
- Cada paso de una línea congestionada de 1.000 entidades conserva el balance de entidades.

## Ejemplo y medición

`scripts/Run-Example.ps1` ejecuta la referencia e imprime los resultados. El proyecto de consola
solo compone y muestra; no contiene reglas de simulación.

`scripts/Measure.ps1 -Scenario line -Repetitions 5` ejecuta L1 en procesos nuevos: un millón
de entidades, intervalo 1, proceso 0,5 y horizonte exclusivo 1.000.000 segundos. Comprueba dos
millones de eventos, un millón de salidas, espera cero, permanencia 0,5 y utilización 0,5.
Calentamiento independiente de 10.000 entidades (20.000 eventos).

L1 prueba consumo con población activa acotada. No demuestra que una cola congestionada de un
millón de entidades use memoria constante. Las asignaciones medidas incluyen instrumentación;
memoria privada, working set y pico de working set son medidas diferentes. No se hacen promesas
sobre el futuro editor ni comparaciones directas con FlexSim.
