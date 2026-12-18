# Hoja de ruta incremental

[Documentación](README.md) · [Inicio](../README.md)

## Estado actual

**SIMETRA Education 1.0.0-RC1.5.2** es la candidata disponible para compilar. La publicación estable depende de la validación en el aula y en un segundo equipo.

El [mapa de arquitectura](arquitectura.html) permite presentar la estructura del simulador sin instalar herramientas adicionales.

Antes del piloto con estudiantes se completaron el [tutorial de panadería](TUTORIAL-PANADERIA.md) y las [pruebas de unidades](INFORME-TIEMPOS.md).

### Criterios propuestos para RC1.5

- Instalar en otro equipo Windows x64 y comprobar que la aplicación abre sin el SDK de desarrollo.
- Observar a un estudiante que complete la [primera práctica](CLASSROOM.md). Registrar tiempo, dudas y ayudas necesarias.
- Comparar los resultados de los ejercicios, guardar y volver a abrir un proyecto.
- Repetir las [pruebas de fluidez](VALIDATION-RC1.3.md) en ambas vistas y registrar el equipo y las pausas.
- Verificar la retirada de la aplicación y la conservación de los trabajos del estudiante.

## Plan de entregas

| Versión | Estado | Entrega |
|---|---|---|
| 0.1 | Implementada | Biblioteca ampliada y objetos especializados |
| 0.2 | Implementada | Propiedades, recetas y configuración avanzada |
| 0.3 | Implementada | Colas, separación, lotes y multiprocesamiento |
| 0.4 | Implementada | Puertos, conexiones y diagnóstico |
| 0.5 | Implementada | Operarios y gestión avanzada de recursos |
| 0.6 | Implementada | Estadísticas sobre la planta |
| 0.7 | Implementada | Dashboards personalizables |
| 0.8 | Implementada | Editor, autoguardado y plantillas |
| 0.9 | Implementada | Validación integral y rendimiento |
| 0.9.1 | Implementada | Sistema visual, iconografía y componentes |
| 0.9.2 | Implementada | Ventana principal, menús y barras de herramientas |
| 0.9.3 | Implementada | Biblioteca con 24 modelos y miniaturas 3D |
| 0.9.4 | Implementada | Inspector contextual |
| 0.9.5 | Implementada | Construcción interactiva en 3D |
| 0.9.6 | Implementada | Paneles flotantes y acoplables |
| 0.9.6.1 | Implementada | Unidades de tiempo, duraciones y reloj configurable |
| 0.9.7 | Implementada | Tableros avanzados y pestañas |
| 0.9.8 | Implementada | Temas y preferencias |
| 0.9.8.1 | Implementada | Robot industrial, puente grúa y elevador fijos (61 a 63) |
| 0.9.8.2 | Implementada | Personas y fluidos (64 y 65) |
| 0.9.9 | Implementada | [Usabilidad, rendimiento y compatibilidad](VALIDATION-099.md) |
| 0.9.9.1 | Implementada | [Fluidez educativa en 2D y 3D y auditoría de los 33 objetos](VALIDATION-0991.md) |
| 0.9.9.2 | Implementada | [Primera simulación guiada, ejemplos por nivel y fluidez](VALIDATION-0992.md) |
| 1.0.0-RC1.1 | Implementada | [Auditoría funcional y correcciones](AUDIT-RC1.1.md) |
| 1.0.0-RC1.2 | Implementada | [Validación matemática y comparación con FlexSim](VALIDATION-RC1.2.md) |
| 1.0.0-RC1.3 | Implementada | [Rendimiento e interacción en clases](VALIDATION-RC1.3.md) |
| 1.0.0-RC1.4 | Implementada | [SIMETRA Education, instalador y documentación](SIMETRA-RC1.4.md) |
| 1.0.0-RC1.5.1 | Implementada | [Auditoría de estabilidad y diez ejercicios](STABILITY-RC1.5.1.md) |
| 1.0.0-RC1.5.2 | Implementada | Instalador e integración con Windows |
| 1.0.0-RC1.5.3 | Prevista | Validación educativa con estudiantes |
| 1.0.0-RC1.5.4 | Prevista | Compatibilidad, rendimiento y distribución en otro equipo |
| 1.0.0-RC1.5.5 | Prevista | Revisión final antes del lanzamiento |
| 1.0 | Prevista | Primera versión estable distribuible |

La 0.9 valida recorridos, comprueba la recuperación y reproducción de las cuatro plantillas y reduce el costo de consultar indicadores en plantas grandes.

La 0.8 incorpora cuatro plantillas, alineación y distribución de equipos y copias locales de recuperación cada 30 segundos.

La 0.7 guarda un tablero por proyecto con métricas por equipo, títulos editables, orden y fijaciones sobre la planta. Usa las estadísticas de la 0.6.

La 0.5 incorpora prioridad de máquina, despacho de operarios fijos, reasignación de trayectos individuales, reglas de recursos compartidos y monitor de solicitudes.

La 0.4 añade puertos numerados, edición de rutas, avisos de conexión y un monitor de entregas y bloqueos. Los ciclos se notifican cuando se agotan los eventos y hay dependencias únicas de espera.

La entrega 0.3 incorpora grupos estables en colas bloqueadas, avance y vencimiento del lote, separación por función, reordenación de etapas y detalle del Gantt para máquinas de un puesto.

## Fases 1 y 2 de producción

Se incorporaron conjuntos 3D por función con piezas del Factory Kit y bases de colores.

- Implementadas las trece opciones de producción en la biblioteca, con selección, símbolos 2D, modelos 3D y persistencia.
- Incorporadas llegadas agrupadas, liberación de colas por tamaño o plazo, configuración de etapas y equipos, recetas por origen y desempaque parcial.
- Los [contrastes de RC1.2](VALIDATION-RC1.2.md) cubren escenarios concretos. Falta ampliar esa validación al conjunto de estaciones especializadas.

El usuario autorizó avanzar paso a paso hacia capacidades comparables a FlexSim, priorizando
resultados correctos, claridad, memoria/rendimiento medidos y mantenimiento. Cada entrega se
verifica antes de ampliar el alcance; estas etapas no significan que ya exista paridad funcional.

## Disponible

La comparación de escenarios detecta semillas compartidas sin pareo completo y explica cuándo se omite el intervalo de la diferencia.

Configuración, herramientas de planta y análisis comparten el estilo del editor. Las vistas de resultados se agrupan por corrida, gráficas y comparación.

Construir dispone de laterales acoplables con Biblioteca, Modelo y Propiedades. El plano guía la creación de conexiones y Diagnóstico permite localizar salidas pendientes.

Lienzo de fichas en Construir, con subflujos y reservas de unidades de un recurso compartido con la planta (incremento 53).

Calendario determinista, línea básica y redes, capacidades/bloqueo/rutas, estadísticas acumuladas,
persistencia v1/v2, editor 2D, deshacer/rehacer acotado, selección múltiple, copiar/pegar y acciones
de grupo. Las bibliotecas de objetos guardan una selección en un archivo de celda e insertan copias independientes. Flujos aleatorios propios (xoshiro256**) por Id de nodo y propósito.
Distribuciones en todos los tiempos, atributos y expresiones: constante, uniforme, exponencial con
ubicación, triangular, normal, tablas empíricas exacta y continuas, y 29 familias de FlexSim (gamma,
Erlang, Weibull, lognormales, log-logística, Pearson, Johnson, beta, logística, valor extremo, Poisson,
binomial, geométrica, hipergeométrica, entre otras), con media y desviación a la vista.
Reglas de envío al primer destino libre, al azar entre los libres y por número de conexión calculado.
Las colas, máquinas y almacenes pueden jalar por orden de entrada, espera, prioridad o expresión.
Tipos de entidad: reparto por peso en entradas, regla «Según tipo», tiempos de máquina por tipo y resultados por tipo.
Averías de máquinas: tiempo entre averías y de reparación con distribución, interrupción y reanudación.
Tiempos de preparación: al cambiar de tipo o antes de cada entidad.
Máquinas por lotes: tamaño de lote y espera máxima, un tiempo de proceso por lote.
Ensamblar, separar, empacar piezas originales y recuperarlas mediante contenedores. Las máquinas pueden trabajar una secuencia de etapas después del tiempo base.
Réplicas con semillas consecutivas, calentamiento y resultados como media ± IC 95 %.
Operarios (Nivel 2): grupos compartidos que preparan, procesan y trasladan piezas. Las tareas se despachan por orden, prioridad o prioridad con interrupción antes de recoger.
Cintas transportadoras con acumulación, sensores y estaciones. Desvíos según tipo y uniones con reglas de entrada.
Transportadores: vehículos compartidos que viajan según la distancia del plano.
Control de corrida: pausar, continuar, avanzar por eventos y reiniciar, viendo la planta en cada instante.
Observación 2D: velocidad elegida, parar en un tiempo y planta animada (cintas, vehículos, máquinas, colas).
Operarios que caminan hasta la máquina según la distancia del plano.
Caminos: pasillos entre puntos de paso para vehículos y operarios, y vuelta a la base al quedar libres.
Varias piezas por viaje y almacenes (estanterías con bahías, niveles y estancia mínima).
Máquinas con varias piezas a la vez (puestos independientes) y turnos que se repiten por ciclo.
Entradas con horario de llegadas o con tabla de llegadas (hora, cantidad y tipo, repetible).
Tipos de producto con nombre, color y prioridad; atributos numéricos sorteados en la entrada, rutas
«Según atributo» con condiciones y tiempo de máquina multiplicado por un atributo.
Series en 200 intervalos (calentamiento incluido), exportación de las tablas a CSV y comparación de
escenarios guardados (diferencia pareada o de Welch, con IC 95 %). Gráficas durante la corrida,
barras de estados de máquinas e informe HTML imprimible con indicadores, gráficas y escenarios.
Diagnóstico en Ejecutar con agenda de próximos eventos, bitácora limitada y puntos de parada por
elemento o condición.
Gráficas de curso en Analizar e informe HTML: Gantt, recorrido, histogramas, producción por hora y tipo,
flujo, distancias y costos por elemento. Las tarifas se guardan con el proyecto.
Lógica visual con bloques en la misma planta: Asignar (fijar o sumar atributos, cambiar el tipo),
Esperar (menos de N en otro elemento o grupos de N), recursos con Tomar y Soltar, y Sincronizar.
Lógica propia con etiquetas de elemento, expresiones numéricas para rutas y tiempos de proceso, y
disparadores de entrada, salida, máquina, reinicio, mensajes con demora y temporizadores.
Vista 3D de la misma planta (3D de WPF, sin paquetes): mirar y seleccionar con cámara orbital, baliza
de estado en las máquinas y piezas en colas, cintas, almacenes, bloques y carros, operarios y pasillos;
modelos OBJ opcionales escalados a la huella, con respaldo a formas simples.
Interfaz por modos (Construir · Ejecutar · Analizar) con planta a todo ancho y pantalla completa.
Menú de objetos buscable y fijable, lista para buscar y centrar equipos e inspector plegable.
Planta a escala en metros, con reglas, cotas y ajuste a la cuadrícula.
La corrida se ejecuta en un hilo independiente y publica el estado de la planta.
Parámetros del modelo (operarios de un grupo, velocidad de cinta, tiempo base de máquina, capacidad de
cola, puestos de máquina, vehículos e intervalo de llegada) y valores libres leídos en las expresiones;
variantes con valores alternativos, ejecutadas una a una y registradas en Escenarios.
Medidas propias con objetivo, hitos entre dos elementos, barridos de hasta tres parámetros y
optimizador con rejilla o búsqueda adaptativa, restricciones y comparaciones pareadas de Bonferroni.
Experimentos guardados con diseño reproducible y resultados por réplica en el archivo del proyecto.
Validación contra teoría de colas (M/M/1, Erlang C, Pollaczek–Khinchine, redes de Jackson y
prioridades de Cobham): 37 cifras dentro de su intervalo; detalle en STATISTICS.md.

## Programa de capacidades integrado

FlexSim se usó como referencia al diseñar los siguientes incrementos.
El programa por niveles está en
`docs/superpowers/specs/2026-12-05-flexsim-capabilities-program-design.md`:

1. Lo que usa cualquier modelo (incrementos 41 a 47): distribuciones completas (hecho en el 41),
   ajuste a datos (hecho en el 42), reglas de envío y jalar (hecho en el 43), multiprocesador y contenedores (hecho en el 44), sistema de tareas y
   despachador (hecho en el 45), calendario y horarios compartidos (hecho en el 46), disparadores y mensajes (hecho en el 47).
2. Entender y analizar (48 a 50): diagnóstico (hecho en el 48), gráficas de curso (hecho en el 49) y experimentos guardados (hecho en el 50).
3. Datos y lógica (51 a 54): tablas globales (hecho en el 51), Excel (hecho en el 52), lienzo de fichas (hecho en el 53) y bibliotecas de objetos (hecho en el 54).
4. Planta y visual (55 a 59): plano calibrado (hecho en el 55), movimiento de objetos en 3D (hecho en el 56), sensores, estaciones y uniones de cintas (hecho en el 57), huecos y pedidos (hecho en el 58) y tráfico en pasillos (hecho en el 59).
5. Módulos especiales: autonomía y recarga de AGV (60), robot industrial (61), puente grúa (62) y elevador (63) ya disponibles. Los tres últimos son estaciones fijas con ciclo de tres fases. Pendientes personas, fluidos, mapas, agentes y PLC.

La [validación de los incrementos 41 a 60](VALIDATION-41-60.md) incluye la optimización de la edición 2D y 3D y tres comparaciones deterministas con FlexSim 2026. La [RC1.2](VALIDATION-RC1.2.md) incorpora llegadas aleatorias registradas y operarios compartidos sin desplazamiento.

## Registro histórico de propuestas

Esta lista recoge ideas y estados de distintas etapas. La tabla de entregas al comienzo de esta página determina el alcance vigente.

1. Control de corrida: sesión propia, pausa/continuar/reiniciar, avance por eventos, parar en un
   tiempo, refresco acotado y puntos de parada por elemento o condición ya disponibles.
2. Observación 2D: estados y contadores durante la ejecución, velocidad, animación de lo simulado y
   modo sin gráficos y colores por tipo ya disponibles. Pendiente: colorear por atributo, leyenda de
   colores y grabar video.
3. Variabilidad: distribuciones de llegadas/servicio, generadores reproducibles independientes,
   horarios y tablas de llegadas ya disponibles. El intervalo cuenta desde la salida de la entrada,
   como en FlexSim (con una cola sin límite después no se pierden llegadas). Pendiente: intervalo
   distinto por periodo y secuencias de tipos. Las tablas admiten intercambio con Excel.
4. Productos con atributos: tipos, destinos y tiempos por tipo, nombres, colores y prioridad por tipo,
   atributos numéricos fijados en la entrada, rutas según condiciones y tiempo × atributo ya
   disponibles, y atributos que cambian en el camino con el bloque Asignar. Pendiente: atributos de
   texto y estadísticas por atributo. Las expresiones numéricas entre atributos ya están disponibles.
5. Operaciones industriales: averías, preparaciones, lotes, ensamblaje, separación, varias piezas a
   la vez, horarios compartidos entre máquinas y festivos ya disponibles. Quedan por ampliar
   los turnos de operarios y los puestos con tiempos distintos.
6. Recursos compartidos: operarios por grupo, operarios que caminan y vuelta a la base ya
   disponibles junto con prioridad de peticiones y traslados. Pendiente incorporar herramientas.
7. Transporte/almacenamiento: cintas con acumulación, transportadores, pasillos entre puntos de
   paso, vuelta a la base, varias piezas por viaje y almacenes ya disponibles. Pendiente: recoger en
   varios orígenes por viaje, elegir hueco del almacén, cintas sin acumulación o con largo por pieza,
   y rutas que se desvíen automáticamente por congestión. Los pasillos admiten sentido único y exclusión.
8. Lógica visual: bloques Asignar, Esperar, Tomar y Soltar recurso, Sincronizar y recursos ya
   disponibles. Los elementos admiten expresiones y disparadores. El lienzo de fichas permite llamar a
   subflujos y compartir recursos con las piezas. Quedan pendientes las señales entre bloques,
   esperar a una hora, tomar operarios o
   vehículos como recurso, prioridades entre bloques Tomar y emparejar por varios atributos.
9. Análisis/experimentos: calentamiento, réplicas, intervalos de confianza, series acotadas,
   exportación CSV, comparación de escenarios, experimentos en lote, barridos combinados, gráficas en
   vivo, estados de máquinas, informe HTML, medidas propias, hitos, histogramas, Gantt, producción
   por tipo y optimización sobre rejilla o adaptativa con restricciones ya disponibles. Quedan
   la optimización multiobjetivo, las combinaciones en paralelo y la exportación de informes
   completos a Excel. Ya se pueden intercambiar tablas y exportar la bitácora.
10. Vista 3D: la misma planta para mirar, seleccionar y mover elementos, con estados, piezas, carros y
    operarios (modelos OBJ opcionales). Quedan pendientes los modelos propios por elemento,
    glTF, sombras, texto en 3D, recorrido en primera persona, grabar video, animación interpolada entre
    refrescos e importación de referencias espaciales en 3D. El plano de fondo calibrado está disponible en 2D.

En paralelo, completar alineación/renombrado/borradores del editor, navegación accesible del plano,
pruebas de carga visual y mensajes de validación. Incorporar cada una cuando su contrato sea claro;
no introducir sistemas de plugins, microservicios ni estructuras complejas sin mediciones.
