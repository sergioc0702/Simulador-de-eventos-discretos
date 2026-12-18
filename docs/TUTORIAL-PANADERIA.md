# Tutorial · Una jornada en la panadería

**Pregunta de clase.** ¿Cómo podemos despachar más bandejas en ocho horas? Primero aprende a mover el reloj y después compara dos tiempos de empaque.

## 1. Aprende los controles

Abre **Ayuda → Mi primera simulación** y pulsa **Empezar guía**. Agrega Entrada, Cola, Máquina y Salida. Con **Conectar**, selecciona el origen y luego el destino de cada tramo. La entrada crea cuatro piezas, una cada 10 segundos. La máquina tarda 4 segundos por pieza.

Pulsa **Ejecutar** y comprueba que a los 40 segundos salieron las cuatro piezas. Usa **Pausar** para inspeccionar la planta, **Paso** para avanzar un evento y **Reiniciar** para volver al comienzo. La velocidad 10× hace avanzar diez segundos simulados por segundo real. El trabajo de la máquina sigue durando 4 segundos simulados.

## 2. Abre la panadería

En **Archivo → Abrir**, elige [panaderia.simetra](../samples/projects/panaderia.simetra). Usa **Guardar como** para crear una copia de práctica. Una pieza representa una bandeja. En 2D sigue las conexiones desde Masa hasta Despacho. En 3D observa las bandas, el estante de enfriamiento y el carro.

En **Construir → Configuración → Corrida**, verifica un horizonte de ocho horas (28 800 segundos) y semilla 42. Activa **Mostrar reloj como HH:MM:SS**. Para ver la línea en actividad, usa **Parar en** con 01:30:20 y ejecuta a velocidad máxima con gráficos. En ese momento deben haber salido 15 bandejas. Borra la parada y continúa a 10× para observar el movimiento. Usa la rueda para acercarte y vuelve a velocidad máxima para terminar el turno.

## 3. Prueba las cinco opciones

Reinicia, selecciona **Horno** y busca **Tiempo en** en el inspector. Si está oculto, abre **Más opciones**. Cambia únicamente la unidad. Deja que el campo convierta el valor automáticamente y pulsa **Aplicar**.

| Selección | Duración del horno |
|---|---:|
| Predeterminado (segundos) | 900 |
| Segundos | 900 |
| Minutos | 15 |
| Horas | 0,25 |
| Días | 0,0104166667 aproximadamente |

**Predeterminado** sigue la unidad del proyecto. Si eliges **Minutos** en el horno, seguirá mostrando minutos aunque cambies el proyecto a horas. Para volver a seguir el proyecto, selecciona Predeterminado y aplica.

Si necesitas escribir la duración exacta, usa **00:15:00** o **15 min**. Evita volver a escribir la cifra redondeada en días. Escribir 15 con Segundos seleccionado acorta el proceso a 15 segundos.

## 4. Haz un experimento

Ejecuta hasta las ocho horas y anota las salidas y el contenido final de **Espera**, la cola anterior al empaque. Guarda la copia base. Reinicia y guarda otra copia como Empaque50.simetra. Selecciona **Empacar**, elige Segundos y cambia el tiempo constante de 62 a 50. Pulsa **Aplicar**, guarda y ejecuta el turno completo con la misma semilla.

| Indicador al cierre | 62 segundos | 50 segundos |
|---|---:|---:|
| Entradas | 480 | 480 |
| Despachadas | 392 | 405 |
| En toda la planta | 88 | 75 |
| En la cola Espera | 14 | 0 |

Las 14 bandejas en espera ya forman parte de las 88 pendientes. ¿Dónde están las 75 pendientes cuando la cola está vacía? Revisa las estaciones y las bandas. Una cola vacía al cierre tampoco demuestra que nadie esperó durante el turno.

## Guion para grabar el tutorial

- **Primer minuto.** Explica qué representa una bandeja y muestra la ruta en 2D.
- **Minutos 1 a 3.** Abre el horno, convierte 900 segundos en 15 minutos y explica Predeterminado.
- **Minutos 3 a 5.** Pausa en la vista 3D y sigue una bandeja hasta Despacho.
- **Minutos 5 a 7.** Compara ambos turnos. Pide al grupo que explique por qué salieron 13 bandejas más.
