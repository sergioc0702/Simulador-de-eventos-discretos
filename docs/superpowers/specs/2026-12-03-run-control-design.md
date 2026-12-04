# Control de corrida

## Objetivo

Poder mirar la planta mientras corre: pausar, continuar, avanzar evento por evento y reiniciar, en
vez de ver solo el estado final. Es la base de la observación 2D y la animación (siguiente punto del
roadmap). El usuario pidió hacer los puntos del roadmap en cadena, con mis decisiones marcadas como
corregibles.

## Enfoques considerados

- **Sesión de corrida en Application que avanza por tramos (elegido).** Una `RunSession` es dueña
  de la réplica 1 y la avanza en tramos de eventos en segundo plano; entre tramos publica una
  instantánea como mucho cada 200 ms y atiende la pausa. Los tramos no mueven el reloj, así que el
  resultado es idéntico a correr de una vez.
- Correr con `RunUntil` en pasos de tiempo fijos: cambia el reloj en cada corte y puede alterar los
  redondeos de las estadísticas ponderadas; tampoco sirve para avanzar un evento.
- Hilo dedicado con cola de comandos: más flexible, pero innecesario con un solo dueño a la vez.

## Comportamiento

- **Ejecutar / Continuar (F5).** Sin sesión, terminada o con el modelo cambiado: empieza una nueva
  desde t = 0. En pausa: continúa. Corre hasta el horizonte refrescando planta y resultados como
  mucho cada 200 ms.
- **Pausar (F6).** Se detiene entre dos eventos; planta y resultados muestran ese instante. En pausa
  se puede guardar, cambiar de modo y mirar; editar el modelo descarta la sesión.
- **Paso (F10).** Ejecuta el siguiente evento del calendario (sin sesión, crea una en t = 0). Si el
  siguiente evento cae en el horizonte o después, la réplica termina.
- **Reiniciar (Ctrl+Mayús+F5).** Descarta la sesión y muestra la planta en t = 0, en pausa.
- Barra: tiempo simulado de horizonte, eventos ejecutados y barra de progreso.
- Al llegar al horizonte, si hay calentamiento o varias réplicas, se corren las réplicas 2…n en
  paralelo como antes (Pausar las detiene y se muestran las terminadas). El resultado final es el
  mismo que el de una corrida de una vez, aunque se haya pausado o avanzado por pasos.
- El calentamiento se respeta: al cruzarlo (corriendo o por pasos) se toma la instantánea de inicio
  del periodo medido.

## Datos

- Engine: `Simulation.NextEventTime` y `Simulation.Advance(horizon, maxEvents, token)` (eventos
  estrictamente antes del horizonte, como mucho `maxEvents`, sin mover el reloj al horizonte);
  `NetworkRun.NextEventTime`, `NetworkRun.Advance`, `NetworkRun.EventCount`.
- Application: `RunSession(project)` con `State` (Ready, Paused, Running, Finished, Faulted),
  `Latest`, `Now`, `EventCount`, `RunAsync(pause)`, `StepAsync()`, `FinishAsync(token)` →
  `ExecutionResult` igual al de `ProjectRunner`.

## Fuera de alcance

Velocidad visual (simulación más lenta que el tiempo real), animación de piezas, avanzar hasta un
tiempo dado y puntos de parada: llegan con la observación 2D.

## Decisiones mías (corregibles)

- Refresco cada 200 ms; un «paso» es un evento del calendario, no un instante completo.
- Pausar reemplaza a Detener: en pausa ya se ven los resultados parciales y Reiniciar vuelve a cero.
