# Horarios y tablas de llegadas

## Objetivo

Punto 6 del orden acordado (en la hoja de ruta, lo pendiente del punto 3, «Variabilidad»): que las
piezas lleguen solo dentro de un horario (un proveedor que entrega de 8:00 a 17:00, clientes que
llegan mientras la tienda está abierta) o según una tabla de llegadas (camiones a horas fijas con una
cantidad y un tipo, todos los días). El usuario pidió hacer los puntos en cadena, con mis decisiones
marcadas como corregibles.

## Enfoques considerados

- **Dos formas de llegar en la entrada (elegido).** «Cada cierto tiempo», como hoy, con la opción
  «Solo dentro de un horario» (el mismo formato de periodos que los turnos de máquina), y «Según una
  tabla», con filas hora · cantidad · tipo, que se puede repetir cada ciclo. Equivale a la «Arrival
  Schedule» de FlexSim y a un horario aplicado a la entrada.
- Un intervalo distinto por periodo (la tasa cambia a lo largo del día): más general, pero cada
  periodo necesita su propia distribución en el inspector. Queda para después; la tabla cubre las
  llegadas a horas fijas y el horario cubre «abierto/cerrado».
- Leer la tabla desde un archivo CSV o Excel: útil con tablas largas, pero la tabla en texto ya se
  puede pegar desde una planilla. Queda para el punto de análisis/exportación.

## Comportamiento

### Cada cierto tiempo, solo dentro de un horario

- Ciclo en horas y periodos «8:00-12:00; 13:00-17:00», con las mismas reglas que los turnos.
- El intervalo solo corre dentro del horario: el tiempo fuera no cuenta. Con 1 h de intervalo y un
  horario de 8:00 a 17:00, llegan a las 8, 9, …, 16 y la siguiente a las 8:00 del día siguiente. Con
  intervalos exponenciales, es justo un proceso de Poisson que se apaga fuera del horario.
- La primera llegada es a su hora si cae dentro del horario; si no, al empezar el siguiente periodo.
  Una llegada que cae justo al final de un periodo pasa al inicio del siguiente (un periodo es
  [inicio, fin)).
- Igual que hoy, el intervalo cuenta desde que la pieza anterior sale de la entrada. Si sale fuera del
  horario, la siguiente cuenta desde el inicio del próximo periodo.

### Según una tabla

- Filas «hora cantidad», con el tipo si se quiere («10:00 15 tipo 2»). Sin tipo, la pieza toma el
  reparto de tipos de la entrada. Las filas se ordenan por hora (las de igual hora mantienen su orden).
- Sin repetir, las horas cuentan desde el inicio de la corrida y pueden pasar de 24. Con «Repetir
  cada» N horas, las horas van dentro del ciclo (antes de su fin) y la tabla se repite.
- Las piezas de una fila se crean juntas a esa hora y esperan en la entrada, en orden, si no pueden
  salir: la entrada puede guardar varias. Siguen saliendo por sus conexiones (y con su transportador)
  como hoy.
- Hasta 10 000 filas y 100 000 piezas por fila.

### En los dos modos

- «Cantidad de entidades» sigue siendo el máximo total: al llegar a ella, la entrada deja de crear.
- La entrada informa `IsOffShift` y `OffShiftTime` cuando tiene horario (fuera de horario no llega
  nada). Los resultados muestran «Fuera de horario» como estado y el % en la columna «Fuera de turno».

## Decisiones sobre lo pendiente

La hoja de ruta tenía pendiente decidir si el intervalo cuenta desde la creación o desde la salida.
Se mantiene **desde la salida**, como en FlexSim y como hasta ahora: los resultados anteriores no
cambian. Para no perder llegadas cuando lo de adelante está lleno, se pone una cola sin límite después
de la entrada (como en la línea de referencia). La tabla, en cambio, crea a su hora aunque la entrada
esté llena, porque representa entregas que llegan igual.

## Datos

- Model: `SourceDefinition.Schedule` (`ShiftDefinition`; `AtEnd` debe ser `Finish`) y
  `SourceDefinition.Table` (`ArrivalTable(Rows)` con `ArrivalRow(Time, Quantity, Type?)` y `Cycle`
  opcional). Se excluyen entre sí.
- Engine: la entrada guarda varias piezas; reloj de trabajo (`WorkClock`: tiempo de reloj ↔ tiempo
  dentro del horario) para el horario.
- Persistencia v4: `source.schedule: {cycle, periods}` y `source.table: {rows: [{time, quantity,
  type}], cycle}` (se omiten sin uso; `type` y `cycle` opcionales).

## Fuera de alcance

Intervalo distinto por periodo, secuencias de tipos que se repiten, tablas desde archivos, horarios
compartidos, días festivos.

## Decisiones mías (corregibles)

- El intervalo sigue contando desde la salida de la pieza anterior.
- Con horario, el intervalo solo corre dentro del horario, y la primera llegada fuera de horario pasa
  al inicio del siguiente periodo.
- Las piezas de la tabla se crean a su hora aunque no puedan salir, y esperan en la entrada.
- La cantidad de entidades es el máximo en los dos modos.
- Una fila sin tipo usa el reparto de tipos de la entrada.
