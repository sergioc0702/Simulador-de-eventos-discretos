# Averías de máquinas (Nivel 1, segunda pieza)

## Objetivo

Que una máquina falle y se repare con tiempos aleatorios, para que utilización, producción y
esperas reflejen la disponibilidad real. Solo averías; los tiempos de preparación quedan fuera.

## Modelo

`ProcessorDefinition.Breakdowns`: opcional, `BreakdownDefinition(TimeBetweenFailures, RepairTime)`,
ambas distribuciones.

- El tiempo entre averías cuenta en tiempo de reloj desde el fin de la reparación anterior (desde
  t = 0 la primera), esté la máquina trabajando, libre o bloqueada. Es la forma habitual de MTBF.
- Un tiempo entre averías constante debe ser mayor que cero (si no, la máquina fallaría sin fin en
  el mismo instante).
- Flujos propios por máquina: `StreamPurpose.Failure = 5` y `Repair = 6`. Activar averías no cambia
  llegadas, servicios ni rutas.

## Comportamiento

- Al fallar con una entidad en proceso, el proceso se interrumpe y se reanuda tras la reparación
  con el tiempo que le faltaba (no se vuelve a sortear).
- En avería la máquina no recibe entidades ni entrega la que ya terminó; al repararse avisa a sus
  orígenes y vuelve a intentar entregar.
- El calendario no tiene cancelación: el evento de fin de proceso previsto antes de la avería se
  ignora al llegar si la máquina está en avería, ya no procesa o su fin reprogramado es posterior.
  El fin reprogramado nunca es anterior al original.
- Con averías siempre hay un evento futuro, así que una corrida con averías no se declara estancada;
  se ejecuta hasta el horizonte.

## Estados y estadísticas

Los estados de la máquina son excluyentes: procesando, bloqueada, libre y en avería. Por eso
servicio + bloqueo + inactividad + avería = tiempo observado. Nuevos campos en `NodeSnapshot`:
`IsDown`, `DownTime` y `FailureCount`. La utilización sigue siendo servicio / tiempo observado.

## Formato de proyecto

`processor.breakdowns: {"timeBetweenFailures": {distribución}, "repairTime": {distribución}}`,
opcional. Se incorpora a la versión 4, que todavía no se ha publicado (no hay commit); las
versiones 1–3 lo rechazan.

## Editor

Máquina: casilla «Tiene averías» y, al activarla, editores de «Tiempo entre averías» y «Tiempo de
reparación». Planta y tabla muestran «En avería». La tabla agrega la columna «Averías» con
cantidad y porcentaje del tiempo en avería.
