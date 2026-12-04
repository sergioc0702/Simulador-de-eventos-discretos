# Hoja de ruta incremental

El usuario autorizó avanzar paso a paso hacia capacidades comparables a FlexSim, priorizando
resultados correctos, claridad, memoria/rendimiento medidos y mantenimiento. Cada entrega se
verifica antes de ampliar el alcance; estas etapas no significan que ya exista paridad funcional.

## Disponible

Calendario determinista, línea básica y redes, capacidades/bloqueo/rutas, estadísticas acumuladas,
persistencia v1/v2, editor 2D, deshacer/rehacer acotado, selección múltiple, copiar/pegar y acciones
de grupo. Flujos aleatorios propios (xoshiro256**) por Id de nodo y propósito.
Distribuciones de llegadas y de proceso (constante, uniforme, exponencial, triangular, normal, empírica).
Tipos de entidad: reparto por peso en entradas, regla «Según tipo», tiempos de máquina por tipo y resultados por tipo.
Averías de máquinas: tiempo entre averías y de reparación con distribución, interrupción y reanudación.
Tiempos de preparación: al cambiar de tipo o antes de cada entidad.
Máquinas por lotes: tamaño de lote y espera máxima, un tiempo de proceso por lote.
Ensamblar (receta por tipo → producto) y separar (una pieza → varias, con tipo nuevo opcional).
Réplicas con semillas consecutivas, calentamiento y resultados como media ± IC 95 %.
Operarios (Nivel 2): grupos compartidos que las máquinas piden para procesar, preparar o ambos.
Cintas transportadoras con acumulación: largo, velocidad y espacio entre piezas.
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
Lógica visual con bloques en la misma planta: Asignar (fijar o sumar atributos, cambiar el tipo),
Esperar (menos de N en otro elemento o grupos de N), recursos con Tomar y Soltar, y Sincronizar.
Lógica propia con etiquetas de elemento, expresiones numéricas para rutas y tiempos de proceso, y
disparadores de entrada y salida.
Vista 3D de la misma planta (3D de WPF, sin paquetes): mirar y seleccionar con cámara orbital, baliza
de estado en las máquinas y piezas en colas, cintas, almacenes, bloques y carros, operarios y pasillos;
modelos OBJ opcionales escalados a la huella, con respaldo a formas simples.
Interfaz por modos (Construir · Ejecutar · Analizar) y planta dibujada a escala en metros, con reglas,
cotas y ajuste a la cuadrícula. La vista muestra el estado final, con ejecución independiente del hilo gráfico.
Parámetros del modelo (operarios de un grupo, velocidad de cinta, tiempo base de máquina) y variantes
con valores alternativos, ejecutadas una a una y registradas en Escenarios.

## Próximas entregas

1. Control de corrida: sesión propia, pausa/continuar/reiniciar, avance por eventos, parar en un
   tiempo y refresco acotado ya disponibles. Pendiente: puntos de parada por elemento o condición.
2. Observación 2D: estados y contadores durante la ejecución, velocidad, animación de lo simulado y
   modo sin gráficos y colores por tipo ya disponibles. Pendiente: colorear por atributo, leyenda de
   colores y grabar video.
3. Variabilidad: distribuciones de llegadas/servicio, generadores reproducibles independientes,
   horarios y tablas de llegadas ya disponibles. El intervalo cuenta desde la salida de la entrada,
   como en FlexSim (con una cola sin límite después no se pierden llegadas). Pendiente: intervalo
   distinto por periodo, secuencias de tipos y tablas leídas de archivos.
4. Productos con atributos: tipos, destinos y tiempos por tipo, nombres, colores y prioridad por tipo,
   atributos numéricos fijados en la entrada, rutas según condiciones y tiempo × atributo ya
   disponibles, y atributos que cambian en el camino con el bloque Asignar. Pendiente: atributos de
   texto y estadísticas por atributo. Las expresiones numéricas entre atributos ya están disponibles.
5. Operaciones industriales: averías, preparaciones, lotes, ensamblaje, separación, varias piezas a
   la vez y turnos ya disponibles. Pendiente: horarios compartidos entre máquinas, días festivos,
   turnos de operarios y puestos con tiempos distintos.
6. Recursos compartidos: operarios por grupo, operarios que caminan y vuelta a la base ya
   disponibles. Pendiente: herramientas, prioridades entre peticiones y tareas de traslado.
7. Transporte/almacenamiento: cintas con acumulación, transportadores, pasillos entre puntos de
   paso, vuelta a la base, varias piezas por viaje y almacenes ya disponibles. Pendiente: recoger en
   varios orígenes por viaje, elegir hueco del almacén, cintas sin acumulación o con largo por pieza,
   y pasillos de un solo sentido o con congestión.
8. Lógica visual: bloques Asignar, Esperar, Tomar y Soltar recurso, Sincronizar y recursos ya
   disponibles. Los elementos también admiten expresiones y disparadores. Pendiente: lienzo de lógica
   aparte con fichas que no son piezas, señales entre bloques, esperar a una hora, tomar operarios o
   vehículos como recurso, prioridades entre bloques Tomar y emparejar por varios atributos.
9. Análisis/experimentos: calentamiento, réplicas, intervalos de confianza, series acotadas,
   exportación CSV, comparación de escenarios, experimentos en lote, barridos, gráficas en vivo,
   estados de máquinas e informe HTML ya disponibles. Pendientes la optimización, las series por tipo
   y la exportación a .xlsx.
10. Vista 3D: la misma planta en 3D para mirar y seleccionar, con estados, piezas, carros y operarios,
    ya disponible (modelos OBJ opcionales). Pendiente: editar en 3D, modelos propios por elemento,
    glTF, sombras, texto en 3D, recorrido en primera persona, grabar video, animación interpolada entre
    refrescos e importación de referencias espaciales (planos de fondo).

En paralelo, completar alineación/renombrado/borradores del editor, navegación accesible del plano,
pruebas de carga visual y mensajes de validación. Incorporar cada una cuando su contrato sea claro;
no introducir sistemas de plugins, microservicios ni estructuras complejas sin mediciones.
