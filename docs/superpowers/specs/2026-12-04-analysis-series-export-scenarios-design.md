# Análisis: series, exportación y escenarios

## Objetivo

Punto 8 del orden acordado (en la hoja de ruta, lo pendiente del punto 9): ver cómo evoluciona la planta
en el tiempo (para elegir el calentamiento y ver transitorios), llevar los resultados a una planilla y
comparar variantes del modelo diciendo si la diferencia es real o ruido. El usuario pidió hacer los
puntos en cadena, con mis decisiones marcadas como corregibles.

## Enfoques considerados

- **Series por intervalos fijos, CSV y escenarios como resultados guardados (elegido).** La corrida se
  parte en 200 intervalos iguales; en cada uno se mide lo mismo que en el periodo medido (media
  ponderada por tiempo, salidas, utilización). Memoria fija, sin importar el horizonte ni los eventos.
  Un escenario es el resultado de un experimento guardado con un nombre; se cambia el modelo, se vuelve
  a ejecutar y se guarda otro. Cubre «¿qué pasa si…?» sin un sistema de parámetros.
- Registro de cada cambio de estado (historial completo): exacto, pero crece con los eventos y no
  cabe en corridas largas; lo descarto por la memoria.
- Experimentador con parámetros (FlexSim Experimenter): escenarios definidos como valores de campos
  del modelo que se corren solos. Más potente, pero necesita referencias a campos y otra interfaz;
  queda para «optimización», después.
- Excel nativo (.xlsx): requiere una biblioteca externa; CSV abre en Excel y en cualquier planilla.

## Comportamiento

### Series

- Cada réplica se mide en 200 intervalos iguales de 0 al horizonte (calentamiento incluido, para poder
  elegirlo). Por intervalo: «En el sistema» (media ponderada), «Salidas por hora», el contenido medio
  de cada elemento (salvo puntos de paso) y la utilización de máquinas, grupos de operarios y de
  transportadores.
- Con varias réplicas la serie es la media de las réplicas en cada intervalo (el método de Welch para
  ver dónde termina el transitorio). Mientras se observa la réplica 1 en pausa, la serie llega hasta
  donde va la corrida.
- Medir por intervalos no cambia ningún resultado: el reloj se detiene en los límites sin agregar
  eventos.
- En Analizar, pestaña «Series»: una gráfica de líneas con la medida elegida, el calentamiento
  sombreado y el valor de cada intervalo al pasar el ratón.

### Exportación

- «Exportar…» en Analizar, después de una corrida terminada: elige un nombre (`resultados.csv`) y
  escribe `resultados-elementos.csv`, `-tipos.csv`, `-replicas.csv`, `-series.csv` y, si hay
  escenarios, `-escenarios.csv`.
- Formato para la planilla del equipo: separador de lista y coma decimal de la configuración regional
  (`;` y `,` en español), UTF-8 con BOM, números completos sin separador de miles, una columna para la
  media y otra para el semiancho, porcentajes en %. Lo que no existe queda vacío; un valor fuera del
  rango de double se escribe «fuera de rango».

### Escenarios

- En Analizar, «Guardar como escenario» (con nombre, «Escenario N» por defecto) guarda el resultado del
  experimento terminado. Hasta 10; se quitan uno a uno y se borran al abrir o crear otro proyecto. No
  se guardan en el archivo del proyecto (son resultados, no modelo).
- Pestaña «Escenarios»: una fila por escenario con réplicas, salidas por hora, en el sistema, espera
  media, permanencia media y una medida de elemento a elegir (utilización o contenido medio). Debajo
  de cada escenario, su diferencia con el primero («Base», o el que se elija) como `Δ ± IC 95 %`, y una
  columna «Diferencias claras» con las medidas cuyo intervalo no contiene el 0.
- Con las mismas semillas y réplicas, la diferencia es pareada (réplica k contra réplica k: los números
  aleatorios comunes reducen el ruido). Si no, intervalo de Welch. Con una réplica no hay intervalo y
  ninguna diferencia es «clara».

## Datos

- Application: `RunSeries` (intervalo, medidas, valores, réplicas promediadas), grabado por
  `SeriesRecorder` en `ProjectRunner` y `RunSession`; `ExperimentResult.Series`; `RunSession.Series`.
  `ResultsCsv` arma las tablas como texto; `ScenarioComparison` calcula diferencias pareadas o de Welch.
- Desktop: pestañas «Series» y «Escenarios», «Exportar…» y «Guardar como escenario» en Analizar.

## Fuera de alcance

Experimentador con parámetros, optimización, gráficas de tortas o histogramas, series por tipo,
guardar escenarios en el proyecto, elegir cuántos intervalos, exportar a .xlsx.

## Decisiones mías (corregibles)

- 200 intervalos fijos por corrida, calentamiento incluido.
- Con réplicas, la serie es la media por intervalo; no se guarda cada réplica.
- CSV con la configuración regional (`;` y coma decimal), un archivo por tabla.
- Exportar y guardar escenarios solo con la corrida terminada.
- Escenarios en memoria, hasta 10, borrados al cambiar de proyecto.
- Diferencia pareada cuando coinciden semillas y réplicas; Welch en otro caso.
