# Prácticas de aula

[Documentación](README.md) · [Manual](EDITOR.md) · [Resultados de referencia](VALIDATION-RC1.2.md)

## Antes de empezar

Con el instalador, los cuatro ejercicios de contraste y los [diez casos de estabilidad](STABILITY-RC1.5.1.md) están en `%LOCALAPPDATA%\Programs\SIMETRA Education RC1.5.2\Ejercicios`. En una copia del repositorio están en [samples/projects](../samples/projects). Para crear la línea básica sin descargar archivos, usa **Ayuda → Mi primera simulación**.

## Primer uso

1. En **Construir**, abre **Archivo → Abrir** y selecciona
   [`samples/projects/reference.sim.json`](../samples/projects/reference.sim.json).
2. Revisa la línea de entrada, cola, máquina y salida. Abre **Propiedades** para configurar un
   equipo o **Configuración** para cambiar el horizonte y la semilla de la corrida.
3. Pulsa **Ejecutar**. Puedes pausar, continuar o avanzar un evento con **Paso**.
4. Abre **Analizar** para consultar resultados y guardar el informe.
5. Usa **Guardar como** para conservar tu propio proyecto en una carpeta de tu elección.

El ejemplo de referencia termina con cuatro salidas, espera media cero y permanencia media de
cuatro segundos. La [guía del editor](EDITOR.md) describe los paneles, los equipos y las
opciones de simulación.

## ¿Cuándo conviene limitar la espera de un grupo?

Puedes abrir los dos proyectos desde **Archivo → Abrir** o reproducir los pasos siguientes.

| Proyecto de ejemplo | Salidas a los 40 s | Pendientes | Permanencia media |
|---|---:|---:|---:|
| [Grupo de tres sin plazo](../samples/projects/ejemplo-cola-0.sim.json) | 3 | 1 | 18 s |
| [Grupo de tres con plazo de 5 s](../samples/projects/ejemplo-cola-5.sim.json) | 4 | 0 | 9 s |

En el primer caso el simulador indica estancamiento porque la última pieza espera un grupo que
ya no puede completarse. La permanencia media solo incluye las piezas terminadas.

1. Abre una copia de la línea de referencia. Conserva las llegadas en los segundos 0, 10, 20 y 30,
   el servicio de 4 segundos y el horizonte de 40 segundos.
2. Selecciona la cola, conserva FIFO y fija el tamaño de grupo en **3**. Deja el plazo vacío,
   aplica los cambios y ejecuta desde el inicio.
3. Comprueba **3 salidas**. El grupo se libera en el segundo 20 y las piezas terminan en
   los segundos 24, 28 y 32. La cuarta pieza queda en la cola.
4. Fija el plazo de la cola en **5 segundos** y reinicia. Cada pieza sale de la cola antes
   de la siguiente llegada. La última termina en el segundo 39 y obtienes **4 salidas**.

## ¿Qué limita la producción?

En la línea inicial, cambia solo el tiempo de la máquina de 4 a 12 segundos. Mantén el horizonte de 40 segundos. Predice las salidas antes de ejecutar y explica qué ocurre con la última pieza.

| Servicio | Salidas | Pendientes | Espera media de las terminadas |
|---|---:|---:|---:|
| 4 s | 4 | 0 | 0 s |
| 12 s | 3 | 1 | 2 s |

Las tres primeras piezas del segundo escenario comienzan en 0, 12 y 24 s. Llegan en 0, 10 y 20 s, así que esperan 0, 2 y 4 s. La cuarta empieza en 36 s y acabaría en 48 s. El horizonte explica por qué aún figura en proceso.

## Cuatro ejercicios para comparar

| Archivo | Pregunta para el estudiante |
|---|---|
| [Autolavado](../samples/projects/rc12-lavado.sim.json) | ¿Por qué quedan seis salidas si llegaron siete autos? |
| [Ventanilla](../samples/projects/rc12-fila.sim.json) | ¿Qué diferencia hay entre espera y permanencia? |
| [Un operario](../samples/projects/rc12-equipo1.sim.json) | ¿Qué impide que ambas máquinas terminen juntas? |
| [Dos operarios](../samples/projects/rc12-equipo2.sim.json) | ¿Cómo puede bajar la utilización y mejorar el tiempo de entrega? |

Para entregar el ejercicio, guarda una copia del proyecto y anota el horizonte, los parámetros que cambiaste, tu predicción y el resultado observado. Contrasta tu interpretación con las [soluciones y cálculos](VALIDATION-RC1.2.md).
