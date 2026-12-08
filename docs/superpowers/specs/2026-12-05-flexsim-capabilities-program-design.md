# Programa: usar todas las capacidades de FlexSim en nuestro simulador

*5 de diciembre de 2026. Sale de la revisión a fondo de FlexSim 2026 (`reports/Revisión a fondo de
FlexSim 2026.md`) y de la decisión del usuario: «agrega todo, no cometas errores».*

## Intención

No basta con replicar el modelo de queso. La meta es que cualquier modelo que se haga en FlexSim se
pueda hacer aquí, con resultados correctos y reproducibles. El producto sigue siendo propio: no se
copian nombres de menús, iconos, textos ni el aspecto de FlexSim. Sí se aceptan las mismas
distribuciones y parámetros, para que un ajuste hecho con ExpertFit o un modelo de curso se pueda
escribir tal cual.

## Reglas que valen para todo el programa

- Primero la prueba; Verify en verde (0 advertencias, 0 errores, todas las pruebas correctas).
- Sin paquetes NuGet nuevos ni descargas.
- Interfaz, mensajes y documentación en español; código en inglés.
- Archivo: el escritor usa la versión más baja que conserva el contenido; cada versión nueva va en
  `docs/PERSISTENCE.md` con pruebas de ida y vuelta.
- Misma semilla, mismos resultados. Lo que ya existe consume los mismos números aleatorios que antes,
  así que los proyectos guardados dan las mismas cifras.
- Regresión de la línea L1 (`benchmarks … --line`) de 3 % como máximo.
- Cada incremento: entrada en `DEVELOPMENT.md`, `ROADMAP.md` al día y manuales de usuario.
- Cada cifra estadística nueva se compara con la teoría cuando hay fórmula.

## Orden

Primero lo que usa cualquier modelo y después lo especializado. Dos cimientos desbloquean la mitad
de lo demás: el **sistema de tareas** (pedir, asignar, viajar, cargar, trabajar, descargar, soltar) y
los **eventos y mensajes entre elementos** (disparadores, bitácora, puntos de parada, lógica).

### Nivel 1. Lo que usa cualquier modelo

| Inc. | Entrega | Prueba de aceptación |
|---|---|---|
| 41 | **Distribuciones completas**: las familias continuas y discretas de FlexSim con ubicación, empíricas discreta y continuas, en campos de tiempo, atributos y expresiones; media teórica a la vista | Media y varianza de cada familia contra la teoría con semilla fija; las 19 expresiones de tiempo del queso se escriben con sus parámetros |
| 42 | **Ajuste de distribuciones a datos**: pegar una columna, estimar cada familia por máxima verosimilitud, ordenar por bondad de ajuste (Kolmogórov–Smirnov y Anderson–Darling) y usar la elegida | Muestras sintéticas de parámetros conocidos se recuperan dentro de su error; la familia correcta queda primera |
| 43 | **Reglas de envío completas y jalar piezas**: primero disponible, aleatorio disponible, por porcentaje, por hora del día, por tabla; la máquina siguiente puede jalar según su regla | Con «primero disponible» ninguna pieza espera si hay un destino libre; con jalar, el destino elige por prioridad |
| 44 | **Multiprocesador y contenedores**: pasos en secuencia dentro de una máquina; empacar y desempacar en contenedores que llegan por su propia entrada | La mesa de cuajada procesa un lote a la vez en 4 pasos; la empacadora llena cajas de 10 |
| 45 | **Sistema de tareas y despachador**: operarios que transportan piezas, reglas de reparto, prioridades y preempción | El prensado manda moldes al desmoldado con un operario; con preempción una tarea urgente interrumpe a otra |
| 46 | **Calendario**: fecha y hora de inicio, tiempos con unidad (s, min, h, d), horarios y averías compartidas por varios equipos, días festivos | La corrida dice «12/11/2026 8:00 → 19/11/2026 8:00»; «45 min» vale 2700 s; un horario cierra a varias máquinas |
| 47 | **Disparadores y mensajes**: los momentos de FlexSim (al entrar, salir, terminar, preparar, averiar, reparar, reiniciar, mensaje, temporizador) y mensajes con retraso entre elementos | Un mensaje con retraso llega a su hora exacta; el orden de disparadores es reproducible |

Con el nivel 1 completo se reconstruye el modelo de queso (25 objetos o más) y se compara con el
informe del usuario: 13 lotes, 40 cajas y ciclo medio de 2318,7 min dentro del IC de 30 réplicas.

### Nivel 2. Entender y analizar

| Inc. | Entrega | Prueba de aceptación |
|---|---|---|
| 48 | **Diagnóstico**: lista de próximos eventos, bitácora acotada, puntos de parada por elemento o condición | Con la bitácora encendida o apagada los resultados son idénticos |
| 49 | **Gráficas de curso**: Gantt de estados, recorrido de una pieza, histogramas, salida por hora y por tipo, Sankey de hitos, distancia recorrida, costos | Las cifras de cada gráfica coinciden con las tablas de resultados |
| 50 | **Experimentos guardados**: diseños con nombre, resultados por réplica, optimizador sin rejilla y con restricciones | Un experimento guardado se vuelve a correr y da lo mismo |

### Nivel 3. Datos y lógica

| Inc. | Entrega | Prueba de aceptación |
|---|---|---|
| 51 | **Tablas y listas globales** leídas desde expresiones y reglas; validación de datos | Una tabla de llegadas global alimenta dos entradas |
| 52 | **Excel de ida y vuelta** (`.xlsx` con `System.IO.Compression`, sin paquetes) | La tabla de frecuencias de `probabilidades.xlsx` se importa como empírica |
| 53 | **Lienzo de lógica con fichas**: actividades de proceso aparte de las piezas, subflujos | Una ficha controla un recurso sin ser pieza |
| 54 | **Bibliotecas propias de objetos**: guardar un grupo como elemento reutilizable | Insertar la misma celda dos veces da dos copias independientes |

### Nivel 4. Planta y visual

| Inc. | Entrega | Prueba de aceptación |
|---|---|---|
| 55 | Plano de fondo calibrado con dos puntos, textos, muros y vistas guardadas | Calibrar un plano y medir una distancia conocida |
| 56 | Edición en la vista 3D | Mover un elemento en 3D cambia su posición en 2D |
| 57 | Cintas completas: desvíos, estaciones, sensores y uniones | Un desvío por tipo separa dos productos |
| 58 | Almacén con huecos y preparación de pedidos | Cada pieza ocupa un hueco y sale por pedido |
| 59 | Tráfico en pasillos: un solo sentido y zonas de exclusión | Dos vehículos no ocupan el mismo tramo exclusivo |

### Nivel 5. Módulos especiales

AGV, robots, grúas, elevadores, personas y hospitales, fluidos, mapas, agentes y conexión a PLC.
Cada módulo se diseña por separado antes de implementarlo. El incremento 60 inicia AGV con autonomía, reserva y recarga en la base.

## Lo que no cambia

- Arquitectura en capas: Model → Engine → Application → Infrastructure → Desktop.
- Formato JSON versionado y estricto.
- Las corridas van fuera del hilo de la interfaz.

## Cómo se avanza

Cada incremento tiene su diseño corto en `docs/superpowers/specs/` antes del código. Se implementa
con pruebas primero, se verifica, se mide L1 y se documenta. No se empieza el siguiente con Verify en
rojo.
