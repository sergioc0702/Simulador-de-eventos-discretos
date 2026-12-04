# Máquinas con varias piezas a la vez y turnos

## Objetivo

Punto 5 del roadmap («operaciones industriales»): que una máquina trabaje varias piezas a la vez
(un horno, una estación con varios puestos) y que las máquinas trabajen por turnos. El usuario pidió
hacer los puntos en cadena, con mis decisiones marcadas como corregibles.

## Enfoques considerados

- **Capacidad de la máquina con puestos independientes (elegido).** «Piezas a la vez» = N puestos;
  cada pieza entra a un puesto libre y empieza en el acto con su propio tiempo, como el «Max Content»
  de un procesador de FlexSim. Las averías detienen todos los puestos.
- Copiar la máquina N veces con «Cola más corta»: ya se puede hacer, pero llena la planta de
  elementos y no representa un equipo único (una avería, un turno).
- Capacidad que procesa todo junto: eso ya es el lote.

- **Turnos dentro de la máquina, como horario que se repite (elegido).** Un ciclo (24 h por
  defecto) y los periodos de trabajo dentro de él, empezando en el tiempo 0 de la corrida. Cubre
  dos o tres turnos, pausas de comida y semanas (ciclo de 168 h).
- Horario como elemento propio compartido por varias máquinas (como las «Time Tables»): más cómodo
  para muchas máquinas, pero suma un tipo de elemento y vínculos; se puede agregar después. Copiar y
  pegar la máquina ya copia su horario.
- «Trabaja X h, descansa Y h»: más simple, pero no cubre pausas ni turnos distintos.

## Comportamiento

### Piezas a la vez

- «Piezas a la vez» de 1 a 1000 (1 por defecto). Con 1 todo es igual que hoy.
- Cada pieza toma un puesto libre (el de menor número) y empieza enseguida; su tiempo se sortea al
  empezar. Salen en el orden en que terminan; mientras una terminada no puede salir, ocupa su puesto.
- Con tiempos por tipo, preparación y operarios: cada pieza lo vive en su puesto. La preparación
  «al cambiar de tipo» compara con la última pieza que empezó en la máquina. Cada pieza pide sus
  propios operarios.
- Una avería detiene todos los puestos; cada uno sigue con lo que le faltaba al repararse.
- No se combina con lotes, ensamblar ni separar (error claro al validar).
- Utilización = tiempo de puesto trabajando / (puestos × tiempo).

### Turnos

- «Trabaja por turnos»: ciclo en horas y periodos «6:00-14:00; 14:30-22:00» dentro del ciclo
  (pueden pasar de 24 h si el ciclo es más largo; periodos ordenados, sin solaparse; dos que se tocan
  son uno solo). El ciclo empieza en el tiempo 0 de la corrida.
- Fuera de turno la máquina no recibe piezas ni empieza trabajo nuevo; un lote que se juntaba espera
  al próximo turno. Al terminar el turno, según la opción:
  - **Termina la pieza en curso** (por defecto): lo empezado sigue hasta acabar, aunque pase la hora;
    lo terminado puede salir.
  - **Se detiene y sigue en el próximo turno**: como una avería; lo empezado se congela y sigue con
    lo que le faltaba; nada sale; los operarios prestados se quedan con la máquina.
    (Al implementar: la pieza que termina justo a la hora del fin termina, porque la congelación va
    después de las finalizaciones de ese instante; y las piezas que esperaban operarios retiran el
    pedido y lo repiten en el próximo turno.)
- Las averías siguen contando en tiempo de reloj, también fuera de turno.
- Informa `IsOffShift` y `OffShiftTime` (tiempo de reloj fuera de los periodos). La utilización sigue
  sobre el tiempo total; los resultados muestran además el % fuera de turno.

## Datos

- Model: `ProcessorDefinition.Capacity` (init, 1 por defecto, `MaxCapacity` 1000) y
  `ProcessorDefinition.Shifts` (`ShiftDefinition(Cycle, Periods)` con `WorkPeriod(Start, End)` en
  segundos y `AtEnd` `ShiftEnd.Finish | Pause`).
- Engine: `ProcessorState` con puestos; los operarios se prestan a un puesto (`IOperatorClient`);
  NodeSnapshot `IsOffShift`, `OffShiftTime`; `WorkMotion.Place`.
- Persistencia v4: `processor.capacity` (se omite si es 1) y `processor.shifts: {cycle, periods:
  [{start, end}], atEnd}` (`atEnd: "pause"` o se omite).

## Fuera de alcance

Turnos de operarios y de entradas (las entradas van en el punto «horarios y tablas de llegadas»),
calendario con días festivos, horario compartido entre máquinas, puestos con tiempos distintos.

## Decisiones mías (corregibles)

- El ciclo empieza en el tiempo 0 (la corrida arranca a las 0:00).
- Por defecto, al terminar el turno se termina la pieza en curso.
- Con «se detiene», los operarios prestados se quedan con la máquina (aún no hay turnos de operarios).
- Las averías también ocurren fuera de turno.
- Utilización sobre el tiempo total, con el % fuera de turno aparte.
