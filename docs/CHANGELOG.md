# Historial de entregas

[Inicio](../README.md) · [Documentación](README.md) · [Registro técnico](DEVELOPMENT.md)

Cada apartado refleja el alcance en la fecha de esa entrega. Para conocer la versión vigente, consulta la [hoja de ruta](ROADMAP.md).

## 1.0.0-RC1.5.2 · Integración con Windows

- Abrir proyectos desde el Explorador y guardar copias .simetra sin cambiar el formato JSON. Se mantiene la lectura de .sim.json.
- Crear accesos en Inicio y escritorio y permitir la retirada desde Aplicaciones instaladas. [Guía de instalación](SIMETRA-RC1.4.md).

## 1.0.0-RC1.5.1 · Estabilidad en clase

Las corridas animadas limitan el avance acumulado tras un retraso del sistema. El instalador incorpora [diez ejercicios con resultados de referencia](STABILITY-RC1.5.1.md) además de los cuatro anteriores.

## 1.0.0-RC1.4 · SIMETRA Education

Consulta la [guía de instalación y desinstalación](SIMETRA-RC1.4.md) para Windows x64. La candidata incluye cuatro ejercicios de referencia. El manual del editor sigue disponible en [docs/EDITOR.md](EDITOR.md).

## 1.0.0-RC1.3 · Fluidez en 2D y 3D

El plano reutiliza dibujos durante la edición. En equipos con capacidad gráfica limitada, la vista 3D ajusta automáticamente el detalle durante el movimiento. Consulta las [mediciones y sus límites](VALIDATION-RC1.3.md).

## 1.0.0-RC1.2 · Casos para el aula

Abre los [cuatro ejercicios con resultados de referencia](VALIDATION-RC1.2.md) desde Archivo → Abrir. Incluyen un autolavado, una ventanilla y dos configuraciones de personal. La guía explica cómo contrastar los resultados con SimPy, FlexSim y teoría de colas.

## 1.0.0-RC1.1 · Auditoría funcional

Esta candidata mejora los diagnósticos de conexiones, conserva los cambios de función de las estaciones y mantiene el formato de proyecto 33. Consulta el [informe funcional](AUDIT-RC1.1.md) y la [planta de los 33 objetos](../samples/projects/auditoria-33.sim.json).

## 0.9.9.2 · Tu primera simulación

Pulsa **Empezar guía** en la franja superior. En ocho pasos construirás una línea y verás cuántas piezas salen. Si prefieres explorar el ejemplo que ya está abierto, pulsa **Cerrar**. Puedes volver desde **Ayuda → Mi primera simulación**.

En **Archivo → Nuevo desde plantilla** encontrarás siete prácticas agrupadas por nivel. Consulta la [guía para estudiantes](EDITOR.md#tu-primera-simulación) y las [mediciones de fluidez](VALIDATION-0992.md).

## 0.9.9.1 · Validación de la planta completa

Para mostrar el movimiento en clase, selecciona **1×** o **2×** antes de ejecutar. Usa **Máxima** para obtener resultados pronto. A esa velocidad la planta se actualiza cada 200 ms.

En **Archivo → Abrir**, selecciona [Auditoría de los 33 objetos](../samples/projects/auditoria-33.sim.json). Usa **Ajustar** y ejecuta a velocidad máxima. A los 5000 segundos se esperan **22 salidas**, cuatro viajes de transporte y cero entidades pendientes. El modelo reúne cinco circuitos independientes con unidades distintas. Consulta la [guía de validación](VALIDATION-0991.md) para interpretar cada salida y repetir los ensayos.

## 0.9.9 · Búsqueda, rendimiento y compatibilidad

En **Construir**, busca por palabras en la biblioteca. Prueba `fluido tuberia`, `valve` o `robot`. **Enter** agrega el primer resultado y **Esc** borra el filtro. El inventario permite combinar el nombre del equipo con su identificador para localizarlo en la planta.

Esta entrega conserva el formato de proyecto hasta la versión 33. Consulta la [validación de la 0.9.9](VALIDATION-099.md) para ver las mediciones por vista y el alcance de las pruebas.

## 0.9.8.2 · Personas y fluidos

Abre **Archivo → Nuevo desde plantilla** y elige **Personas en una senda** o **Tanque y válvula**. Ejecuta a velocidad **1×** y selecciona la senda o el tanque para ver su ocupación.

- [Personas en una senda](../samples/projects/personas.sim.json) muestra 16 personas que recorren 10 m a 1,25 m/s. El trayecto sin bloqueos dura 8 s.
- [Tanque y válvula](../samples/projects/fluidos.sim.json) recibe 16 L. El tanque admite 6 L, la válvula tarda 2 s por litro y la tubería añade 6 s de recorrido. Marca **Válvula cerrada** antes de ejecutar para observar cómo se llena el tanque.

Cada entidad representa una persona o un litro. Consulta los [supuestos y límites del modelo](EDITOR.md#personas-y-fluidos).

## 0.9.8.1 · Robot industrial, puente grúa y elevador

Abre **Archivo → Nuevo desde plantilla → Robot, puente grúa y elevador**. En **3D**, elige velocidad **1×** y pulsa **Ejecutar** para ver los tres mecanismos. La [línea de ejemplo](../samples/projects/manipulacion.sim.json) entrega las piezas a los 22, 34 y 46 segundos. Para construir otra línea, busca **Manipulación** en la biblioteca.

Las tres estaciones trabajan en una posición fija con una pieza por ciclo. El recorrido local se representa en la vista 3D. El tiempo de traslado se configura en el inspector y se mantiene al mover un equipo en el plano.

## Novedades de la 0.9.8

Desde **Construir → Editar → Preferencias** elige el tema claro, oscuro o del sistema, el tamaño del texto, la cuadrícula 2D y el fondo 3D. Puedes recordar los paneles y elegir la velocidad inicial. Los ajustes son locales y se guardan al pulsar **Aplicar**. Consulta el [manual](EDITOR.md).

## Novedades de la 0.9.7

Abre **Simulación → Tablero** y pulsa **+** para elegir Producción, Recursos, Cuellos de botella o un tablero en blanco. Cada pestaña guarda sus tarjetas con el proyecto. Selecciona un equipo en la planta para añadir un indicador y elige una presentación compatible. El menú **⋯** de la tarjeta exporta una imagen PNG y el del tablero genera un informe HTML independiente.

## Novedades de la 0.9.6.1

Abre **Configuración → Corrida** y elige segundos, minutos, horas o días. Para una máquina concreta, selecciona **Tiempo en → Minutos** y escribe `5` en **Tiempo de proceso**. El mismo campo admite `5 min` o `00:05:00`. Cambiar de unidad conserva la duración. Puedes mostrar el reloj como **HH:MM:SS**.

Consulta el [manual del editor](EDITOR.md) para conocer los formatos y las excepciones.

## Novedades de la 0.9.6

Pulsa **↗** en la cabecera de **Biblioteca y Modelo**, **Propiedades** o **Configuración** para mover ese panel a una ventana independiente. **↙** o cerrar la ventana lo devuelve a su lugar. La distribución inicial se mantiene y **Vista → Restablecer distribución** reúne todos los paneles.

## Novedades de la 0.9.5

En **Construir → 3D**, arrastra cualquiera de los 33 objetos desde la biblioteca hasta el suelo. La miniatura anticipa dónde se colocará. Usa **Mover 3D** para corregir su posición y **Conectar** para ver las flechas de las rutas y elegir origen y destino. Pulsa **Esc** para salir de Conectar. Los cambios y el historial se comparten con el plano 2D.

## Novedades de la 0.9.4

El inspector se adapta a los 33 objetos de la biblioteca. En **Construir**, selecciona un objeto para editar los ajustes básicos. **Más opciones** muestra las pestañas completas y **Volver a lo básico** recupera la vista sencilla. Haz doble clic en el plano o en la vista 3D para ampliar el editor. Cambiar de pestaña conserva los valores pendientes.

En **Simulación**, activa **Ficha** y selecciona un objeto para consultar las mediciones de la primera réplica. Despliega **Más indicadores** para consultar las tasas y los promedios adicionales. El [manual del editor](EDITOR.md) explica qué muestra cada pestaña.

## Novedades de la 0.9.3

**Construir → Biblioteca** presenta miniaturas generadas con los modelos de la planta. Los 33 objetos tienen una representación propia. La entrada usa una tolva, la cola una mesa de rodillos, la máquina una cabina con panel de control y la salida un palé de cajas. En 3D, el contorno turquesa identifica el equipo seleccionado.

## Ventana principal de la 0.9.2

La barra superior muestra el nombre del proyecto y el estado de guardado. Los siete menús siguen disponibles al cambiar de modo. Abre **Datos → Tablas** para editar datos, **Análisis → Tablero de indicadores** para ver las tarjetas o **Ayuda → Atajos de teclado** para consultar los controles. En ventanas estrechas, Archivo y Editar conservan las acciones que se ocultan en la barra.

## Tema industrial de la 0.9.1

El nuevo tema industrial usa azul petróleo en la cabecera y turquesa en las selecciones. Los iconos vectoriales acompañan las acciones de archivo, edición y simulación. Se mantienen los atajos y la distribución de los paneles. El [sistema visual](../DESIGN.md) describe los colores y componentes.

## Validación de la 0.9

En **Construir → Diagnóstico**, revisa qué equipos quedan fuera del recorrido de las piezas.
El panel señala los puertos pendientes y, al completarlos, comprueba si cada equipo se puede
alcanzar desde una entrada y tiene un camino a una salida. Usa **Ir al elemento** para localizarlo.

Las tarjetas de planta y el tablero calculan las estadísticas de los equipos solicitados.
Consulta las [pruebas de validación y rendimiento](DEVELOPMENT.md).

## Editor y recuperación de la 0.8

En **Construir → Archivo → Nuevo desde plantilla** puedes empezar con una línea de producción,
dos variantes de cola o tres máquinas con un operario compartido. Para alinear o distribuir
varios equipos, usa **Editar → Organizar selección**.

Cada 30 segundos el editor comprueba si hay cambios y guarda una copia local cuando está libre
y el proyecto es válido. Tras un cierre inesperado, usa **Archivo → Recuperar copia**.
Consulta el [manual del editor](EDITOR.md) para conocer los límites de la recuperación.

## Tablero de la 0.7

En **Simulación → Tablero**, selecciona la salida y usa **Añadir** para incluir **Piezas recibidas**
y **Tasa acumulada por hora**. Puedes combinar tarjetas de varios equipos, cambiar sus títulos
y ordenarlas. Al guardar el proyecto se conservan el tablero y los indicadores fijados en la planta.
Cada corrida empieza con las mediciones en blanco.

## Indicadores sobre la planta

**Simulación → Indicadores** muestra estadísticas sobre los objetos en 2D y 3D.
Selecciona un equipo y pulsa **Fijar** para conservar su tarjeta al elegir otro. Las tarjetas
siguen a la planta al cambiar de vista y se reinician con la corrida. Consulta el [manual del editor](EDITOR.md).

Prueba la [línea de referencia](../samples/projects/reference.sim.json) con sus valores originales.
Al terminar los 40 segundos, la salida habrá recibido 4 piezas, equivalentes a **360 por hora**.
La máquina tendrá **40 % de utilización**. Selecciónala y pulsa **Ver Gantt** para examinar
sus intervalos de actividad.

La siguiente entrega propuesta es la 0.9.8.2, dedicada a personas y fluidos.

## Operarios y recursos desde la 0.5

Los grupos fijos y móviles pueden atender solicitudes por prioridad. Las máquinas y sus etapas
pueden pedir operarios con distinta urgencia. Los recursos compartidos admiten tres reglas de
asignación. Consulta la ocupación, los operarios asignados y las solicitudes pendientes en
**Simulación → Diagnóstico → Recursos**.

Abre [Tres máquinas y un operario](../samples/projects/prioridad-operarios.sim.json) y avanza
tres eventos con **Paso**. En el segundo 2, la máquina «inicio» ocupa al único operario.
«urgente» pidió ayuda después de «normal», pero su prioridad −1 le da el siguiente turno.
Cambia el grupo «equipo» a **Orden de solicitud** y repite para comparar el orden.

## Puertos y conexiones desde la 0.4

Selecciona un equipo en 2D para ver los números de salida e ingreso. Pulsa una flecha para
editar su ruta o cambiar el orden de las conexiones. En **Simulación → Diagnóstico → Conexiones**
puedes consultar las entregas por ruta, ver desde cuándo espera cada salida y resaltar el
sentido de circulación en 2D o 3D.

Prueba el [ejemplo de espera circular](../samples/projects/espera-circular.sim.json).
Al avanzar tres eventos, la primera máquina espera mientras la segunda trabaja.
Al terminar el cuarto evento las dos se esperan entre sí. El monitor identifica el ciclo
y quedan dos piezas pendientes. Consulta el [manual del editor](EDITOR.md).

## Producción desde la 0.3

La 0.3 incorporó **colas por grupos, separación de piezas, procesamiento por lotes y etapas ordenables**.

### Qué objeto elegir

En **Construir → Biblioteca** puedes buscar y colocar 13 opciones de producción. La vista 3D
usa geometría propia para distinguir las estaciones por su forma. Se conserva el catálogo alternativo
de [Kenney Factory Kit](../src/Simulador.Desktop/Models/CREDITOS.txt) con licencia CC0.

| Necesidad | Objeto | Qué configurar |
|---|---|---|
| Crear y retirar piezas | Entrada y Salida | Intervalos, grupos, tipos y total de llegadas en la entrada |
| Esperar antes de avanzar | Cola | Capacidad, orden, tamaño del grupo y plazo de liberación |
| Trabajar una pieza por puesto | Máquina y Procesador paralelo | Tiempo de servicio y puestos independientes |
| Procesar varias piezas juntas | Procesador por lotes | Tamaño y espera máxima antes de iniciar un ciclo incompleto |
| Ejecutar operaciones consecutivas | Multiprocesador | Proceso base, orden de etapas, tiempos y equipos |
| Armar o dividir un producto | Ensambladora y Separadora | Receta por origen y tipo, transformación o copias |
| Conservar las piezas dentro de una caja | Empacadora y Desempacadora | Contenedor, extracción parcial, orden y destino de la caja |
| Distribuir el flujo | Inspector de calidad y Clasificador | Pesos de aprobación, rechazo y reproceso o rutas por tipo |

La cola libera piezas hacia el siguiente equipo según su capacidad. El procesador por lotes
atiende al grupo en un ciclo compartido.
