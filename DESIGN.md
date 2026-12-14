# SIMETRA Education · Diseño del espacio de trabajo

[Producto](PRODUCT.md) · [Manual](docs/EDITOR.md) · [Documentación](docs/README.md)

## Identidad visual

La cabecera oscura usa el logotipo blanco. La guía muestra el isotipo y **Ayuda → Acerca de SIMETRA** presenta el logotipo a color y la versión de la compilación. Los archivos de la aplicación están en [Brand](src/Simulador.Desktop/Brand). El [material de distribución](docs/brand) incluye el icono fuente, el lateral del instalador y el banner. Mantén la proporción y la transparencia de cada original.

## Tableros

El panel de simulación conserva la planta visible. Una fila de pestañas agrupa los tableros. El botón + ofrece plantillas y el menú de cada tarjeta reúne las acciones secundarias. Los gráficos usan el mismo turquesa que la selección. El tamaño se ajusta en vertical para conservar la lectura en ventanas estrechas.

## Unidades de tiempo

El inspector comparte un selector **Tiempo en** entre los campos del mismo objeto. La vista básica lo muestra en entradas, máquinas y flotas. El resto lo ofrece al ampliar las opciones. La configuración de corrida reúne la unidad global y el formato del reloj.

## Paneles flotantes

La flecha de la cabecera separa el panel y cambia de dirección para acoplarlo. La chincheta solo aparece en los laterales acoplados. Cada ventana conserva los controles del panel original y usa los bordes del sistema para moverse y cambiar de tamaño.

## Construcción 3D

La biblioteca usa la misma miniatura durante el arrastre. Las flechas turquesa en el suelo aparecen con **Conectar** y la línea discontinua marca la conexión pendiente. Seleccionar, mover y conectar son herramientas excluyentes.

## Inspector contextual

La cabecera combina la miniatura del catálogo con la selección. La vista inicial muestra los campos de uso frecuente. **Más opciones** revela hasta seis pestañas en tres columnas. Los tiempos constantes se editan directamente en la unidad seleccionada. La ficha separa las tasas y los promedios secundarios bajo **Más indicadores**. El pie mantiene **Aplicar** y **Revertir** visibles al desplazar los campos. La ventana ampliada reutiliza el editor lateral. Las lecturas de la ficha y de Estadísticas comparten la misma presentación.

## Distribución

La ventana WPF organiza el trabajo en **Construir**, **Simulación** y **Analizar**. El encabezado azul petróleo centra el proyecto entre la marca y el estado de guardado. Una fila blanca agrupa siete menús y las pestañas de modo. La barra de herramientas reúne edición y corrida en una fila. **Ejecutar** usa un fondo verde menta y la pestaña de modo activa tiene un subrayado.

En **Construir**, el plano central usa la misma escala en los cambios de distribución. A la izquierda, **Biblioteca** y **Modelo** comparten un explorador. A la derecha, **Propiedades** prioriza los campos del equipo, sus conexiones y los grupos plegados. Los dos laterales se pueden acoplar o superponer. El panel inferior **Diagnóstico** lista las salidas requeridas que faltan y permite localizar su equipo.

La cabecera del plano alterna 2D, 3D y pantalla completa. Los dos pasos de **Conectar** aparecen sobre la cuadrícula. Las rutas provisionales son punteadas. En **Simulación** están las gráficas y el diagnóstico de corrida. En **Analizar** se reúnen indicadores, tablas, gráficas, exportación e informes.

En Analizar, las vistas de resultados se eligen desde un lateral. Las acciones de guardar y comparar escenarios pertenecen a su propia vista. Los monitores de gráficas y diagnóstico se cierran también desde su cabecera.

## Estaciones de manipulación

El grupo Manipulación de la biblioteca reúne un brazo naranja con pinza, un puente amarillo con carro y un elevador azul con plataforma. Las miniaturas usan la geometría de la vista 3D. Los tres tiempos aparecen en el inspector básico con una unidad común. La ficha avanzada mantiene fija la secuencia y permite editar los parámetros de cada fase.

## Preferencias y contraste

El tema claro es el inicial. El oscuro combina superficies azul petróleo con texto claro y selecciones turquesa. La cuadrícula y las cotas se adaptan al tema en plantas sin plano importado. Los planos de fondo conservan su paleta original para mantener el contraste de las anotaciones. Las gráficas exportables, los objetos, las reglas y algunos controles de Windows conservan superficies claras. El selector de tema muestra la selección antes de aplicarla.

## Sistema visual

Las cabeceras laterales usan #065A60. El cubo de identidad usa #33E5CE y el modo activo se subraya en #006862. El diccionario Themes/Workspace.xaml reúne los pinceles y los trazados de las herramientas. La barra usa iconos de 19 DIP sobre las etiquetas. Por debajo de 1210 DIP disponibles se ocultan los accesos de archivo y por debajo de 1080 DIP se ocultan también los de historial.

- Segoe UI, con 11–13 DIP para los controles, 15–17 para encabezados de panel, 22 para el título
  de resultados y 25 para los indicadores. Cifras tabulares en indicadores y reloj.
- Encabezado #003443, superficie del área de trabajo #E7EDF3, paneles #F8FAFC y tinta #152733.
  Selección y cotas #006862, selección suave #D1F3EE y señal de ejecución #B3F4DA.
- Plano 2D y suelo 3D en #F5F8FA. Cuadrícula 2D fina #E4EBF1 y marcada #C7D4DF.
  El color de un elemento sigue indicando su función y el color de la baliza indica el estado.
- Bordes #C7D3DD en divisiones del espacio de trabajo y #94A9B9 en controles. Botones, tabla y
  pestañas tienen estados de selección y foco. Los estados de máquina incluyen nombre y porcentaje.
- Cabecera de 36 DIP y menús de 30 DIP, explorador de 218 DIP, panel de propiedades de 324 DIP y barra de
  estado de 28 DIP. La cinta y la línea de mensajes ajustan su altura al contenido.

## La planta

- Escala 24 px/m al 100 %; zoom de 5 % a 800 % con la rueda. Reglas con número cada 5 m (o la
  potencia siguiente cuando se aleja); la cuadrícula y las marcas se espacian para no saturarse.
- Cada elemento se dibuja a su huella real (entrada 2 × 2, cola 3 × 1,5, máquina 2,5 × 2, salida
  2 × 2, operarios 3,5 × 1,5, transportadores 3 × 2 con un carro, cinta largo × 1, bloques de lógica
  1,5 × 1,5, recurso 3 × 1,5): caja blanca, franja de rol, símbolo centrado (sobre la fila de piezas en
  espera cuando las hay);
  nombre encima, «Tipo · estado» debajo. La cinta muestra rodillos cada 0,5 m y las piezas que lleva.
- Conexiones rectas de borde a borde con flecha; la asignación de operarios, discontinua y sin flecha;
  el recurso, discontinuo en #A33B4C y sin flecha hacia cada bloque que lo toma o lo suelta;
  las que usan transportador, discontinuas en #8C3B6E con su distancia entre centros en una pastilla
  (sin pastilla si hay pasillos, porque el viaje ya no es recto).
- Pasillos: bandas #DDE4E9 de 1 m (mínimo 3 px) con extremos redondeados, debajo de todo; su largo en
  una pastilla blanca en Construir cuando el tramo mide al menos 60 px. Puntos de paso: círculo #5B6F7E
  de 0,5 m (mínimo 3,5 px de radio) con borde blanco y su nombre en 10 px #526575 a la derecha.
- Cotas del elemento seleccionado en Construir: su largo en una pastilla turquesa y el hueco libre
  hasta cada elemento conectado. Barra de escala con el zoom abajo a la derecha.
- Por debajo de 6 px/m se omiten los textos; los elementos pequeños siguen siendo seleccionables.

## La vista 3D

- «Ver en 3D» / «Ver en 2D» en la barra de la planta, junto a «Ajustar», en Construir y en
  Ejecutar. El texto de ayuda de la barra cambia a «Arrastrar: girar · Botón derecho: mover · Rueda: zoom».
- Fondo #E7EDF3; suelo #F5F8FA con líneas cada metro (#E1E9EF, 4 cm) y cada 5 m (#C7D4DF, 8 cm), 10 m
  más allá de la planta. Luz ambiente gris y dos luces direccionales, sin sombras.
- La biblioteca muestra dos columnas con miniaturas ortográficas. Los básicos ocupan su huella original con una tolva de 1,49 m, cabina de 2 m, mesa de rodillos de 0,81 m y palé de 0,772 m. Los bloques de lógica tienen mesas con símbolos y accesorios. El punto de paso aparece como un rombo señalizado.
- La cinta lleva bandas laterales de seguridad y soportes. El almacén conserva un metro por nivel, con montantes azules y travesaños naranjas.
- Piezas: cubos de 0,4 m (0,34 m en los carros) del color de su tipo o #735B19; en el almacén, #C9B88A
  mientras cumplen la estancia mínima. Colas hasta 32 a 0,45 m entre centros (18 por capa); bloques
  hasta 12 (9 por capa); máquina hasta 4 encima; carros hasta 3.
- Baliza de 0,16 × 0,23 m en la esquina trasera derecha de la máquina, con brillo propio: verde #2E8540
  trabajando, ámbar #B7791F preparando, naranja #C05621 bloqueada o esperando transporte, rojo #A32932
  en avería, gris #8FA3B1 libre, gris claro #CBD7DF fuera de turno.
- Carros automáticos amarillos con plataforma de carga y operarios con chaleco y casco. Ambos conservan la orientación de su último movimiento.
- La escena predeterminada usa geometría propia para todo el catálogo. Se mantienen las rutas de carga OBJ alternativas. La baliza y las piezas se ajustan a la altura del modelo.
- Selección con contorno turquesa #00B6A7 a 10 cm de la huella y una
  tarjeta blanca arriba a la izquierda con el nombre (13 px seminegrita) y «Tipo · estado» (11 px
  #526575), las mismas palabras que el plano.
- Cámara: vista desde delante y arriba (42°), girada 20° a la izquierda, ajustada para que entren todas
  las esquinas de la planta. Arrastrar con el botón izquierdo gira; con el derecho o el central
  desplaza; la rueda acerca. Teclado: flechas giran, + y − acercan.

## Comportamiento

- Construir: agregar por clic (al centro de la vista, en un hueco libre) o arrastre; seleccionar
  por la planta o por la lista «En la planta»; mover con ajuste a 0,5 m; escribir X/Y; conectar;
  copiar/pegar (2 m de desplazamiento); deshacer.
- Ejecutar: la planta a todo lo ancho, solo para mirar; Ejecutar/Continuar, Pausar, Paso, Reiniciar,
  Velocidad, Parar en (s), barra de avance de 120 × 6 px y «t = … de … s · n eventos» en cifras
  tabulares; franja de indicadores.
- Animación: piezas #735B19 (cuadrados redondeados) sobre la cinta en su posición, en colas a lo
  largo del borde inferior (0,3 m, entre 3 y 9 px); vehículos 1,2 × 0,8 m en #8C3B6E con borde
  blanco y la pieza dentro si van cargados; barra de trabajo de 3 px al pie de la máquina en su color
  de rol (#B7791F al preparar) sobre #E9EDF0; operarios que caminan como círculos de 0,6 m en
  #9A4A2F con borde blanco, dibujados 1,6 m a la izquierda de su posición (junto a la máquina, sin
  tapar su símbolo) y escalonados 0,7 m en vertical. Solo se anima lo que el modelo simula.
- Colores por tipo: una pieza cuyo tipo tiene color en el catálogo se pinta de ese color en colas,
  cintas y vehículos; las demás siguen en #735B19. Paleta con nombre, oscura para leerse sobre el plano
  y separada del ocre de las piezas: rojo #B03A2E, naranja #C8661A, amarillo #B8920F, verde #2E7D4F,
  turquesa #1B8A8A, azul #1F6FB2, morado #6E4A9E, gris #6B7B88. Sin leyenda en la planta: los nombres
  están en Configuración → Corrida y en la tabla de tipos.
- Condiciones «Según atributo»: una fila por conexión con el destino (86 px, recortado) y su caja.
  El botón Ejecutar de la barra superior lleva a este modo.
- Analizar reúne los indicadores y las pestañas de resultados. «Guardar escenario», «Exportar
  tablas…» e «Informe…» se habilitan al terminar una corrida.
- Series: una línea de 2 px en #1F6FB2. El título identifica la medida. Calentamiento en
  #EEF2F5 con su nombre, rejilla #E5EBF0 de 1 px, eje #BDCDD8, marcas redondas (1, 2, 2,5 o 5 × 10ⁿ).
  Lectura: línea vertical #8A9BA8, punto de 8 px con anillo blanco y recuadro blanco con el intervalo
  y el valor en tinta; con el ratón o las flechas.
- Escenarios: cada cifra con su Δ ± IC debajo, en 11 px gris; en tinta y seminegrita si la
  diferencia es clara. Filas de alto automático para que «Diferencias claras» no se corte.
- Salir de Construir aplica el inspector o, si hay un error, se queda y lo muestra. Al abrir o
  cerrar paneles el centro de la vista sigue en el mismo punto de la planta.
- Ejecutar usa un worker; la interfaz recibe instantáneas como mucho cada 200 ms. En pausa la
  planta y los resultados muestran ese instante y el botón principal dice Continuar. Edición bloqueada durante ejecución/E/S y errores en la franja de mensajes.

## Personas y fluidos

Los grupos Personas y Fluidos aparecen plegados en la biblioteca. Cada objeto reutiliza los campos de su tipo y añade una ayuda breve en el inspector. El tanque indica litros y capacidad, la válvula usa una casilla de cierre y la senda indica personas. En 3D, las franjas verdes delimitan la senda, el nivel azul representa el volumen almacenado y el volante de la válvula cambia de verde a rojo al cerrarla. La ficha también describe el cierre con texto.

## Búsqueda de equipos

La biblioteca filtra por grupo, nombre y alias. El inventario conserva los identificadores visibles y muestra el tipo especializado en la ayuda de cada fila. Ambas búsquedas combinan palabras e ignoran tildes. Escape limpia el texto antes de cerrar el panel. Enter en la biblioteca requiere texto y un resultado para evitar altas accidentales.

## Primera simulación

Una franja en el color de acento claro separa el menú de la barra de acciones. Presenta un paso, una explicación breve, una acción principal y Cerrar. El modelo sigue visible y editable. La franja desaparece en pantalla completa. La ayuda de cada indicador está en su título. Los títulos de nivel ordenan la lista de plantillas sin añadir submenús.
