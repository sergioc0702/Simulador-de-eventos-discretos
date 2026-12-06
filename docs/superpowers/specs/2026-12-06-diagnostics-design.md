# Incremento 48: diagnóstico de la corrida

La bitácora explica qué acaba de ejecutar el calendario. La agenda muestra qué va a ejecutar
después. Los puntos de parada permiten inspeccionar la planta justo después de un evento.

## Alcance

- En **Ejecutar → Diagnóstico** se consultan hasta 100 próximos eventos en el orden del motor.
  Cada fila muestra el tiempo simulado, el elemento que programó el evento y la actividad.
  Dos eventos en el mismo instante conservan su orden por prioridad y secuencia. El contador
  informa cuántos hay pendientes.
- **Registrar eventos** guarda los últimos 10 000 eventos ejecutados. Arranca apagado. Al
  llenarse conserva los más recientes e informa cuántos eventos antiguos descartó. Desactivar
  el registro deja a la vista lo que ya se guardó.
- Los **Puntos de parada** permiten agregar un elemento, una condición o ambos. Por ejemplo,
  `contenido(cola) >= 5` o `tiempo >= 30 y salidas(salida) = 0`. Un elemento solo interrumpe
  cada vez que se ejecuta un evento suyo. Una condición sola interrumpe al cumplirse por
  primera vez y cada vez que vuelve a cumplirse después de haber sido falsa. Si se indican
  ambas, se prueba la condición solo para eventos del elemento y se detiene si es verdadera.
- Los puntos de parada se evalúan al finalizar el evento, con sus transferencias ya resueltas.
  **Continuar** pasa al siguiente evento y **Paso** ejecuta exactamente uno. Cuando coinciden
  varios puntos se indica el primero de la lista. Una fórmula inválida se señala al agregarla.
  Si falla al evaluarse, se pausa con el motivo y se permite desactivarla o quitarla.
- La agenda y la bitácora se publican al crear, pausar, terminar o fallar una corrida. Mientras
  el motor avanza no se consulta su calendario desde WPF. Reiniciar limpia los eventos y
  conserva las reglas del panel para la misma planta. Abrir, crear o editar un modelo que invalida
  la corrida limpia los datos y los puntos de parada.
- La bitácora usa el registro opcional del incremento 49. Diagnóstico no consume aleatoriedad,
  no programa eventos ni cambia el archivo del proyecto. Las condiciones aceptan solo lecturas
  deterministas del reloj, contenido, salidas, etiquetas y valores libres. Las réplicas del
  experimento y los benchmarks siguen sin instrumentación.
- El titular del evento es el elemento que lo programa (por ejemplo, un grupo para un viaje).
  Las transferencias instantáneas forman parte del evento que las desencadena. Los mensajes y
  temporizadores de futuros incrementos podrán etiquetar sus propios eventos.

## Aceptación

La misma red y semilla dan los mismos eventos y resultados con y sin bitácora. La agenda
respeta los empates, un punto de parada interrumpe en el instante correcto incluso antes del
calentamiento, y continuar conserva el resultado. Verify debe pasar con cero advertencias
y L1 debe mantenerse en −3 % o mejor frente a `programa-flexsim`.
