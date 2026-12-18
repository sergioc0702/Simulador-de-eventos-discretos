# SIMETRA Education · Manual del editor 2D y 3D

[Documentación](README.md) · [Inicio](../README.md)

## Consulta rápida

| Tarea | Secciones |
|---|---|
| Empezar | [Primera simulación](#tu-primera-simulación) · [Construir una planta](#construir-una-planta) · [Vista 3D](#vista-3d) |
| Configurar | [Unidades de tiempo](#unidades-de-tiempo-de-la-0961) · [Llegadas](#llegadas-por-horario-o-por-tabla) · [Distribuciones](#distribuciones) |
| Conectar | [Puertos](#puertos-y-conexiones-en-la-04) · [Reglas de salida](#reglas-de-salida-y-jalar-piezas) · [Diagnóstico](#diagnóstico-de-la-corrida) |
| Asignar recursos | [Operarios](#operarios-que-caminan) · [Transportadores](#transportadores) · [Almacenes](#almacenes) |
| Ejecutar | [Controles de corrida](#controles-de-corrida) · [Experimentos](#experimentos-guardados) · [Variantes](#variantes-del-modelo) |
| Analizar | [Tableros](#tableros-de-la-097) · [Exportación](#series-exportación-y-escenarios) · [Indicadores y cálculos](STATISTICS.md) |
| Recuperar trabajo | [Plantillas y recuperación](#plantillas-organización-y-recuperación-en-la-08) · [Historial de edición](#deshacer-y-rehacer) |

Consulta la versión en **Ayuda → Acerca de SIMETRA**. Guardar como propone .simetra. Con Guardar, los proyectos existentes conservan la extensión .sim.json. [Instalación y ejercicios](SIMETRA-RC1.4.md).

## Fluidez de la vista 3D

En equipos con capacidad gráfica limitada, al ver la planta completa puedes notar que la imagen se suaviza durante el movimiento a partir de 20 objetos. Con 50 o más, también aparecen figuras más sencillas. Acércate a una estación para verla en detalle. También puedes pausar y dejar quieta la cámara un instante. Los indicadores y los resultados siguen usando los mismos datos.

## Tu primera simulación

**Objetivo.** Construye una línea y descubre si la máquina alcanza a atender todas las piezas.

1. Pulsa **Empezar guía**. Si tienes cambios pendientes, elige si quieres guardarlos antes de iniciar un proyecto nuevo.
2. Usa los botones de la franja para agregar **Entrada → Cola → Máquina → Salida**. También puedes agregarlos desde la biblioteca en ese orden. La entrada crea cuatro piezas, una cada 10 segundos. La máquina tarda 4 segundos por pieza.
3. Pulsa **Conectar** en la guía para cada tramo o usa **Conectar** en la barra y selecciona primero el origen y luego el destino. Si te equivocas, pulsa **Ctrl+Z**. La guía se ajusta a la planta.
4. Antes de ejecutar, trata de predecir cuántas piezas terminarán en 40 segundos. Pulsa **Ejecutar**. La práctica usa velocidad 5×. Puedes pausar y continuar.
5. Comprueba que hay cuatro salidas y ninguna pieza pendiente. Cada pieza tarda 4 segundos, sin esperar en la cola. Pasa el puntero por los títulos de los indicadores para consultar su significado.

**Prueba otra situación.** Termina la guía, vuelve a Construir y cambia el tiempo de la máquina a 12 segundos. Pulsa **Aplicar** y ejecuta de nuevo. Las salidas se producen en los segundos 12, 24 y 36. ¿Dónde está la cuarta pieza al terminar?

**Cerrar** oculta la guía y conserva la planta. **Ayuda → Mi primera simulación** permite empezar otra práctica. **Archivo → Nuevo desde plantilla** ofrece dos ejemplos iniciales, tres intermedios y dos avanzados.

## Diagnóstico de rutas y válvulas

- **Peso cero.** En los envíos ponderados y aleatorios entre destinos disponibles, una ruta de peso cero no recibe piezas. Si es el único camino hacia un equipo, el diagnóstico de Construir indica que no le llegan piezas. Asigna un peso positivo si quieres utilizar ese camino.
- **Válvula cerrada.** Puedes mantener el cierre para observar el llenado del tanque. Si la simulación se estanca, consulta las conexiones y localiza la válvula que impide avanzar. Para repetir la corrida con paso de líquido, vuelve a Construir, selecciona la válvula, desmarca **Válvula cerrada** y pulsa **Aplicar**.

## Planta de auditoría

Abre [auditoria-33.sim.json](../samples/projects/auditoria-33.sim.json) y pulsa **Ajustar**. La línea superior usa un recurso, un operario y un vehículo. La segunda hilera continúa de derecha a izquierda con procesamiento y clasificación. Debajo están las líneas de ensamble y empaque. La última hilera separa la senda del circuito de agua. Localiza `salida_6` para comprobar las cuatro personas y `salida_7` para comprobar los cuatro litros. El recuento global sirve para verificar la ejecución y combina unidades distintas.

## Buscar y localizar equipos

1. Abre la biblioteca en **Construir** y escribe parte del nombre o del grupo. Puedes combinar palabras en cualquier orden, omitir tildes y usar mayúsculas. Por ejemplo, `tuberia fluido` encuentra **Tubería**.
2. Pulsa **Enter** para agregar la primera coincidencia. Con la búsqueda vacía o sin coincidencias, Enter deja la planta intacta. Algunos objetos también reconocen nombres en inglés como `tank`, `valve`, `pipe` y `walkway`.
3. Para localizar algo que ya existe, abre el inventario. Combina el tipo y parte del identificador, por ejemplo `valvula 2`. Pulsa **Enter** para centrar el primer equipo sin cambiar el zoom. Pasa el puntero sobre una fila para ver su tipo especializado.
4. Con el foco en una búsqueda, pulsa **Esc** para limpiar el filtro.

## Personas y fluidos

En **Construir → Biblioteca**, despliega **Personas** o **Fluidos**. Arrastra cada objeto, conecta los elementos en orden y termina con una **Salida** de Básicos.

- **Llegada de personas → Senda peatonal → Salida**. Define el intervalo de llegadas y la cantidad. En la senda configura longitud en metros, velocidad en m/s y separación en metros. El tiempo mínimo entre entradas es separación dividida por velocidad. Cada senda funciona como un carril en un sentido. No hay adelantamientos ni detección de colisiones entre sendas.
- **Entrada de líquido → Tanque → Válvula → Tubería → Salida**. Cada llegada aporta 1 L. El tanque empieza vacío y bloquea el ingreso al llenarse. Para un caudal máximo de 30 L/min, elige segundos e introduce 2 en **Tiempo por litro**. El paso real también depende del suministro y de la capacidad aguas abajo. Marca **Válvula cerrada** y pulsa **Aplicar** antes de iniciar otra corrida para impedir el paso.
- La tubería limita la entrada a velocidad dividida por separación en L/s. Modela paquetes de un litro sin presión, mezcla ni fracciones de litro. La vista 3D muestra el volumen del tanque en proporción a su capacidad.

El motor comparte las rutas de la planta. Mantén las personas y los líquidos en circuitos separados y usa una salida por circuito para interpretar los recuentos. Los informes generales conservan las etiquetas de piezas y suman entidades sin distinguir unidades.

## Manipulación de piezas

En **Construir → Biblioteca → Manipulación**, arrastra un equipo al plano o a la vista 3D. Conecta una entrada, el equipo y una salida. Selecciona el equipo, elige la unidad de tiempo y ajusta los tres tiempos antes de pulsar **Aplicar**.

| Equipo | Primera fase | Traslado | Entrega | Ciclo inicial |
|---|---|---|---|---|
| Robot industrial | Recogida 1 s | Giro 2 s | Depósito 1 s | 4 s |
| Puente grúa | Izado 2 s | Traslado 6 s | Descenso 2 s | 10 s |
| Elevador | Carga 2 s | Elevación 4 s | Descarga 2 s | 8 s |

Los valores iniciales son ejemplos. Incluye en la primera fase el tiempo necesario para posicionar el equipo vacío. El retorno visual se realiza al liberar la pieza. Cada estación conserva una sola pieza durante el ciclo y espera si el destino está bloqueado. Para acumular piezas antes de la estación, añade una cola. En **Más opciones** puedes configurar distribuciones, turnos, operarios y averías. La fase activa y su progreso se muestran en el plano y al seleccionar la estación en 3D.

Estos equipos siguen una trayectoria local con duración indicada por el usuario. No calculan distancias de viaje entre objetos, colisiones, alcance de la pinza ni despacho entre varias plantas. Para recorridos entre puntos del plano utiliza transportadores.

En **Archivo → Nuevo desde plantilla → Robot, puente grúa y elevador**, cada 12 segundos entra una pieza hasta completar tres. Ejecuta 50 segundos. La permanencia media esperada es 22 s y el contenido medio es 1,32 piezas. Cambia la velocidad a **1×** para observar los movimientos.

## Preferencias personales

En **Construir → Editar → Preferencias** elige una categoría. Pulsa **Aplicar** para guardar o **Cancelar** para descartar. **Restablecer valores** prepara los valores iniciales de todas las categorías y requiere **Aplicar**. Para volver a acoplar los paneles utiliza **Vista → Restablecer distribución**.

- **Apariencia** permite elegir Claro, Oscuro o Sistema. Sistema consulta el tema de aplicaciones de Windows al abrir el simulador y al aplicar cambios. El tamaño del texto afecta a los controles que heredan el tamaño base. Las cotas y etiquetas del dibujo conservan su escala.
- **Espacio de trabajo** permite ocultar la cuadrícula 2D sin cambiar el ajuste a la cuadrícula. Si desactivas recordar paneles, al iniciar se usa la distribución predeterminada para el ancho de la ventana.
- **Simulación** fija la velocidad para el próximo inicio. La velocidad de la sesión actual y las unidades del proyecto se mantienen.
- **Gráficos 3D** cambia el fondo alrededor de la planta sin alterar materiales ni iluminación.

Los ajustes se guardan en `%LocalAppData%/Simulador/preferences.json`. La disposición de paneles se conserva en `workspace.json`. Si falta el archivo de preferencias o está dañado, la aplicación usa los valores iniciales.

## Unidades de tiempo de la 0.9.6.1

1. En **Construir → Configuración → Corrida**, elige la unidad del proyecto. El horizonte, el calentamiento y la parada usan esa unidad. Activa **Mostrar reloj como HH:MM:SS** si prefieres tiempo transcurrido. Si hay calendario, prevalece su fecha y hora.
2. Selecciona un objeto. **Tiempo en** muestra la unidad heredada del proyecto. Puedes elegir otra solo para ese objeto. Si no aparece en la vista básica, abre **Más opciones**. Para volver a heredar la unidad, selecciona **Predeterminado (segundos)** o la opción equivalente con la unidad actual. [Practica las cinco opciones](TUTORIAL-PANADERIA.md).
3. Escribe la duración y pulsa **Aplicar**. Si el campo está en minutos, `5`, `300 s` y `00:05:00` representan lo mismo. Al cambiar a segundos se muestra `300`. Un sufijo explícito tiene prioridad sobre la unidad seleccionada.

El formato **HH:MM:SS** acepta más de 24 horas y fracciones de segundo con coma o punto. Por ejemplo, `27:00:00,5` significa 27 horas y medio segundo. Escribe los tres componentes para evitar ambigüedades. Se trata de una duración, sin fecha de calendario.

La selección de unidad se aplica a los campos de duración disponibles en cada objeto, incluidos llegadas, proceso, etapas, preparación, averías, reparación, espera de lotes y colas, estancia, pedidos, puntos de cinta, carga, descarga, recarga y temporizadores. Los intervalos horarios y ciclos conservan sus formatos propios. Las expresiones, las tablas empíricas de valores y pesos y los campos marcados explícitamente en segundos mantienen esa referencia. Velocidades, tarifas, probabilidades y cantidades conservan sus unidades.

Los resultados de espera y permanencia, los indicadores y el tablero usan la unidad del proyecto. La ficha individual usa la unidad del objeto para sus tiempos medios. Las tasas siguen expresadas por hora. El motor y los archivos conservan las duraciones en segundos.

## Paneles flotantes de la 0.9.6

Puedes seguir usando los laterales como antes. Si necesitas más espacio para la planta, pulsa **↗ Separar panel** en la cabecera y arrastra la ventana por la barra de título. Ajusta su tamaño desde los bordes. **Biblioteca** y **Modelo** comparten una ventana. **Propiedades** y **Configuración** se alternan como en la vista acoplada.

Pulsa **↙ Acoplar panel** o cierra la ventana para devolverla a su sitio. La chincheta vuelve a estar disponible. Separar o acoplar conserva los campos pendientes. Cambiar de Construir a Simulación aplica las propiedades como de costumbre.

**F11** oculta los paneles y los recupera al salir de pantalla completa. **Vista → Restablecer distribución** vuelve a acoplarlos todos. La posición de las ventanas flotantes solo se conserva durante la sesión. Al volver a abrir el programa, los laterales recuperan sus preferencias de visibilidad y fijación.

## Inspector contextual de la 0.9.4

En **Construir**, selecciona uno de los 33 objetos. El inspector abre los ajustes básicos de ese objeto. En una máquina de tiempo fijo, escribe el tiempo de proceso y cuántas piezas trabaja a la vez. En una entrada, indica el tiempo entre llegadas y las piezas por llegada. Si ya usas una distribución variable, sus parámetros siguen visibles.

Pulsa **Más opciones** para ver las pestañas que corresponden al objeto. Allí puedes cambiar de distribución, editar recetas, configurar turnos o conectar recursos. **Volver a lo básico** conserva los valores pendientes. Al elegir otro objeto, vuelves a la vista sencilla. Usa **Ampliar** o haz doble clic sobre el equipo en 2D o 3D para trabajar en una ventana redimensionable. Al cerrarla, el borrador vuelve al panel lateral.

| Pestaña | Qué puedes consultar o cambiar |
|---|---|
| General | Identificador y dimensiones de referencia de solo lectura, posición y costos aplicables. |
| Proceso | Llegadas, colas, almacenamiento, cinta o configuración de la estación, incluidas recetas y etapas según la máquina. |
| Flujo | Conexiones, reglas de salida y solicitudes de entrada. En los puntos de paso, tramos de pasillo. |
| Recursos | Operarios, transporte, flotas y unidades disponibles según el equipo. |
| Lógica | Etiquetas, eventos, mensajes y reglas propias de los objetos de control. |
| Estadísticas | Mediciones del objeto y barras de tiempo por estado cuando existen. Los puntos de paso carecen de indicadores de producción. |

Puedes cambiar de pestaña antes de pulsar **Aplicar**. Si aparece un aviso debajo de una cantidad, revisa que sea un entero positivo. **Revertir** descarta las propiedades pendientes. La posición se registra al confirmar las coordenadas y se recupera con **Deshacer**.

Durante la corrida, abre **Simulación → Ficha** y selecciona distintos objetos para comparar sus lecturas. La ficha destaca los recuentos, tiempos o utilización disponibles. Abre **Más indicadores** para consultar tasas y ocupación o contenido medios. La ficha usa la primera réplica y excluye el calentamiento. Reiniciar la corrida borra las mediciones.

## Biblioteca visual de la 0.9.3

Abre **Construir → Agregar** y elige una miniatura. Las categorías separan básicos, especializados, transporte, recursos y pasillos y lógica. Busca por nombre o por alias como Processor, Combiner y Separator. Intro inserta el primer resultado y el arrastre permite colocarlo en 2D o 3D. En 3D usa **Mover 3D** para reposicionarla.

## Menús y barra de herramientas de la 0.9.2

El nombre del proyecto aparece en el centro de la cabecera y el estado de guardado a la derecha. La fila blanca reúne los menús y las tres pestañas de modo.

| Menú | Acciones |
|---|---|
| Archivo | Crear, abrir, guardar, elegir plantilla y recuperar copias |
| Editar | Historial, selección, portapapeles, alineación y celdas en Construir |
| Vista | Cambiar entre 2D y 3D, ajustar la planta, mostrar paneles y restablecer la distribución |
| Modelo | Cambiar de modo, avanzar, pausar, reiniciar y ajustar a la cuadrícula |
| Datos | Abrir Construir en la pestaña de corrida, parámetros, tablas, variantes o medidas |
| Análisis | Abrir resultados o tablero, guardar escenarios y exportar CSV o HTML |
| Ayuda | Consultar atajos de teclado |

Usa **Organizar** para alinear dos objetos o distribuir tres o más. En ventanas estrechas desaparecen primero los accesos rápidos de archivo y después los de historial. Las acciones permanecen en los menús y conservan sus atajos. F11 oculta la cabecera y mantiene los controles de corrida. Pulsa F11 o Esc para salir.

## Referencias visuales de la 0.9.1

El subrayado turquesa identifica el modo activo. El botón verde con un triángulo permite ejecutar o continuar. Los paneles de exploración y propiedades tienen cabeceras en azul verdoso. La selección en el plano y el contorno de la base en 3D comparten el acento turquesa. Las balizas de los equipos conservan su significado.

## Validación de recorridos en la 0.9

Abre **Construir → Vista → Mostrar u ocultar diagnóstico**. Si falta alguna conexión de salida, completa primero esos puertos. Una sola conexión pendiente puede dejar aislada una línea entera.

Cuando los puertos están completos, el panel busca rutas desde las entradas y hacia las salidas. Pulsa **Ir al elemento** para examinar una rama aislada o un circuito cerrado. Los avisos permiten conservar un circuito intencional. El análisis excluye recursos, grupos de transporte, operarios y puntos de paso.

La comprobación usa las conexiones dibujadas. Para verificar las condiciones de envío, los horarios y la disponibilidad de recursos, ejecuta la corrida y revisa el diagnóstico en **Simulación**.

## Plantillas, organización y recuperación en la 0.8

En **Construir → Archivo → Nuevo desde plantilla** elige una de las siete plantillas de producción, manipulación, personas o fluidos. Cada modelo se abre como una copia pendiente de guardar. Usa **Ctrl+S** para elegir su destino.

En **Editar → Organizar selección** puedes alinear dos o más equipos en la fila superior o en la columna izquierda del grupo. Para distribuirlos selecciona al menos tres. Los extremos se mantienen fijos y el resto queda a intervalos iguales en el eje elegido. Revisa posibles superposiciones y distancias de recorrido. **Ctrl+Z** revierte la operación completa.

### Recuperar después de un cierre inesperado

1. Al iniciar, revisa el aviso de copias disponibles. Abre **Construir → Archivo → Recuperar copia**.
2. Ordena por fecha de modificación y elige la copia de la sesión que buscas. El nombre incluye la fecha de creación y un identificador único.
3. Revisa el modelo y guárdalo con un nombre nuevo. La copia recuperada de una sesión anterior sigue disponible en la carpeta hasta que la retires manualmente.

El autoguardado se activa al iniciar y se puede desactivar para la sesión desde **Archivo**. Allí se indica la última copia o el motivo de un fallo. Cada 30 segundos se comprueban los cambios si el editor está libre. Se incluyen los valores válidos del inspector y la configuración general. Un borrador inválido deja pendiente la actualización y conserva la última copia válida. Las corridas activas y otras operaciones ocupadas aplazan el guardado.

Guardar, descartar al cambiar de proyecto o cerrar normalmente retira la copia de la sesión actual. Guarda explícitamente antes de salir si quieres conservar los cambios.

## Tableros de la 0.9.7

En **Simulación → Tablero** pulsa **+**. Puedes empezar en blanco o generar tarjetas para los equipos compatibles que contiene la planta en ese momento.

| Plantilla | Indicadores |
|---|---|
| Producción | Piezas recibidas, tasa por hora y permanencia media de cada salida. |
| Recursos | Porcentaje de uso de máquinas, operarios, flotas y recursos. |
| Cuellos de botella | Contenido y espera medios de las colas y porcentaje de bloqueo de las máquinas. |

Pulsa una pestaña para cambiar de tablero. **⋯** junto a **+** permite cambiar su nombre, exportarla como informe HTML con imágenes incluidas o eliminarla. Siempre queda una pestaña. Los proyectos anteriores abren sus tarjetas en **Mi tablero**.

El menú **⋯** de cada tarjeta permite guardar su imagen PNG y cambiar la presentación. El valor principal resume la medición indicada por el título. Las líneas y barras muestran intervalos completos de la primera réplica posteriores al calentamiento. En una tarjeta de producción, cada barra cuenta las piezas de ese intervalo y la línea acumula las piezas de los intervalos completos. En las tasas, cada punto expresa la producción del intervalo por hora. El histograma agrupa los valores de los intervalos por frecuencia. Sus barras no representan duraciones de piezas individuales. El gráfico circular compara la utilización o el bloqueo con el resto del tiempo.

El simulador divide el horizonte en 200 intervalos iguales. Si el calentamiento termina en medio de un intervalo, el primer punto corresponde al siguiente intervalo completo. La cifra principal incluye el tiempo medido desde que termina el calentamiento. Las esperas y permanencias siguen la unidad del proyecto. Los puntos de paso no tienen métricas de producción.

### Personalizar tarjetas

1. Abre **Simulación → Tablero** en 2D o 3D. Selecciona un objeto de la planta.
2. Pulsa **Añadir** y elige una métrica. El menú ofrece las que corresponden al objeto y omite las que ya están en la pestaña. Puedes repetir la métrica en otra pestaña.
3. Para comparar la producción con la carga de la máquina, añade **Piezas recibidas** y **Tasa acumulada por hora** de la salida y **Utilización** de la máquina. En la línea de referencia a los 40 segundos verás 4 piezas, 360 por hora y 40 %.
4. Escribe sobre el título y pulsa Intro para confirmar o Esc para cancelar. Arrastra el asa de la izquierda para reordenar una tarjeta y el borde inferior de su gráfica para cambiar la altura. También puedes usar **⋯ → Subir**, **Bajar** o **Quitar tarjeta**. Puedes deshacer y rehacer los cambios.
5. Guarda el proyecto. Al abrirlo de nuevo, activa **Tablero** para recuperar las tarjetas. El panel comparte espacio con gráficos en vivo y diagnóstico. Abrir uno cierra el anterior.

El tablero muestra la primera réplica. La tasa acumulada usa el tiempo medido tras el calentamiento. La tasa del último intervalo espera un intervalo completo. **Sin datos** indica que aún falta una medición válida. Reiniciar limpia los valores.

Si eliminas un equipo, sus tarjetas muestran **Objeto eliminado**. Deshacer recupera el vínculo. Si creas un equipo nuevo con el mismo identificador, retira las tarjetas antiguas y añade las del nuevo equipo.

## Estadísticas sobre la planta en la 0.6

1. En **Simulación**, activa **Indicadores** junto a los botones 2D y 3D. Selecciona una máquina, cola, salida u otro equipo para consultar su tarjeta y el detalle inferior.
2. Pulsa **Fijar** y selecciona otro elemento para comparar ambos. El punto junto al nombre identifica las tarjetas fijadas. Si falta espacio se da preferencia al equipo seleccionado. Acerca o desplaza la vista para separar las tarjetas.
3. Usa **Desfijar** para liberar una tarjeta o **Quitar fijados** para retirar todas las fijaciones. El elemento seleccionado sigue visible mientras esté activa la opción. Reiniciar conserva las fijaciones y limpia las mediciones. Cada proyecto guarda sus propias fijaciones.
4. Pausa o termina la corrida, selecciona una máquina y pulsa **Ver Gantt**. Se abre **Analizar → Gráficas de curso → Estados** con esa máquina en la primera fila.

| Objeto | Indicadores |
|---|---|
| Entrada | Enviadas, tasa y pendientes |
| Cola | Contenido actual y medio, espera de las piezas que salieron y máximo desde el inicio |
| Máquina | Utilización, salidas y barra de estados con porcentajes en el detalle |
| Salida | Llegadas, tasa y permanencia media |
| Operarios, vehículos y recursos | Ocupación, uso y solicitudes pendientes |

Las tarjetas corresponden a la primera réplica. La franja inferior indica el calentamiento y el tiempo medido. Antes de disponer de tiempo medido aparece «Sin datos». La opción de velocidad sin gráficos actualiza al pausar o terminar. Si la máquina está bloqueada, pausa para consultar el estado del destino y el inicio de la espera cuando el motor los haya registrado.

## Operarios y recursos en la 0.5

En **Construir**, selecciona el grupo de operarios y elige su **Orden de despacho**. La prioridad funciona con grupos fijos y móviles. El número menor gana y los empates respetan el orden de solicitud. Si ya comenzó un trabajo, continúa hasta que se libere el equipo.

En **Máquina → Operarios**, activa **Necesita operario**, elige el grupo y configura la prioridad para preparación y proceso base. Cada etapa adicional usa su propia prioridad al solicitar personal. Si el equipo continúa sin liberarse, conserva la asignación. El plano 2D muestra también los vínculos de los equipos de etapa.

Para reasignar trayectos, activa **Caminan hasta la máquina** y configura la velocidad. **Interrumpir recogidas** opera entre solicitudes de recogida. **Interrumpir viajes a máquinas y recogidas** admite también solicitudes de máquinas. Solo se redirige a una persona que viaja sin carga, fuera de un tramo protegido, si la nueva solicitud individual tiene mayor prioridad. La solicitud desplazada conserva su turno original entre empates.

En **Recurso → Asignación de unidades**, elige la política que compartirán los bloques Tomar recurso y las fichas.

| Regla | Comportamiento |
|---|---|
| Orden de llegada | Si la primera solicitud necesita dos unidades y hay una libre, las siguientes esperan. |
| Prioridad de la pieza | Gana la prioridad numérica menor. Las fichas usan 0. Si la primera no cabe, espera. |
| Primera solicitud que cabe | Puede prestar una unidad libre a una solicitud posterior. Un flujo continuo de pedidos pequeños puede retrasar los grandes. |

En **Simulación → Diagnóstico → Recursos** verás unidades en uso, libres y número de solicitudes pendientes. Los grupos de operarios muestran números individuales, tarea y máquina o traslado. En recursos compartidos se muestran las solicitudes pendientes y la ocupación total. El instante corresponde a la petición, no al inicio del trabajo. El monitor sigue la primera réplica.

Prueba [Tres máquinas y un operario](../samples/projects/prioridad-operarios.sim.json). Con prioridad, las máquinas terminan en el orden inicio, urgente, normal en los segundos 5, 7 y 9. Con FIFO, normal termina antes de urgente.

## Puertos y conexiones en la 0.4

1. En **Construir**, selecciona un equipo en 2D. Acerca el plano si las etiquetas se ocultan. S1 es la primera salida y E1 la primera entrada. Las entradas se numeran según el orden de los orígenes en el proyecto.
2. Pulsa una flecha o abre **Propiedades → Flujo → Editar rutas**. Selecciona una fila, usa **Subir**, **Bajar** o **Quitar conexión seleccionada** y aplica los cambios. Cada fila conserva su destino, peso, tipo y condición. Las expresiones numéricas y las funciones de S1 y S2 siguen las posiciones, así que revisa su significado tras reordenar.
3. Elige una regla de salida. La ayuda explica qué datos usar. **Separar piezas y original** solo aparece al separar o desempacar. Abre **Diagnóstico** de Construir para localizar destinos pendientes y revisar reglas sin alternativa. Una advertencia sobre tipos sin salida predeterminada puede ser válida si ya cubres todos los productos.
4. En **Simulación → Diagnóstico → Conexiones**, selecciona una ruta para resaltarla en el plano o en la vista 3D. Se cuentan entregas desde el inicio de la primera réplica, incluido el calentamiento. El monitor se actualiza con las imágenes de la simulación. Sin imágenes, pausa o termina para ver datos exactos.
5. Si una salida espera, lee el estado del receptor y el instante de inicio de la espera en segundos. Cuando una regla prueba varios destinos se muestran todas las alternativas elegibles bloqueadas. Una entrega en tránsito se cuenta al llegar.

Abre [espera circular](../samples/projects/espera-circular.sim.json) y pulsa **Paso** cuatro veces. En el segundo 1, «uno» espera a «dos». En el segundo 2, «dos» también espera y se agotan los eventos. El monitor muestra la cadena «uno → dos → uno». Reinicia para poner los contadores a cero.

## Grupos, separación y etapas en la versión 0.3

En la **cola**, el plazo comienza con la primera pieza de cada grupo. Al alcanzar el tamaño o vencer el plazo se fija el orden según la disciplina elegida. Si la máquina solo recibe una pieza, las demás mantienen su turno frente a las llegadas siguientes. En el plano, «Grupo» cuenta las pendientes del próximo grupo y «listas» indica las que ya pueden salir.

En **Procesador por lotes**, la espera máxima permite iniciar un ciclo incompleto. El lote recorre junto el proceso base y todas las etapas. El plano indica el avance de la recolección y el instante de vencimiento en segundos de simulación.

En **Separadora** o **Desempacadora**, conecta dos destinos y activa **Separar destinos**. La primera conexión recibe las copias o piezas retiradas y la segunda el original o la caja con el remanente. Usa **Intercambiar destinos** para invertirlas. Para copiar, deja vacío el tipo resultante y elige al menos dos piezas. Para compartir una salida, desactiva la opción y conserva un destino fijo. Con dos conexiones, al desactivarla se vuelve a la rotación por turnos.

En **Multiprocesador → Etapas adicionales**, usa **Subir** o **Bajar** para mover cada etapa junto con su equipo, tiempo y acciones. El proceso base sigue primero. En el Gantt de una máquina de un puesto, pasa el puntero sobre una barra para consultar la etapa y su duración. Los puestos paralelos conservan la vista agregada.

## Biblioteca de producción

En 3D, las bases de colores distinguen funciones. La empacadora tiene una tolva con dos paquetes, la desempacadora una grúa con una caja, el procesador paralelo dos módulos y el multiprocesador tres cabezales. Estas formas identifican la función. Consulta las cantidades configuradas en el inspector.

En **Construir → Biblioteca**, busca una estación y arrástrala al plano. También puedes pulsar Intro para colocar el primer resultado. La vista 3D comparte los modelos de las miniaturas.

- En la entrada por intervalo, deja la cantidad total vacía para generar hasta el final de la corrida. Indica las piezas por llegada. Si eliges llegadas independientes, la entrada acumula las piezas que no pueden salir. La vista previa estima hasta cinco instantes sin bloqueos.
- En la cola puedes cambiar el orden, apilar las piezas y esperar un grupo antes de liberarlo. Por ejemplo, con tamaño 4 y espera 30, un grupo incompleto puede salir al vencer el plazo. El orden aleatorio asigna una posición al ingresar.
- Usa **Procesador paralelo** para puestos independientes y **Procesador por lotes** para compartir un ciclo. En **Multiprocesador** configura el proceso base y agrega etapas como acabado o descarga. Cada etapa adicional admite equipo, prioridad y acciones de inicio y fin. La prioridad influye cuando el equipo despacha por prioridad.
- En **Ensambladora**, especifica tipo, cantidad y, si importa, origen directo. Para exigir una pieza de cada una de dos entradas del mismo tipo, crea dos filas y elige un origen distinto en cada una. Puedes conservar las piezas del grupo o consumirlas para crear el producto.
- **Empacadora** requiere una caja en la receta. **Desempacadora** permite limitar la extracción y cambiar el orden. Las piezas restantes siguen dentro de la caja. Separa caja y carga con rutas por tipo. Usa **Separadora** para dividir un producto.
- Conecta **Inspector de calidad** a aprobación, rechazo y reproceso en ese orden. Los pesos iniciales 90, 7 y 3 son relativos y editables. En **Clasificador**, la última salida recibe los tipos sin ruta específica.

## Editar desde un panel estrecho

Abre **Configuración** y elige la **Sección** en el selector superior. En **Corrida**, el botón **Aplicar configuración** queda al pie mientras recorres los campos. En **Parámetros**, usa el valor base para editar el modelo. En **Variantes**, despliega el barrido cuando quieras probar una serie de valores.

En **Pedidos del almacén** y **Puntos en la cinta**, agrega una fila para empezar a escribir su nombre. Al aceptar, la ventana comprueba los valores introducidos. En **Fichas**, crea un flujo, añade actividades y selecciona la que quieras mover o quitar.

En **Ajustar a datos**, introduce los tiempos y pulsa **Ajustar**. Selecciona una familia para compararla con el histograma. Si editas los tiempos, vuelve a ajustar antes de usar la distribución.

## Consultar la simulación

En **Simulación**, abre **Gráficas** para seguir los indicadores o **Diagnóstico** para consultar eventos y puntos de parada. **Cerrar** devuelve ese espacio al plano. En **Analizar**, el lateral reúne los resultados de la corrida, las gráficas y las comparaciones. Usa **Por elemento** para consultar utilización y contenido, o **Por producto** para revisar piezas y tiempos. Antes de ejecutar, **Ir a Simulación** te lleva a los controles de corrida.

Para comparar dos corridas, abre **Analizar → Escenarios**, escribe un nombre y pulsa **Guardar escenario** después de cada corrida. En la misma vista puedes elegir con cuál compararlas.

## Calibrar el plano 2D

1. En **Construir → Plano 2D**, elige **Importar imagen**. Selecciona un PNG o JPEG de hasta 8 MB y 16 megapíxeles.
2. Pulsa **Calibrar con dos puntos** y haz clic en dos referencias de la imagen cuya distancia real conozcas. Escribe esa distancia en metros.
3. Usa **Medir distancia** para comprobar un segundo tramo. Pulsa Escape para limpiar la medición o cancelar la herramienta actual.

El fondo parte del origen y se escala desde ese punto. La calibración deja las máquinas, las rutas y las anotaciones en sus coordenadas actuales. Calibra primero y después usa **Dibujar muro** o **Añadir texto**. Los muros sirven como referencias visuales para distribuir la planta.

**Guardar vista actual** conserva el centro y el zoom con un nombre. **Abrir vista** recupera ambos. La imagen se guarda dentro del proyecto junto con las anotaciones y las vistas. Puedes deshacer los cambios del plano desde Construir.

## Controlar un recurso con fichas

En **Construir → Fichas**, pulsa **Nuevo flujo**. Dale un nombre y un inicio en segundos. Deja el inicio vacío para crear un subflujo que se ejecuta cuando otro lo llama. Selecciona un flujo para ver sus tarjetas en orden; agrega actividades con los botones del lienzo. **Subir** y **Bajar** cambian el orden de la tarjeta seleccionada.

Para reservar un molde durante cuatro segundos, agrega un elemento **Recurso** de una unidad a la planta. En el lienzo crea el subflujo «Pausa» con una tarjeta **Esperar** de 4 s. En otro flujo que empiece en 0 agrega **Tomar** (el recurso, una unidad), **Llamar** («Pausa») y **Devolver** (el mismo recurso). Pulsa **Aplicar**. El botón **Deshacer** de la planta recupera la versión anterior del lienzo.

Al ejecutar, una pieza que llegue en el segundo 1 a un bloque que pide ese molde espera hasta el segundo 4. El recurso registra cuatro segundos de ocupación por la ficha. El contador de piezas creadas solo aumenta cuando llega la pieza. En **Simulación → Diagnóstico**, el calendario identifica las actividades de la ficha por el nombre de su flujo automático.

## Inicio y caso de referencia

Windows con .NET 10. Desde la raíz: `./scripts/Run-Desktop.ps1`.
La publicación autónoma `artifacts/desktop-history/Simulador.Desktop.exe` no necesita instalar .NET.
El lanzador Abrir-Simulador.cmd apunta a esta versión con historial; la carpeta desktop anterior
se conserva para no interrumpir una sesión abierta. Guarda y cierra esa sesión antes de cambiar.

Al abrir aparece una entrada, cola ilimitada, máquina y salida. Ejecutar (F5) hasta 40 s produce
4 salidas, espera media 0 s, permanencia media 4 s y utilización de máquina 40 %.
Cambiar el proceso a 6 s produce permanencia 6 s y utilización 60 %.

Intervalo entre llegadas y tiempo de proceso tienen un selector de distribución. Al cambiar el
tipo se proponen parámetros alrededor del valor actual (por ejemplo, de una constante 4 a una
triangular 2 · 4 · 6). La empírica se escribe como `valor:peso; valor:peso`. Los errores se
explican antes de aplicar y el cambio se deshace como cualquier otra propiedad.

## Distribuciones

### Tablas de frecuencia de Excel

En el inspector, elige una distribución **Empírica** y pulsa **Importar Excel…**. La primera hoja debe incluir los encabezados **Valor** o **Intervalo** y **Frecuencia**, **Peso** o **Probabilidad**. Puedes dejar títulos encima o columnas vacías a la izquierda. Si aparecen frecuencia y probabilidad, se usan las frecuencias. Pulsa **Aplicar** para incorporar la distribución al proyecto.

En `probabilidades.xlsx`, las cuatro primeras clases reparten su frecuencia uniformemente dentro de cada intervalo. La clase `>=20` asigna sus 14 casos a 20 s. Si conoces el límite superior de esa clase, añade ese límite al final con peso cero antes de aplicar. **Exportar Excel…** guarda los valores y pesos actuales como números, con un encabezado que conserva la modalidad de interpolación al reimportar.

El selector ofrece constante, uniforme, exponencial, triangular, normal, tres tablas empíricas y
29 familias más. Están en todos los campos de tiempo: llegadas, proceso, tiempos por tipo, averías,
preparación, estancia mínima, atributos y cambios del bloque Asignar. Cada familia muestra sus
campos con nombre y unidad. Debajo aparecen la media y la desviación con los valores escritos, o
lo que falta corregir. Al cambiar de familia se proponen parámetros con la misma media que antes.

- **Exponencial**: media y, opcional, ubicación. La ubicación es un mínimo fijo que se suma a cada
  sorteo, como `exponential(0; 2)` en FlexSim. La media del tiempo es ubicación + media.
- **Tablas empíricas**: «valores con peso» da exactamente uno de los valores (dempirical en
  FlexSim). «Hasta el valor siguiente» reparte cada peso uniformemente entre su valor y el de la
  fila siguiente; la última fila da su valor exacto (empirical). «Desde el valor anterior» lo
  reparte entre el valor de la fila anterior, o cero en la primera, y el suyo (cempirical). En
  las dos continuas los valores van de menor a mayor. Los pesos no necesitan sumar 100.
- **Ubicación**: casi todas las familias la tienen; el tiempo nunca es menor que ella. En un tiempo
  la ubicación, los mínimos y los valores de Bernoulli no pueden ser negativos.
- **Familias sin límite inferior** (logística, Laplace, Cauchy, valor extremo y Johnson SU): en un
  tiempo, los sorteos negativos se repiten. Se exige una mediana positiva para que al menos la mitad
  sirva. El resumen dice qué porcentaje se repite; si no es pequeño, el tiempo medio real es mayor
  que la media de la familia.
- **Probabilidades** en porcentaje, de 0 a 100, como en FlexSim. θ de la logarítmica va entre 0 y 1.
- **Media infinita**: con forma 1 o menor, la log-logística, la log-Laplace y la Pareto no tienen
  media. La Cauchy nunca la tiene. El resumen lo avisa: los promedios de la simulación no se
  estabilizarán.

| Familia | En expresiones | Parámetros, en orden | En FlexSim |
|---|---|---|---|
| Gamma | `gamma` | ubicación; escala; forma | gamma |
| Erlang | `erlang` | ubicación; escala; forma entera | erlang |
| Weibull | `weibull` | ubicación; escala; forma | weibull |
| Lognormal (parámetros del logaritmo) | `lognormal` | ubicación; media del logaritmo; desviación del logaritmo | lognormal |
| Lognormal (escala y forma) | `lognormal2` | ubicación; escala; forma | lognormal2 |
| Lognormal (media y desviación) | `lognormalmd` | media; desviación | — |
| Log-logística | `loglogistica` | ubicación; escala; forma | loglogistic |
| Log-Laplace | `loglaplace` | ubicación; escala; forma | loglaplace |
| Gaussiana inversa | `gaussianainversa` | ubicación; escala; forma | inversegaussian |
| Pearson tipo V | `pearson5` | ubicación; escala; forma | pearsont5 |
| Pearson tipo VI | `pearson6` | ubicación; escala; forma 1; forma 2 | pearsont6 |
| Weibull invertida | `weibullinversa` | ubicación; escala; forma | invertedweibull |
| Pareto | `pareto` | mínimo; forma | pareto |
| Johnson SB (acotada) | `johnsonsb` | mínimo; máximo; forma 1; forma 2 | johnsonbounded |
| Johnson SU (sin límites) | `johnsonsu` | ubicación; escala; forma 1; forma 2 | johnsonunbounded |
| Beta | `beta` | mínimo; máximo; forma 1; forma 2 | beta |
| Logística | `logistica` | ubicación; escala | logistic |
| Laplace | `laplace` | ubicación; escala | laplace |
| Cauchy | `cauchy` | ubicación; escala | cauchy |
| Valor extremo de máximos (Gumbel) | `gumbelmax` | ubicación; escala | extremevalue1a o 1b |
| Valor extremo de mínimos | `gumbelmin` | ubicación; escala | extremevalue1a o 1b |
| Poisson | `poisson` | media | poisson |
| Binomial | `binomial` | ensayos; probabilidad (%) | binomial |
| Bernoulli (dos valores) | `bernoulli` | probabilidad (%); valor si hay éxito; valor si no | bernoulli |
| Geométrica | `geometrica` | probabilidad (%) | geometric |
| Binomial negativa | `binomialneg` | éxitos buscados; probabilidad (%) | negbinomial |
| Hipergeométrica | `hipergeometrica` | extracciones; éxitos en la población; población | hypergeometric |
| Logarítmica | `logaritmica` | θ | logarithmic |
| Uniforme discreta | `uniformedisc` | mínimo entero; máximo entero | duniform |

Para pasar un tiempo de FlexSim, copia los parámetros en el mismo orden, sin el último argumento
(`getstream(current)`), y separa con punto y coma. Por ejemplo, `lognormal2(0.0, 9.407, 0.4628,
getstream(current))` se escribe `lognormal2(0; 9,407; 0,4628)`. Hay tres diferencias:

- `triangular` de FlexSim es (mínimo; máximo; moda) y la nuestra es (mínimo; moda; máximo):
  `triangular(5, 12, 8)` se escribe `triangular(5; 8; 12)`.
- La geométrica y la binomial negativa cuentan fracasos antes del éxito y toman la probabilidad en
  porcentaje. Antes de copiar, comprueba en FlexSim que la media coincide.
- En FlexSim, el valor extremo es `extremevalue1a` o `extremevalue1b`. Elige la de máximos si la
  cola va a la derecha y la de mínimos si va a la izquierda.

No están `randomwalk` ni `inverseweibull` de FlexSim: no se encontró una definición que se pudiera
comprobar. `invertedweibull` sí está, como Weibull invertida.

## Ajustar a datos

Debajo de cada tiempo, «Ajustar a datos…» abre una ventana que elige la distribución a partir de
tiempos medidos, como ExpertFit en FlexSim.

1. Pega los tiempos en segundos. Sirve una columna copiada de Excel o valores separados por saltos de
   línea, tabuladores, punto y coma o espacios, con coma o punto decimal y sin separador de miles. Hacen
   falta entre 5 y 100 000 valores, finitos y no negativos. Si algo no se entiende, la ventana dice qué
   valor es.
2. Pulsa «Ajustar» (o Ctrl+Intro). Con 100 000 valores tarda unos segundos y la ventana sigue
   respondiendo.
3. Elige una fila y pulsa «Usar …». La familia pasa al editor redondeada a 6 cifras significativas,
   como si se hubiera escrito a mano. Para guardarla en el elemento falta «Aplicar propiedades».

La tabla tiene el grupo «Continuas» y, si todos los valores son enteros y el mayor no pasa de
1 000 000, «Discretas (solo valores enteros)». En cada grupo van primero las que mejor explican los
datos.

- **Parámetros** con los mismos nombres del editor. Las familias que admiten un desplazamiento
  inicial además de sus parámetros habituales se ajustan con ese desplazamiento fijado en cero.
- **AIC** y **Δ AIC**: el criterio de Akaike (2k − 2 ln L, menor es mejor) y la diferencia con la
  primera del grupo. Por debajo de 2 los datos apenas distinguen dos familias: se puede preferir la más
  sencilla o la que tenga sentido físico.
- **K–S** (√n·D) y **A–D** (A²) comparan los datos con la familia ajustada. «Supera el umbral» indica
  que K–S supera 1,358 o A–D supera 2,492. Son referencias orientativas. Las discretas solo muestran
  K–S. A–D vale ∞ si algún dato cae donde la familia da probabilidad acumulada 0 o 1.
- **No aplica**: con ceros en los datos quedan fuera las familias que toman el logaritmo o el inverso de
  cada valor (gamma, Erlang, Weibull, lognormal, log-logística, log-Laplace, gaussiana inversa, Pearson V
  y Weibull invertida).
- **No se pudo estimar**: la ecuación de máxima verosimilitud no tiene solución con esos datos. Por
  ejemplo, la binomial negativa cuando la varianza no supera la media; entonces conviene la Poisson.

El gráfico muestra el histograma de los datos, en % por barra, y encima la familia elegida: su densidad
o, si es discreta, un punto por barra. Al señalar una barra se comparan las dos proporciones. Con datos
enteros hay una barra por valor si caben 60; si no, 2·∛n barras, entre 5 y 40.

Si una fila no se puede usar, debajo de la tabla se explica por qué; por ejemplo, una Laplace con
mediana 0 no sirve como tiempo. Si todos los valores son iguales no se ajusta nada y «Usar constante»
carga ese valor. Captura de revisión: `--capture-fit`.

## Plano y paneles

El plano ocupa el centro de **Construir**. La chincheta de cada lateral alterna entre fijarlo junto al plano y superponerlo. En ventanas de al menos 1200 DIP la distribución inicial abre ambos laterales fijados. En ventanas más estrechas empieza con el plano libre. El simulador recuerda tus laterales al cerrar. Usa **Vista → Restablecer distribución** para recuperar el ajuste inicial.

- Abre **+ Agregar** o la pestaña **Biblioteca** para buscar y agregar objetos. Puedes pulsar Intro para agregar el primer resultado o arrastrar un objeto a una posición en 2D o 3D.
- Abre **Modelo** para buscar un equipo ya colocado por nombre o tipo. Al seleccionarlo, la vista lo centra al zoom actual y muestra sus propiedades en Construir.
- En **Propiedades → Flujo → Conexiones**, pulsa un nombre de **Recibe de** o **Envía a** para localizar el equipo al otro extremo. En 2D también se resalta la ruta. **Editar rutas** abre las reglas, pesos y demás opciones de envío.
- En **Propiedades**, al pulsar el fondo aparecen el ajuste a la cuadrícula y las herramientas de vista. Con una máquina seleccionada se muestran el tiempo de proceso y su capacidad. Abre **Operarios**, **Averías y turnos** o **Etapas adicionales** para modificar esos ajustes.
- Pulsa **Conectar** en 2D o 3D. La planta te pide un origen y luego un destino. Sigue la línea punteada o pulsa Escape para cancelar. Si falta una salida requerida, abre **Diagnóstico** abajo y pulsa **Ir al elemento**.
- **Configuración** reúne la corrida, el calendario, los parámetros, las tablas, las variantes y las medidas. En la barra de simulación se puede ejecutar, pausar, avanzar por evento y elegir la velocidad.
- Usa **Pantalla completa** o F11 en **Construir** o **Simulación**. F11 recupera la distribución anterior al salir. La cinta se mantiene accesible.

## Crear una biblioteca de objetos

1. En **Construir**, selecciona un objeto o un grupo. Incluye los recursos, operarios, vehículos y elementos que usan sus expresiones o disparadores.
2. Pulsa **Editar → Guardar celda…** y elige un nombre y una carpeta. Cada archivo `.simcelda` guarda una selección. Puedes compartir la carpeta o copiar archivos a otro equipo.
3. Abre la planta de destino y pulsa **Editar → Insertar celda…**. El grupo queda seleccionado y desplazado respecto a la selección anterior. Arrástralo hasta su posición y conecta sus entradas y salidas a la planta.
4. Para agregar otra copia, vuelve a insertar el mismo archivo. Cada copia tiene identificadores propios. Puedes editarla, moverla o deshacer toda la inserción en un paso. Al guardar el proyecto, las copias quedan dentro del `.sim.json`.

La celda conserva las posiciones relativas, ajustes, rutas internas y referencias entre sus objetos. Los números de tipo se interpretan según el catálogo del proyecto de destino. Las expresiones de una celda deben poder evaluarse con sus propios objetos y atributos. Si usan un valor libre de proyecto, reemplázalo por una etiqueta local antes de guardar la celda. Las tablas globales también pertenecen al proyecto. Para exportar una entrada con un horario global, pasa sus filas a la tabla de llegadas de la entrada. Para exportar lógica con consultas a tablas, ajusta sus expresiones para usar datos propios de la celda.

## Llegadas por horario o por tabla

En el inspector de una entrada, «Llegadas» elige «Cada cierto tiempo» (primera llegada e intervalo,
como siempre) o «Según una tabla». Con intervalo, «Solo dentro de un horario» abre el ciclo en horas y
el «Horario de llegadas», con el mismo formato que los turnos (`8:00-12:00; 13:00-17:00`), y un resumen
de cuántas horas llegan piezas de cada ciclo: el intervalo solo corre dentro del horario. La «Tabla de
llegadas» se escribe una llegada por línea, hora y cantidad, y el tipo si se quiere otro:

```
6:00 20
10:00 15 tipo 2
14:00 20
```

Se puede pegar desde una planilla (columnas separadas por espacios o tabuladores) y las filas se
ordenan por hora. «Repetir cada ciclo» con «Repetir cada (h)» la repite (24 h por defecto); sin
repetir, las horas cuentan desde el inicio de la corrida y pueden pasar de 24. Debajo, un resumen dice
cuántas piezas y llegadas trae cada pasada. «Cantidad de entidades» sigue siendo el máximo en los dos
modos. Mientras la entrada llega por tabla, la primera llegada y el intervalo, ocultos, conservan lo
guardado. Antes de ejecutar la entrada dice «por tabla cada 24 h» o «con horario»; durante la corrida,
«N esperando» si guarda piezas de la tabla, y gris claro con «fuera de horario» si está cerrada. En
resultados, su estado es «Fuera de horario» y la columna «Fuera de turno» muestra el % del tiempo
cerrada.

## Tipos de producto y atributos

En **Configuración → Corrida**, «Tipos de producto» lleva una línea por tipo: número, nombre y, si se quiere,
color y prioridad.

```
1 Tornillo rojo
2 Tuerca #1F6FB2 prioridad 1
3 Arandela verde
```

Los colores con nombre son rojo, naranja, amarillo, verde, turquesa, azul, morado y gris (tonos oscuros
que se leen sobre el plano), o cualquier `#RRGGBB`; un nombre de color al final es el color solo si
queda un nombre antes, así que un tipo puede llamarse «Verde». «Aplicar configuración» guarda los tipos
ordenados por número y escribe los colores de la paleta con su nombre. Durante la corrida, las piezas
de un tipo con color se pintan de ese color en las colas, las cintas y los vehículos; los demás tipos
siguen en ocre. La tabla «Tipos» de los resultados muestra «1 · Tornillo». La prioridad del tipo
reemplaza la de la entrada.

En el inspector de una entrada, «Atributos» agrega un atributo por nombre (`peso`, `largo_cm`). Cada
uno tiene «Solo el tipo» (vacío: todas las piezas) y su distribución, como los tiempos por tipo de una
máquina. Cada pieza saca su valor al crearse; las que no lo reciben valen 0.

La regla de salida «Según atributo» abre «Condiciones, en orden»: una caja por conexión, con
`peso > 10`, `largo <= 2,5` o `lote != 3` (también `≤`, `≥`, `≠`). Cada pieza va por la primera que
se cumple, y la que queda vacía es «en otro caso» (solo una puede quedar vacía). También se pueden
usar las expresiones descritas abajo. En una máquina,
«Multiplicar el tiempo por un atributo» elige el atributo de una lista con los de la planta (o se
escribe): con 2 s y una pieza de 5 kg, tarda 10 s. Al ejecutar, una condición o una máquina que usa un
atributo que no está declarado, se indica el nombre que debes corregir.

## Reglas de salida y jalar piezas

En **Construir**, selecciona un elemento y abre **Propiedades → Flujo → Editar rutas**. En **Regla de salida**
puedes elegir cómo reparte sus piezas.

- **Primer destino libre** recorre las conexiones en el orden de la lista y elige la primera que
  puede recibir la pieza. Úsalo para preferir una máquina y enviar el excedente a otra.
- **Al azar entre los libres** reparte entre los destinos que pueden recibir. Con dos destinos
  libres y pesos 1 y 3, el segundo recibe cerca del 75 % de las piezas.
- **Según expresión** muestra la columna **N.º** y el campo **Número de conexión**. Con
  `pieza.tipo` y dos conexiones, el tipo 1 va a la primera y el tipo 2 a la segunda. Si la conexión
  elegida está ocupada, la pieza espera por ella.

Para que una cola, máquina o almacén elija qué recibe, marca **Este elemento elige qué pieza entra**
en **Jalar piezas**. Elige el criterio en **Elegir pieza**. Si seleccionas **Mayor valor de una
expresión**, escribe la fórmula en **Valor**. Por ejemplo, una máquina que recibe de dos colas
puede usar **La más urgente** con **Solo jalar si** configurado como `pieza.tipo = 2`. Al liberar
un puesto, toma la pieza de mayor prioridad entre las que le ofrecen ambas colas y son de tipo 2.
Pulsa **Aplicar propiedades** y ejecuta la planta para observar el orden.

## Lógica propia

En **Construir**, selecciona un elemento y abre **Etiquetas**. Agrega un nombre y un valor inicial
numérico. Las acciones pueden cambiar las etiquetas durante la simulación. Al reiniciar, recuperan
su valor inicial. En **Ejecutar**, pausa la corrida y selecciona un elemento para ver sus valores
actuales en **Etiquetas en pausa**.

En **Disparadores**, escribe hasta 20 acciones por lista, una por línea, en la forma
`destino = expresión`. **Al entrar** se ejecuta cuando llega la pieza. **Antes de salir** se ejecuta
una vez por pieza, antes de elegir el destino. Si el paso queda bloqueado, la pieza conserva lo
evaluado. Las acciones se aplican en orden y no consumen tiempo simulado.

Por ejemplo, agrega la etiqueta `contador` con valor inicial 0 y escribe estas acciones en **Al entrar**.

```text
esta.contador = esta.contador + 1
pieza.peso = pieza.peso + si(esta.contador > 50; 2; 0)
```

Con la regla **Según atributo**, una condición como `pieza.peso > 10 y tiempo >= 60` acepta la
pieza si se cumplen ambas partes. En una máquina, elige **Expresión** en el tipo de distribución del
tiempo de proceso. `pieza.peso * 2 + uniforme(1; 3)` calcula los segundos al empezar el trabajo.

- Escribe decimales con coma o punto. Separa argumentos con punto y coma. Si el editor indica que
  una expresión es demasiado larga o anidada, simplifícala o repártela entre varias acciones.
- Usa paréntesis para agrupar. De mayor a menor precedencia se evalúan el signo negativo, la
  multiplicación y división, la suma y resta, las comparaciones, `no`, `y` y `o`. Una comparación
  da 1 si se cumple y 0 si no se cumple. En lógica, un valor distinto de 0 cuenta como verdadero.
- `peso` y `pieza.peso` leen el mismo atributo. Si la pieza no recibió un atributo declarado,
  su valor es 0. `pieza.tipo` lee el tipo. Usa `pieza.atributo.tipo` para un atributo antiguo
  llamado `tipo`. Los demás nombres reservados de archivos antiguos se leen con `pieza.`.
- `esta.contador` lee la etiqueta local y `maquina_1.limite` la de otro elemento. `tiempo` da el
  reloj simulado en segundos. `contenido(cola_1)` cuenta las piezas que guarda un elemento y
  `salidas(maquina_1)` cuenta las que ya envió.
- Usa `min(a; b)`, `max(a; b)`, `abs(x)`, `redondear(x)` o
  `si(condición; entonces; si_no)`. Las funciones aleatorias son `uniforme(a; b)`,
  `exponencial(media)` o `exponencial(ubicación; media)`, `normal(media; desviación)`,
  `triangular(mínimo; moda; máximo)` y las 29 familias de la tabla de «Distribuciones», por
  ejemplo `gamma(0; 1,1563; 16,028)`. Cada elemento tiene su flujo de azar para expresiones.
- En una expresión el sorteo sale tal cual, aunque sea negativo: `logistica(-5; 1)` da valores
  negativos. Si un parámetro calculado no es válido, por ejemplo una escala que vale cero, la
  corrida se detiene con el mensaje de la familia. Un atributo llamado `gamma` o `beta` se sigue
  leyendo: el nombre es una función solo si lo sigue un paréntesis.
- Una acción puede escribir atributos numéricos, etiquetas o `pieza.tipo`. Al escribir el tipo
  usa un entero del catálogo. Una división por cero, un resultado no finito, un tipo inexistente
  o una duración negativa detiene la corrida. El mensaje indica el elemento, la acción o campo
  y el tiempo.

### Eventos y mensajes

En **Propiedades → Lógica → Eventos y mensajes**, abre el evento que quieres configurar. Escribe una acción por línea. Por ejemplo, `esta.contador = esta.contador + 1` cambia una etiqueta y `enviar salida | 2 | esta.contador` entrega su valor a `salida` dos segundos después. La demora puede ser una expresión no negativa en segundos.

En el receptor, crea una etiqueta y escribe su nombre en **Etiqueta que recibe el valor**. El elemento actualiza esa etiqueta antes de ejecutar **Al recibir un mensaje**. En **Primer vencimiento del temporizador** escribe el tiempo desde el inicio, como `45 min`. Deja vacío el intervalo para ejecutar el temporizador una vez.

**Al salir** ocurre cuando la pieza abandona el elemento. Los eventos de final de preparación y proceso, avería y reparación se ofrecen en las máquinas. Las acciones de evento modifican etiquetas. Para cambiar atributos o el tipo de una pieza, usa los disparadores de entrada y antes de salida. La agenda muestra la entrega de cada mensaje y el vencimiento de los temporizadores.

## Bloques de lógica

El grupo «Lógica» de la paleta (plegado al abrir) agrega Asignar, Esperar, Tomar recurso, Soltar
recurso, Sincronizar y Recurso. Se unen con «Conectar» como cualquier elemento, salvo el recurso, que
no recibe ni envía piezas: se elige en los bloques Tomar y Soltar, y el plano lo une a ellos con una
línea discontinua carmesí. Los nombres nuevos son asignar_1, esperar_1, tomar_1, soltar_1,
sincronizar_1 y recurso_1; Tomar y Soltar empiezan con el primer recurso de la planta. Todos los
bloques, menos el recurso, reparten con la regla de salida de siempre: un Asignar sin cambios sirve
para decidir.

- Asignar: «Cambios, en orden», cada uno con «Fija el valor (=)» o «Suma al valor (+=)», «Solo el
  tipo» y su distribución; «Agregar cambio» con el nombre del atributo (de la lista o escrito) y
  «Cambiar el tipo de la pieza».
- Esperar: «Hasta que otro elemento tenga menos de…», con el elemento vigilado (solo los que guardan
  piezas), o «Juntar grupos de…»; la cantidad, la capacidad y un resumen («Deja pasar una pieza cuando
  «maquina» tiene menos de 2.»).
- Tomar recurso: recurso, unidades que toma y capacidad; no ofrece «Usar transportador».
- Soltar recurso: el recurso que devuelve. Sincronizar: «Emparejar por atributo». Recurso: unidades.

El inspector rechaza valores imposibles con su campo («Unidades que toma: pides 3 y «tarjetas» solo
tiene 2.», «Capacidad: con grupos de 4, deja lugar para al menos 4 piezas.»); al aplicar bien después,
la barra de estado dice «Propiedades aplicadas.» en vez de dejar el error. Al ejecutar, la validación
avisa lo que falta («esperar_1: elige qué elemento vigila.», «sincronizar_1: necesita al menos dos
entradas; une otra conexión a él.», «tomar_1: elige el recurso del que toma unidades.»). Al copiar un
bloque junto con su recurso, la copia usa la copia del recurso; copiado solo, sigue con el original.

En Ejecutar los bloques muestran las piezas que esperan y su estado («Tomar recurso · 10 esperando
unidades», «Recurso · en uso 3 de 3 · 1 en espera»). En Analizar cada bloque tiene su fila («Esperando
unidades», «Esperando condición», «Esperando piezas»), el recurso su utilización y ninguna salida, y las
series ofrecen el contenido de Esperar, Tomar y Sincronizar y la utilización de los recursos. Capturas
`--capture-logic` (la línea de referencia como lazo de tres tarjetas: llegadas exponenciales de 4 s y
máquina de 6 s, parada a los 150 s) y `--capture-logic-build` (la misma en Construir, con el grupo
«Lógica» abierto y «tomar_1» en el inspector).

## Parámetros del modelo

En **Construir → Configuración → Parámetros**, la tabla muestra el nombre, el valor base, la unidad y el elemento
vinculado. Para agregar un parámetro, elige una propiedad y revisa su valor actual, escribe un nombre
y pulsa **Agregar parámetro**. Puedes vincular la cantidad de operarios de un grupo, la velocidad
de una cinta o el tiempo base de una máquina cuando es constante.

Edita el valor base en su fila y pulsa **Aplicar** o Enter. Los valores inválidos muestran un mensaje
en la misma fila. El valor se comparte con el inspector. Pulsa el nombre del elemento en **Vinculado a**
para seleccionarlo y centrar la planta 2D o 3D en él. Selecciona una fila y abre **Nombre, grupo y
descripción** para editar esos detalles. Si renombras el parámetro, las variantes conservan sus valores.

Cada nombre y cada propiedad vinculada son únicos. Los tiempos específicos por producto siguen
teniendo prioridad sobre el tiempo base. Para cambiar la distribución del tiempo base, quita primero
su parámetro. Quitar un parámetro conserva el valor de la propiedad y elimina sus valores alternativos.
El panel indica qué variantes se verían afectadas. Si eliminas el elemento, también se quita su
parámetro. Puedes deshacer estas operaciones.

Además de esas tres, puedes vincular la capacidad de una cola con límite, los puestos de una máquina
(sin lotes, ensamblaje ni separación), la cantidad de vehículos de un transportador y el intervalo
medio de llegada de una entrada (constante o exponencial). Un mismo elemento puede exponer varias
propiedades, una vez cada una.

**Agregar valor libre** crea un número propio del modelo que no pertenece a ningún elemento (por
ejemplo `precio = 2,5`). Las expresiones lo leen como `parametro.precio`: rutas, tiempos de proceso,
disparadores y medidas. No cambia durante la corrida y entra en variantes, barridos y en el
optimizador como cualquier otro parámetro. Si una expresión lo usa, no se puede quitar ni renombrar:
el mensaje dice dónde se usa.

## Variantes del modelo

En **Construir → Configuración → Variantes**, escribe un nombre y cambia las celdas de la columna **Variante**.
La columna **Base** muestra los valores actuales de los parámetros. Deja una celda en blanco para
heredar el valor base, aunque este cambie más adelante. Pulsa **Guardar variante** para incorporarla
al proyecto. Puedes seleccionar otra variante para editarla, usar **Nueva** para crear otra y
deshacer la creación, la edición o la eliminación desde el historial.

**Ejecutar modelo base** y **Ejecutar variante** calculan una alternativa por vez. La variante se
ejecuta en una copia del modelo, con el horizonte y las semillas del proyecto. La aplicación abre
**Analizar** y registra el resultado en **Escenarios**. Repetir una variante con el mismo nombre
actualiza su resultado en la comparación. Al guardar el proyecto se conservan las variantes y sus
valores. Los resultados de comparación se conservan durante la sesión.

**Ejecutar todas** corre primero el modelo base y luego las variantes guardadas, en el orden de la lista. Contiene hasta 30 resultados en **Escenarios**, contando la base y los escenarios guardados manualmente. Durante la corrida, **Cancelar lote** (F6) conserva los resultados disponibles. Al repetir el lote se actualizan las filas vinculadas.

**Barrido** crea variantes en conjunto. Elige un parámetro e indica **Desde**, **Hasta** y **Paso**. Con **Agregar parámetro** suma un segundo y un tercero, cada uno con su rango: se crea una variante por combinación, como máximo 20, con nombres como `ciclo = 2; puestos = 1`. Pulsa **Generar variantes**. Los demás parámetros heredan su valor base. Puedes deshacer con una sola acción todas las variantes creadas por el barrido.

**Optimizar**, debajo del barrido, busca el mejor valor de la **Medida a mejorar** en los intervalos
de los parámetros elegidos. El objetivo puede ser un indicador de planta (salidas por hora, en el
sistema, espera o permanencia), una medida propia con objetivo o un hito. El **Presupuesto** limita
las combinaciones simuladas a entre 1 y 100, con un valor inicial de 30.

- **Rejilla** usa **Desde**, **Hasta** y **Paso**. Si caben todas las combinaciones en el
  presupuesto, se prueban todas. En rejillas mayores, se empieza cerca de los valores actuales
  y se exploran los vecinos por pasos.
- **Adaptativa sin rejilla** solo necesita **Desde** y **Hasta**. Combina puntos repartidos en el
  intervalo con propuestas cercanas a la mejor combinación factible. Los parámetros de conteo
  se prueban con enteros. El resultado depende del presupuesto y de los puntos explorados.
- En **Restricciones de resultados**, usa **Agregar restricción** para exigir un mínimo o máximo
  a un indicador, una medida o un hito. Cada límite se compara con la media de las réplicas con
  valor. Una combinación sin valor para alguna restricción queda fuera de límites.
- Ambas búsquedas prueban cada punto una vez. Los puntos que el modelo no admite se cuentan aparte.
- Cada combinación corre con las réplicas y semillas del proyecto, así las comparaciones son pareadas.
  El mejor se compara con cada una de las demás con intervalos pareados corregidos por Bonferroni
  (95 % conjunto). La tabla da el valor, la diferencia con el mejor y el veredicto: **La mejor**,
  **No se distingue**, **Peor**, **Sin intervalo**, **Sin valor** o **Fuera de límites**.
  La última columna muestra qué límites incumplió cada combinación.
- El mejor y los que no se distinguen de él (5 como máximo, en negrita) pasan a **Escenarios**.
  Con una sola réplica solo pasa el mejor: sube las réplicas para saber cuáles se distinguen.
- Mientras optimiza la aplicación muestra **Ejecutar**; **Cancelar lote** (F6) detiene la búsqueda y
  conserva lo probado. Al terminar vuelve a **Construir** con la tabla. El modelo no cambia: para
  quedarte con una combinación, guárdala como variante o copia sus valores a la columna **Base**.
- Con el mismo modelo, método, intervalos, restricciones, semillas y presupuesto se obtienen
  las mismas combinaciones y resultados.

Renombrar una variante actualiza el vínculo de su resultado y, si el nombre está libre, el nombre
de la fila en **Escenarios**. Quitar una variante conserva su resultado como escenario guardado.
Deshacer un cambio de nombre restaura la variante del modelo. La fila de resultados conserva el
nombre con el que quedó guardada.

## Tablas y listas globales

En **Construir → Configuración → Tablas**, escribe un nombre y una fila por línea. Separa columnas
con punto y coma. Una columna forma una lista. Guarda la tabla y selecciónala en **Cómo llegan las
piezas → Tabla global** de cada entrada que deba usarla. Las columnas de llegadas son tiempo en
segundos, cantidad y, opcionalmente, tipo. El límite de piezas configurado en cada entrada se aplica.
Las reglas y medidas pueden consultar `tabla.turno(2; 1)` o la primera columna con `tabla.turno(2)`.
Filas y columnas se numeran desde uno.

**Importar Excel…** carga la primera hoja en el borrador. Usa una matriz rectangular de números sin encabezados. Los márgenes vacíos pueden quedar fuera de la matriz. Pulsa **Guardar tabla** para aplicar los cambios al proyecto. Si tienes una tabla seleccionada se conserva su nombre. **Exportar Excel…** guarda los valores actuales del borrador como números. Los nombres de más de 31 caracteres se exportan en una hoja llamada **Datos** por el límite de Excel.

## Experimentos guardados

1. En **Analizar → Experimentos**, escribe un nombre y elige **Guardar diseño actual**. El diseño
   conserva el modelo activo, la geometría, las medidas, las semillas, el horizonte y las réplicas.
2. Selecciona el diseño y pulsa **Ejecutar diseño**. La tabla **Réplicas** muestra número, semilla,
   salidas, estado, trabajo en proceso, espera, permanencia y, si están configurados, costos y
   medidas propias. **Elementos del diseño** y **Series del diseño** muestran el detalle de la
   última repetición en esta sesión.
3. Guarda el archivo del proyecto. Cuando vuelvas a abrirlo, podrás consultar las filas guardadas y
   repetir el diseño con sus ajustes originales aunque después hayas editado la planta.

**Cancelar** o **F6** conserva las filas de la última corrida completa. Puedes deshacer el
guardado, la actualización de resultados o la eliminación de un experimento. Los resultados de
experimentos se consultan dentro de su pestaña. El informe y la exportación generales siguen
asociados a la corrida activa.

## Medidas propias e hitos

En **Construir → Configuración → Medidas**, **Agregar medida** crea una fila con nombre, expresión y **Objetivo**
(*Maximizar*, *Minimizar* o *Ninguno*). Hasta 20. **Guardar medidas** las valida y las guarda como un
solo paso del historial; **Descartar cambios** vuelve a lo guardado. Se calculan en cada réplica con lo
medido después del calentamiento, con el lenguaje de la lógica propia:

- `salidas_hora`, `terminadas`, `en_sistema`, `espera_media` y `permanencia_media` son los indicadores
  de la planta; `tiempo` da los segundos medidos.
- `salidas(x)` cuenta las piezas que envió `x` en lo medido (las recibidas, si `x` es una salida),
  `contenido(x)` su contenido medio y `utilizacion(x)` la fracción ocupada, de 0 a 1.
- `hito(nombre)` es la duración media de un hito; `x.etiqueta` el valor de una etiqueta al final y
  `parametro.nombre` el de un parámetro.
- No admiten `pieza.…`, `esta.…` ni funciones aleatorias. Si en una réplica la medida no se puede
  calcular (por ejemplo, una división entre cero), esa réplica no cuenta para su media.

Ejemplos: `utilizacion(maquina) * 100`, `salidas(salida) / tiempo * 28800` (piezas por turno de 8 h) o
`terminadas * parametro.precio - utilizacion(maquina) * tiempo * parametro.costo_hora / 3600`.

Debajo, **Hitos** mide el tiempo de cada pieza entre dos elementos: **Desde** marca la hora al entrar
(al nacer, si es una entrada) y **Hasta** cuenta el hito al entrar y borra la marca. Si la pieza
vuelve a entrar a **Desde**, la marca se renueva; las piezas que nacen al ensamblar o separar heredan
la marca de su origen. Hasta 20. Un hito que usa una medida no se puede quitar ni renombrar hasta cambiar esa medida.

En **Analizar**, la pestaña **Medidas** da cada medida (media ± IC 95 % y su objetivo) y cada hito
(duración media y cumplidos por réplica). En **Series** cada medida tiene su gráfica en los 200
intervalos. En **Escenarios**, la lista **Otra medida** y la **Medida de la gráfica** incluyen las
medidas propias y los hitos (menos es mejor); el CSV agrega `-medidas.csv` y columnas en `-replicas.csv`,
y el informe HTML la sección «Medidas e hitos». Capturas `--capture-measures`,
`--capture-measure-results` y `--capture-optimizer`.

## Modos

El encabezado permite cambiar de modo y acceder a las acciones de archivo.

- **Construir.** Usa **+ Agregar** para agregar elementos, **Lista** para localizarlos e **Propiedades**
  para editar propiedades. La cinta reúne la selección, las conexiones, el historial y los
  controles de vista.
- **Simulación.** La cinta concentra los controles de corrida, la velocidad, la parada y el reloj.
  Puedes recorrer la planta y seleccionar elementos. «Gráficas» abre el panel lateral.
  Debajo del plano aparecen salidas, piezas en el sistema, espera y permanencia.
- **Analizar.** La banda superior resume la corrida. Debajo están las tablas y gráficas por
  elemento, tipo, medida, réplica, estado, serie y escenario disponibles. «Guardar escenario»,
  «Exportar tablas…» e «Informe…» están junto al título.

El botón Ejecutar o F5 lleva a Ejecutar. Al salir de Construir, la aplicación aplica el inspector.
Si encuentra un valor inválido, muestra el error y mantiene activo Construir.

## Gráficas durante la corrida e informe

En **Ejecutar**, pulsa **Gráficas** para ver **En el sistema** y **Salidas por hora** mientras corre
el modelo. Selecciona un elemento en la planta para ver su contenido y su utilización cuando
esas medidas estén disponibles. Las curvas muestran los intervalos medidos hasta ese instante.
Vuelve a pulsar **Gráficas** para plegar el panel.

En el mismo panel, **Estados de máquinas** muestra una barra y los porcentajes de cada máquina.
En **Analizar → Estados** se ve el período posterior al calentamiento. Con varias réplicas se
muestra su media. En una sola réplica observada, una máquina de un puesto usa los tramos del Gantt
si el registro está completo.
Los contadores de estados pueden coincidir, por ejemplo si una máquina con varios puestos procesa
y está bloqueada a la vez. Si suman más del 100 %, la barra los ajusta proporcionalmente.
**Libre** es el porcentaje restante.

Al terminar una corrida, ve a **Analizar → Informe…** y guarda el archivo HTML. Incluye los
ajustes, los cuatro indicadores, la tabla de elementos, estados, series y los escenarios
guardados con la referencia y medida elegidas. Ábrelo en un navegador y usa su opción de
impresión para guardar una copia PDF.

## Gráficas de la corrida

Pausa o termina la corrida y abre **Analizar → Gráficas de la corrida**. Selecciona
**Estados**, **Recorrido**, **Histogramas**, **Salida por hora y tipo**, **Flujo**,
**Distancia** o **Costos**. Pasa el ratón sobre los tramos, barras y enlaces para consultar
sus cifras. Activa **Ver tabla** para leer sus datos. El fondo sombreado de las gráficas
temporales marca el calentamiento.

En **Recorrido**, escribe un **Número de pieza** y pulsa **Buscar**. Al abrir un registro se
elige la pieza terminada de mayor permanencia después del calentamiento, si ya hay salidas.
En **Histogramas** elige el tipo de pieza, marca **Medir espera en colas** si quieres analizar
la espera y pulsa **Aplicar**. Distancia muestra los metros, viajes y metros por viaje de
transportadores y operarios que caminan.

Para registrar costos, abre **Construir → Propiedades → General → Costos**. Escribe cada tarifa
en la unidad monetaria que estés usando. Por ejemplo, para una máquina con 0,5 por pieza procesada
y 10 por hora trabajando, completa esos dos campos y vuelve a ejecutar. **Analizar → Costos**
dentro de **Gráficas de la corrida** muestra el total del período medido y el costo por pieza
terminada. Cuando no salen piezas en la ventana, se indica que el cociente queda sin valor.

El **Informe…** HTML agrega el Gantt, el histograma de permanencia, la salida por hora y tipo,
el flujo y los costos de la primera réplica. Cuando hay más de 30 máquinas, el Gantt del informe
prioriza las de mayor tiempo bloqueadas o averiadas. El Gantt de Analizar permite recorrer toda
la lista.

## Series, exportación y escenarios

- **Series**: la gráfica muestra la medida elegida (en el sistema, salidas por hora, contenido de cada
  elemento o utilización) en los 200 intervalos de la corrida, con el calentamiento sombreado. El ratón
  o las flechas (Inicio, Fin, Esc) leen cada intervalo. En pausa llega hasta donde va la réplica 1; al
  terminar, con réplicas, es la media de todas. La medida elegida se conserva entre corridas.
- **Exportar…**: con la corrida terminada se elige un nombre (`resultados.csv`) y se escriben
  `resultados-elementos.csv`, `-tipos.csv`, `-replicas.csv`, `-series.csv` y, si hay escenarios,
  `-escenarios.csv` en la misma carpeta; los archivos con esos nombres se reemplazan. Formato para Excel
  en español: `;`, coma decimal, UTF-8 con BOM.
- **Guardar como escenario**: con la corrida terminada guarda su resultado con el nombre de la caja
  («Escenario N» por defecto). Hasta 30, sin nombres repetidos ni el mismo resultado dos veces; «Quitar»
  en cada fila. Se borran al abrir o crear otro proyecto y no van al archivo (son resultados, no modelo).
  La pestaña Escenarios da réplicas, salidas por hora, en el sistema, espera, permanencia y otra medida
  a elegir (una medida propia, un hito o la de un elemento); debajo de cada cifra, la diferencia con la base («Comparar con») como
  Δ ± IC 95 %, en negrita cuando es clara, y la columna «Diferencias claras» con ↑ o ↓. Pareada con
  las mismas semillas en el mismo orden, o de Welch con semillas disjuntas.
  Si comparten semillas sin coincidir por completo, se muestra la diferencia de medias sin intervalo.
  Para obtenerlo, repite ambos escenarios con la misma semilla inicial e igual número de réplicas (al menos dos).
- **Gráfica de escenarios**: en **Escenarios**, elige la **Medida de la gráfica** para comparar las
  medias y sus intervalos de confianza del 95 %. El punto relleno identifica la base. La aplicación
  indica el mejor escenario para salidas por hora, en el sistema, espera y permanencia, y señala si
  la diferencia frente a la base es clara.

## La planta en metros

Las posiciones son el centro de cada elemento en metros y cada elemento ocupa su tamaño real:
entrada 2 × 2, cola 3 × 1,5, máquina 2,5 × 2, salida 2 × 2, operarios 3,5 × 1,5, transportadores 3 × 2 y cinta su
largo × 1. Reglas arriba y a la izquierda, cuadrícula de 1 m marcada cada 5 m (se espacia sola al
alejarse) y barra de escala con el zoom. Al seleccionar un elemento se ven su largo y el hueco libre
hasta cada elemento conectado. «Ajustar a la cuadrícula» (barra de estado, activo por defecto)
deja el centro en múltiplos de 0,5 m al mover o soltar; la barra de estado muestra también las
coordenadas del cursor. Pegar coloca la copia 2 m a la derecha y abajo.

## Operarios que caminan

En el inspector de un grupo de operarios, «Caminan hasta la máquina» y su velocidad (m/s, 1 al
activarlo). Va el operario libre más cercano, en línea recta de centro a centro, y la máquina empieza
cuando llega («operario en camino»); se queda donde trabajó. En la planta los operarios se dibujan
como círculos en el color del grupo, a la izquierda de donde están para no tapar la máquina, y el
grupo muestra los metros caminados. Mover elementos descarta la corrida, porque cambia las distancias.
«Vuelven a la base al quedar libres» (solo con «Caminan») los hace volver al centro del grupo; si
otra máquina los llama por el camino, salen desde donde están.

### Trasladar piezas con operarios

En un grupo de operarios, activa el desplazamiento, indica la velocidad y elige el **Orden de despacho**. En la salida del elemento que envía la pieza, activa **Usar transporte** y selecciona el grupo. Cada operario lleva una pieza por viaje. El origen conserva la pieza hasta que se recoge y el destino queda reservado desde la solicitud.

- **Orden de solicitud** atiende las tareas en orden de llegada.
- **Prioridad** atiende primero la pieza con el número de prioridad más bajo. Los empates respetan el orden de solicitud. Las máquinas parten de prioridad 0 y permiten cambiarla.
- **Interrumpir recogidas** puede reasignar a un operario que todavía se dirige a recoger una pieza. El traslado anterior espera con su reserva. El operario completa cualquier tramo protegido por el tráfico y las entregas que ya lleva.

El grupo comparte su capacidad con la preparación y el procesamiento en las máquinas.

## Transportadores

Transportadores (biblioteca) agrega un grupo de vehículos: cantidad, velocidad (m/s) y tiempos de
carga y descarga; el inspector muestra cuánto tarda un viaje de 10 m cargado. En la sección de salida
de una entrada, cola, cinta o máquina, «Usar transporte» y la lista eligen el grupo (si solo hay
uno, queda elegido). Las conexiones de ese elemento se dibujan discontinuas en el color de los
transportadores con su distancia en metros, que es la que recorre el vehículo: acomodar la planta
cambia los tiempos. No se puede conectar nada hacia un grupo. Borrar el grupo quita la casilla de
quienes lo usaban; copiar y pegar el grupo junto con sus usuarios conserva el vínculo con la copia.
«Vuelven a la base al quedar libres» hace que cada vehículo sin pedidos regrese al centro del grupo;
el regreso no cuenta como ocupado y un pedido que llega por el camino lo saca desde donde está. Si la
planta tiene pasillos, las conexiones no muestran la distancia recta, que ya no es la del viaje.
«Piezas por viaje» (1 por defecto) permite que cada vehículo lleve varias: no espera a llenarse, sube
lo que esté listo en el mismo lugar mientras carga y entrega en el orden en que cargó, juntando las
del mismo destino. Durante la corrida cada vehículo muestra hasta tres piezas, el grupo dice cuántas
llevó y los resultados muestran «viajes · piezas».

## Almacenes

«Almacén» (biblioteca) agrega una estantería de 4 bahías × 3 niveles, que ocupa 1 m por bahía y
1,2 m de fondo. El inspector pide bahías, niveles y, opcional, una «Estancia mínima» con su
distribución; debajo resume cuántas piezas caben. Se conecta como una cola (destinos, regla y
transportador). En la planta se dibuja como una rejilla de bahías × niveles que se llena durante la
corrida, con las piezas que aún cumplen su estancia en un tono más claro; el estado dice cuántas
guarda, cuántas están listas y si está lleno o bloqueado.

## Máquinas con varias piezas a la vez y turnos

En el inspector de una máquina, «Piezas a la vez» (1 por defecto, hasta 1000) le da varios puestos que
trabajan cada uno su pieza; no se combina con lote, ensamblar ni separar. «Trabaja por turnos» abre
el ciclo en horas (24 por defecto; 168 para una semana), el «Horario de trabajo» y qué hacer «Al
terminar el turno»: «Termina la pieza en curso» o «Se detiene y sigue en el próximo turno». El
horario se escribe como periodos inicio-fin separados por punto y coma, en horas, horas:minutos u
horas:minutos:segundos desde el inicio del ciclo, que es el tiempo 0 de la corrida:
`6:00-14:00; 14:30-22:00`. Las horas pueden pasar de 24 si el ciclo es más largo, y para cruzar la
medianoche se divide el periodo: `22:00-24:00; 0:00-6:00`. Debajo, un resumen dice cuántas horas
trabaja de cada ciclo. Durante la corrida una máquina fuera de turno se pinta gris claro y su estado
dice «fuera de turno»; con varios puestos muestra una barra de progreso por puesto (hasta cuatro) y
el contenido como «3 de 4». Los resultados agregan la columna «Fuera de turno» (% del tiempo).

## Calendario de la corrida

Abre **Configuración → Corrida → Calendario de la corrida**. Introduce el inicio como `2026-11-12 08:00 -05:00` y el horizonte como `7 d`. El intervalo mostrado será del 12 al 19 de noviembre a las 08:00. Los campos de horizonte, calentamiento, parada, llegadas y duraciones básicas admiten `s`, `min`, `h` y `d`. Un número sin sufijo se interpreta en segundos.

- Los festivos se escriben como `2026-11-13`, uno por línea.
- Un horario compartido se escribe como `Día | prensa, acabado | jue 08:00-16:00; vie 08:00-16:00 | pausa`. Usa los identificadores de las máquinas y los días `lun`, `mar`, `mié`, `jue`, `vie`, `sáb`, `dom`. Con `termina` se deja acabar la operación iniciada. El desplazamiento UTC se aplica durante toda la corrida.
- Un perfil de averías como `Prensas | prensa | acabado, envasado` usa los tiempos entre averías y de reparación de `prensa`. Las máquinas aplican la configuración de forma independiente.

## Etapas de proceso y contenedores

En el inspector de una máquina, abre **Etapas adicionales** y pulsa **Agregar etapa**. Escribe su nombre y configura su distribución de duración. La máquina completa el tiempo base y recorre las etapas de arriba abajo. Una avería o una pausa conserva el tiempo pendiente de la etapa actual. La agenda distingue los fines de etapa del fin de proceso.

Para empacar, activa **Ensambla piezas** y **Empacar en contenedor**. Usa dos entradas para las piezas y las cajas. Por ejemplo, para meter diez piezas tipo 1 en una caja tipo 2, escribe `1:10; 2:1` y elige el tipo resultante 2. El contenedor viaja como una entidad con su carga dentro.

En la máquina que abre las cajas, activa **Separa piezas** y **Desempacar contenedor**. La máquina entrega las piezas originales y luego el contenedor vacío. Una ruta por tipo puede devolver las cajas a la línea o enviarlas a su propia salida. Si una caja llena llega directamente a una salida, se contabilizan como terminadas la caja y todas sus piezas.

## Vehículos guiados con batería (AGV)

En **Construir → Propiedades**, selecciona un grupo de transportadores y activa **Batería y recarga automática (AGV)**. Coloca el grupo en la base, asigna sus servicios con **Usar transporte** y configura la autonomía, la reserva al regresar, la duración de una recarga completa y los puestos de carga disponibles.

Cada AGV lleva una pieza por vuelta. Para aceptar la solicitud debe poder ir desde la base a la recogida, entregar la pieza y regresar con la reserva indicada. Si le falta carga para el siguiente viaje, se recarga en la base. La recarga es proporcional a la energía consumida. Los puestos atienden en el orden de llegada a la cola.

El consumo se mide en metros de circulación efectiva. Durante la corrida, la vista 3D muestra la batería media y cuántos vehículos se recargan o esperan un puesto al seleccionar el grupo. En **Simulación → Diagnóstico**, la bitácora registra los fines de recarga. Si ni una batería llena permite completar una solicitud con la reserva exigida, la corrida indica el trayecto y la autonomía requerida.

## Pasillos

En **Construir**, agrega **Punto de paso** desde la biblioteca. Usa **Conectar** para trazar un tramo
entre dos puntos. Selecciona el punto de origen y abre **Propiedades → Flujo → Tramos de pasillo**.

- **Sentido único** permite circular desde el origen al destino. Una flecha indica el sentido en el plano.
- **Exclusivo** permite ocupar el tramo a un solo vehículo u operario a la vez. El plano lo marca en ámbar. Si el tramo está reservado, quien va a cruzar espera en su entrada.

Las opciones son independientes. Pulsa **Aplicar** después de editarlas. Si hay un tramo duplicado en
sentido inverso, quítalo antes de configurar las reglas. Los vehículos y operarios entran por el punto
de paso más cercano a cada elemento y usan el recorrido permitido más corto. La corrida informa si
no hay recorrido para un trayecto solicitado.

En un recorrido con tramos regulados, quien recibe otro encargo termina el recorrido ya reservado
antes de iniciar el siguiente. Las métricas de distancia y caminata cuentan el movimiento efectivo.
**Quitar tramo seleccionado** borra el tramo. Borrar un punto también retira los tramos que lo usan.

## Huecos y preparación de pedidos

Cada pieza ocupa el primer hueco libre y conserva su bahía y nivel hasta que se retira. Los huecos se llenan desde el nivel inferior de cada bahía. En la vista de simulación, una pieza puede dejar un hueco vacío entre otras piezas.

En **Construir → Propiedades**, selecciona un almacén, activa **Salida por pedido** y pulsa **Editar pedidos**. Para cada pedido, escribe un nombre, el tiempo de activación en segundos y la cantidad. Usa el número de tipo de producto o deja el tipo vacío para aceptar cualquiera. Pulsa **Aceptar** y después **Aplicar**. Con la salida por pedido activa, un almacén sin pedidos programados retiene su inventario.

Un pedido toma las primeras piezas compatibles que hayan cumplido la estancia mínima. Si el stock es insuficiente, asigna lo disponible y espera el saldo. Una pieza asignada sigue en su hueco hasta salir hacia el destino o subir al vehículo.

En **Ejecutar**, selecciona el almacén y abre **Inventario y pedidos** durante una pausa o al finalizar. Puedes consultar el identificador y el tipo de cada pieza por bahía y nivel. La pestaña **Pedidos** distingue las cantidades por asignar, asignadas y retiradas.

## Sensores, estaciones, desvíos y uniones de cintas

Selecciona una cinta y abre **Propiedades → Proceso → Puntos en la cinta**. Agrega un nombre y su distancia en metros desde la entrada. Escribe **0** en la espera para un sensor. Una espera positiva convierte el punto en una estación que detiene cada pieza al llegar. Acepta y pulsa **Aplicar** en el inspector. El plano 2D marca los sensores con puntos y las estaciones con marcas rectangulares.

En **Simulación → Diagnóstico**, activa **Registrar eventos** para ver la hora, el nombre del sensor o estación y el identificador de la pieza que llegó. Las piezas que esperan detrás de una estación conservan la separación de la cinta.

Para un **desvío**, conecta una cinta a varios destinos y elige **Según tipo** en su regla de salida. Asigna el tipo de producto en cada destino según corresponda. Para una **unión**, conecta los ramales de entrada a una misma cinta. Puedes activar **Jalar piezas** en esa cinta para elegir entre los ramales que ya tienen piezas esperando, por ejemplo, por prioridad.

## Vista 3D

«3D» (barra de la planta, en Construir y en Simulación) muestra la misma planta en tres
dimensiones. «Ver en 2D» vuelve al plano. En 3D
un clic elige el elemento (Ctrl+clic modifica la selección). El inspector y la lista siguen el cambio.
La tarjeta de la esquina muestra el nombre, el tipo y el estado del elemento.

En **Construir**, activa **Mover 3D** y arrastra un elemento con el botón izquierdo. El contorno y la
tarjeta indican el destino en metros mientras arrastras. Suelta dentro de la vista para confirmar o
pulsa Escape para cancelar. Si está activado **Ajustar a la cuadrícula**, la posición se ajusta a 0,5 m.
El plano 2D refleja la nueva posición. Puedes guardarla, deshacerla o rehacerla.

En **Construir → 3D**, abre **Agregar** y arrastra una miniatura sobre el suelo. La vista previa sigue la cuadrícula si está activada. Al soltar, la planta se actualiza en ambas vistas. Para elegir el lugar automáticamente, pulsa una miniatura o usa Intro en el buscador. Si no queda espacio cerca del centro, aleja la cámara. Al arrastrar manualmente, evita superponer equipos.

Activa **Conectar** para ver las rutas existentes. Pulsa primero el equipo de origen y luego el destino. La línea discontinua sigue el puntero. Si te equivocas de origen, pulsa el fondo para empezar de nuevo. **Esc** o cambiar de vista cancela la conexión pendiente. **Seleccionar** desactiva tanto Conectar como Mover 3D. El arrastre desde la biblioteca está desactivado mientras conectas.

Para practicar, agrega una entrada, una cola, una máquina y una salida. Conecta cada pareja consecutiva, sal de la herramienta y cambia a 2D para revisar los puertos. Usa **Deshacer** para retirar la última conexión.

Para girar alrededor de la planta, arrastra el fondo con el botón izquierdo. Arrastra con el botón derecho o
central para desplazar la cámara y usa la rueda para cambiar el zoom. Con el foco en la vista, las flechas
giran la cámara y + y − cambian el zoom. «Ajustar»
vuelve a mirar la planta entera desde delante y arriba. La cámara no se guarda en el archivo.

Cada elemento conserva su huella del plano. Los modelos básicos representan una tolva, un palé de cajas, una cabina con baliza y una mesa de rodillos. La baliza señala el estado de la máquina (verde trabajando, ámbar preparando, naranja bloqueada, rojo en avería, gris libre y gris claro fuera de turno). La cinta se apoya sobre patas y el almacén con un estante por nivel (1 m por nivel), bases de operarios y transportadores pintadas en el
suelo, y bloques y recursos como fichas con su símbolo. Durante la corrida se ven las piezas (cubos de
0,4 m del color de su tipo) en colas, cintas, almacenes, bloques, encima de las máquinas y en los
carros, y los operarios que caminan; mientras se construye, los carros esperan en su base y los
operarios de pie sobre ella. Para que una planta grande siga ágil se dibujan como mucho 4.000 piezas
por elemento (32 en una cola, 12 en un bloque) y las cajas del mismo color van en una sola malla.

La aplicación genera 24 representaciones a partir de la geometría de los equipos. La ensambladora tiene dos brazos, la separadora una prensa y dos ramales y el multiprocesador tres cabezales escalonados. La empacadora muestra un pórtico y la desempacadora un elevador. El procesador paralelo tiene dos carriles, el de lotes una cuba, el inspector de calidad un escáner y el clasificador un desvío.

Los bloques de lógica conservan sus símbolos. Asignar usa un cabezal, Esperar un reloj, Tomar recurso una barrera baja, Soltar recurso una barrera levantada y Sincronizar dos columnas unidas. Recurso aparece como banco de herramientas. Las siluetas identifican funciones. El número de cabezales, carriles o cajones dibujados no determina los valores configurados en Propiedades.

El catálogo alternativo de Kenney Factory Kit se conserva con licencia CC0 en Models/CREDITOS.txt. Las cajas del palé de salida son parte del modelo visual. Para conocer la cantidad recibida consulta los indicadores.

## Construir una planta

1. Nuevo (Ctrl+N) crea una planta vacía, previa resolución de cambios sin guardar.
2. Abre **+ Agregar** y haz clic en Entrada, Cola, Máquina o Salida, o arrastra el objeto al plano.
3. Arrastra elementos para posicionarlos, o escribe X e Y en **Propiedades → General → Posición en el plano**. Arrastra el fondo para
   desplazar la planta y usa la rueda para acercarte. **Ajustar** encuadra toda la planta.
4. Conectar: pulsa el origen y después el destino. Escape termina el modo. No se admiten conexiones
   duplicadas, hacia entradas, desde salidas ni un nodo consigo mismo. La segunda salida cambia
   destino fijo a turnos. Otras reglas se eligen en propiedades.
5. Selecciona un elemento y edita sus propiedades; Aplicar confirma. También se aplican antes de
   cambiar selección, guardar o ejecutar. Un valor inválido conserva la selección para corregirlo.
6. En Proyecto configura nombre, horizonte en segundos y semilla; Aplicar configuración confirma
   esos campos como un paso. Los decimales aceptan punto o coma,
   sin separadores de miles. Pesos positivos, capacidades positivas o ilimitadas.
7. Guarda (Ctrl+S) o abre (Ctrl+O) un archivo `.sim.json`. Se conservan las posiciones del plano.
8. Ejecuta. Los controles de corrida (abajo) permiten pausar, avanzar por eventos y reiniciar.

Eliminar retira los elementos seleccionados y sus conexiones; Deshacer permite restaurarlos.
El guardado exige un modelo válido: las entradas, colas y máquinas deben tener destinos;
no se guardan borradores incompletos. Los mensajes explican qué falta. No hay límite comercial
de 30 elementos; la capacidad práctica depende del modelo y del equipo.

## Selección y grupos

Ctrl+clic agrega o quita elementos de la selección. Mayús+arrastrar sobre el fondo selecciona los
elementos tocados por el rectángulo. Todo o Ctrl+A selecciona la planta completa. Un clic en un
elemento fuera del grupo cambia a selección individual; arrastrar un miembro del grupo mueve a
todos. El desplazamiento se limita como conjunto en los bordes del plano para mantener distancias.
Escape cancela el gesto antes de confirmar. Con varios nodos el inspector muestra instrucciones;
para editar propiedades selecciona uno solo. Seleccionar y copiar no generan pasos de historial.

Copiar/Ctrl+C guarda el grupo en el portapapeles interno de la aplicación. Pegar/Ctrl+V duplica
ese grupo con identificadores nuevos y un desplazamiento adicional de 32 unidades por pegado.
Se conservan parámetros, posiciones relativas, orden, reglas y pesos; solo se copian conexiones
entre miembros del grupo. Las conexiones con elementos externos se omiten y pueden requerir
reconexión o ajustar pesos antes de guardar/ejecutar. No se enlaza la copia con el grupo original.
El portapapeles conserva únicamente la última selección copiada y sirve al crear/abrir otra planta
en la misma ventana; no se comparte con otras ventanas ni con aplicaciones externas.

Pegar, mover o eliminar todo un grupo cuenta como un solo paso de deshacer/rehacer, conservando
el orden y las conexiones restauradas. Eliminar también retira las conexiones entrantes desde
elementos ajenos al grupo. Los valores inválidos del inspector impiden la acción y conservan la
selección y el portapapeles anteriores. Dentro de campos de texto Ctrl+A/C/V mantiene la selección,
copia y pegado nativos del texto. Las acciones de modelo se bloquean durante ejecución y E/S.

## Deshacer y rehacer

Usa los botones del plano, Ctrl+Z para deshacer y Ctrl+Y o Ctrl+Mayús+Z para rehacer. Dentro de un
campo de texto los atajos actúan sobre ese texto; los botones actúan sobre el modelo. Cambiar
selección o zoom no crea pasos. Un arrastre completo cuenta como un solo paso al soltar el ratón.

El historial conserva hasta 100 operaciones de agregar, eliminar, mover, conectar, editar propiedades
y configurar el proyecto. Los campos pendientes válidos se confirman antes de usar los botones;
Deshacer revierte el último grupo confirmado. Si algún campo es inválido, no se modifica el modelo
ni se descarta rehacer. Una edición nueva confirmada elimina la rama de rehacer. No hay historial
durante corridas/E/S; Nuevo y Abrir empiezan con historial vacío. El historial no se guarda en JSON.

Deshacer hasta la revisión guardada quita la marca de cambios pendientes, incluso tras reconstruir
el grafo. Restaurar historial limpia resultados y cancela el modo Conectar; la selección se conserva
si el nodo todavía existe. Rehacer no recupera resultados de una corrida anterior.

## Controles de corrida

Si el equipo se retrasa, la animación con velocidad fija puede tardar más de lo previsto. El reloj limita el avance acumulado para evitar saltos bruscos. Todos los eventos se siguen procesando. Si solo necesitas los resultados, elige **Máxima, sin gráficos**. Consulta las [prácticas de estabilidad](STABILITY-RC1.5.1.md).

En Ejecutar: **Ejecutar/Continuar** (F5) corre hasta el horizonte refrescando planta y resultados
como mucho cada 200 ms; en pausa el mismo botón dice Continuar. **Pausar** (F6) detiene entre dos
eventos y muestra ese instante. **Paso** (F10) ejecuta el siguiente evento del calendario (sin
corrida, empieza una en t = 0). **Reiniciar** (Ctrl+Mayús+F5) vuelve a t = 0. La barra muestra el
avance, «t = … de … s» y los eventos ejecutados. En pausa se puede guardar, cambiar de modo y mirar;
cambiar el modelo o la configuración descarta la corrida y la siguiente empieza de cero (mover
elementos la conserva, salvo que haya transportadores, porque usan las distancias). Al llegar al
horizonte se corren las demás réplicas como antes; Pausar las detiene y muestra las terminadas.
Pausas y pasos no cambian el resultado: es el mismo que corriendo de una vez.

**Velocidad**: 1×, 2×, 5×, 10×, 30×, 100×, 1000× (segundos simulados por segundo real), Máxima (lo
más rápido, refrescando cada 200 ms) y Máxima sin gráficos (solo se ve al pausar o terminar). Se
puede cambiar mientras corre y sigue desde donde está. **Parar en (s)**: la corrida se pausa sola
exactamente en ese tiempo si es mayor que el actual y menor que el horizonte. Con una velocidad
elegida la planta se dibuja unas 30 veces por segundo: piezas en su posición real sobre las cintas,
vehículos de transporte viajando (con su pieza si van cargados; quedan donde descargaron), una barra
con el avance del trabajo en cada máquina (ámbar al preparar, quieta en avería) y las piezas en
espera de cada cola como cuadritos. Las tablas se refrescan como mucho cada 200 ms. Ni la velocidad
ni la parada cambian los resultados.

## Diagnóstico de la corrida

En **Simulación**, abre **Diagnóstico**. El panel ocupa el mismo espacio lateral que **Gráficas**.
Las listas se actualizan al reiniciar, pausar y terminar, y permiten inspeccionar el estado si
la corrida falla.

- **Próximos eventos** muestra hasta 100 eventos programados, con el tiempo, el elemento
  y la actividad. Los que coinciden en el reloj respetan el orden de prioridad y programación.
- **Exportar bitácora a Excel…** guarda los eventos que siguen en la bitácora, desde el más antiguo hasta el más reciente. La hoja contiene tiempo en segundos, elemento y actividad.
- **Bitácora** se activa con **Registrar eventos**. Guarda hasta los 10 000 eventos más recientes
  desde que se activó y muestra cuántos antiguos se descartaron. Al desactivarla conserva lo
  que ya se registró. Una transferencia inmediata forma parte del evento que la desencadenó.
- **Puntos de parada** permite elegir un elemento, escribir una condición o usar ambos.
  El punto se comprueba al terminar el evento, con las transferencias ya resueltas. Un punto
  de elemento se activa en los eventos que ese elemento programa. Por ejemplo, el punto de
  una máquina se activa al concluir un proceso. Una condición sin elemento se activa cuando
  pasa de falsa a verdadera. Con elemento y condición se detiene si ambas coinciden.

Para detenerte cuando salga la primera pieza de la línea de referencia, selecciona
**Cualquier elemento**, escribe `salidas(salida) >= 1` y pulsa **Agregar punto**. Puedes usar
`tiempo`, `contenido(cola)`, `salidas(maquina)`, etiquetas y valores libres. `salidas(salida)`
cuenta las piezas recibidas por el elemento de salida y `esta` requiere un elemento elegido.
Las condiciones deben ser deterministas. Si su cálculo falla durante la corrida, la sesión
se detiene y desactiva esa condición para que puedas continuar.

**Continuar** (F5) reanuda la corrida y **Paso** (F10) ejecuta el siguiente evento. Al
reiniciar se vacía la bitácora y se conservan los puntos del modelo. Al cambiar el modelo
se descartan las paradas y los datos de la corrida. Los puntos de parada son de trabajo
y no se guardan en el archivo del proyecto.

## Separación y memoria

EditorDocument (Application) conserva definiciones inmutables y posiciones. RunSession es dueña de
la réplica 1 y la avanza en segundo plano por tramos; la ventana recibe instantáneas inmutables.
La edición queda bloqueada mientras corre y durante E/S. No hay acceso concurrente al motor.
Cambiar parámetros borra resultados anteriores; mover una figura los conserva (salvo con
transportadores).
Abrir un archivo fallido conserva el proyecto actual. Los cambios pendientes requieren guardar,
descartar o cancelar antes de reemplazar/cerrar.

GraphSurface es una superficie de dibujo WPF con descarte fuera del área visible y caché de texto
limitada al proyecto/instantánea actual. No crea controles por entidad ni conserva fotogramas.
Los resultados usan una tabla virtualizada. Sin temporizadores de refresco ni historial de ejecución.
EditorHistory conserva solo definiciones/posiciones afectadas por cada edición, sin copias completas
de la planta. El límite de 100 operaciones no es un máximo de bytes: borrar un nodo muy conectado
retiene temporalmente sus conexiones para poder recuperarlas. Se liberan referencias de pasos
descartados al superar el límite o crear otra rama. El marcador de guardado conserva un número
de revisión, sin mantener otro proyecto completo en memoria.
No se promete una cifra universal de RAM: se mide por escenario y se conserva el motor sin cambios.

## Compatibilidad y accesibilidad

Las posiciones del plano se expresan en metros. El lector admite proyectos antiguos y el guardado elige la versión mínima que conserva la configuración. Consulta los [detalles de persistencia](PERSISTENCE.md). Para retomar el trabajo, guarda el proyecto y exporta por separado los resultados que necesites.

Los controles nativos permiten navegación por teclado. Algunas operaciones sobre la planta requieren ratón. En **Ayuda → Atajos de teclado** puedes consultar las teclas para editar y controlar la corrida.

## Medir la edición

`./scripts/Measure-Editor.ps1 -Repetitions 5` ejecuta G1 en cinco procesos nuevos Release.
La carga tiene 5.000 salidas y un grupo de 2.500: copiar, pegar, mover, eliminar, deshacer tres,
rehacer tres y deshacer tres. Comprueba restauración exacta y termina con tres entradas de rehacer.
La referencia en benchmarks/editor-group-baseline.json registra mediana 115,60 ms para las doce
mutaciones (incluye copiar y validaciones), 17.949.672 bytes asignados y una diferencia aproximada
de 876.464 bytes gestionados tras GC. Las asignaciones transitorias no son memoria retenida.
Es una primera referencia de edición sin WPF, sin rutas y sin simulación: no mide fluidez ni
memoria de gráficos o redes conectadas, y no demuestra una mejora frente a la versión anterior.
