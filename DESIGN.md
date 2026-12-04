# Diseño del editor de planta

## Dirección y contexto

Modo Operate. Desde el incremento 18 la ventana se organiza por **modos**: Construir, Ejecutar y
Analizar, elegidos en un selector segmentado en el centro de la barra superior. Cada etapa del
trabajo tiene su pantalla y la planta nunca comparte espacio con las tablas. Se prototiparon tres
distribuciones (.impeccable/mocks/decision/: modos, barra de iconos con franja de indicadores y
planta a pantalla completa con paneles flotantes); se eligió la de modos.

La planta es el plano de la fábrica, en metros, dibujado sobre papel técnico: cuadrícula y reglas
solo en el plano, superficies neutras alrededor y controles nativos de Windows. Se conserva la
disciplina de alineación, identidad visible y redundancia forma/texto de la exploración original.

## Sistema

- Segoe UI: 11 para barra de estado, reglas y estados; 12–13 para listas y controles; 16 para el
  nombre del proyecto; 18 para títulos de pantalla; 20 seminegrita y cifras tabulares para indicadores.
- Texto principal #172B3A; secundario #526575; superficies #FFFFFF / #F3F6F8; plano #F8FAFC;
  bordes #D9E2E8. Selección y cotas #176B91; acción principal #126A58; error #A32932.
- Cuadrícula fina #E4EBF0 y marcada #CBD7DF; reglas blancas de 22 px con marcas #8FA3B1 / #526575.
- Colores de rol (franja superior del elemento y símbolo): entrada #126A58, cola #735B19,
  máquina #176B91, salida #654E87, operarios #9A4A2F, cinta #56606B, transportadores #8C3B6E,
  punto de paso #5B6F7E, almacén #4D6B2E. Los bloques de lógica comparten el índigo #4A55A2 (el
  símbolo los distingue: etiqueta, reloj de arena, flecha que entra o sale de una ficha, barra de
  sincronía) y el recurso es carmesí #A33B4C. El estado siempre lleva texto.
- Almacén: rejilla de bahías × niveles con trazos #B7C2CA; pieza lista #735B19 y pieza aún en su
  estancia mínima #C9B88A.
- Máquina fuera de turno o entrada fuera de horario: caja #E6EBEF durante la corrida y «fuera de
  turno» / «fuera de horario» en el estado; la entrada con piezas de su tabla dice «N esperando». Con varios
  puestos, una barra de progreso por puesto (hasta cuatro, de 2,5 px, apiladas) y el contenido «N de M».
- Barra superior 56 px; lista izquierda 200 px; inspector 300 px; barra de estado 28 px.
- Selector de modo: pista #EEF2F5 con el modo activo como pestaña blanca en seminegrita.
- Lista de elementos sin cajas: símbolo del tipo (el mismo que en la planta) y nombre.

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
- Cotas del elemento seleccionado en Construir: su largo en una pastilla azul y el hueco libre
  hasta cada elemento conectado. Barra de escala con el zoom abajo a la derecha.
- Por debajo de 6 px/m se omiten los textos; los elementos pequeños siguen siendo seleccionables.

## La vista 3D

- «Ver en 3D» / «Ver en 2D» en la barra de la planta, junto a «Ajustar vista», en Construir y en
  Ejecutar. El texto de ayuda de la barra cambia a «Arrastrar: girar · Botón derecho: mover · Rueda: zoom».
- Fondo #E8EDF1; suelo #F8FAFC con líneas cada metro (#E1E8ED, 4 cm) y cada 5 m (#C5D1DA, 8 cm), 10 m
  más allá de la planta. Luz ambiente gris y dos luces direccionales, sin sombras.
- Cuerpos altos (entrada 1 m, salida 0,6 m, máquina 1,2 m) en #F1F4F6 con una franja de 10 cm de su color
  de rol arriba. Cola: plataforma de 0,15 m en su color de rol aclarado al 55 %, como las bases de
  operarios y transportadores pintadas en el suelo. Bloques de lógica y recurso: fichas de 0,1 m en su
  color con una tarjeta blanca y su símbolo encima. Puntos de paso: placa de 0,5 m en #5B6F7E; pasillos,
  bandas #DDE4E9 de 1 m.
- Cinta: banda #5B6670 a 0,8 m sobre patas #8A96A0 en pares, a 2 m como mucho. Almacén: montantes en
  el color del almacén (#4D6B2E) en cada lado de cada bahía y estantes #C9D2D9 cada metro.
- Piezas: cubos de 0,4 m (0,34 m en los carros) del color de su tipo o #735B19; en el almacén, #C9B88A
  mientras cumplen la estancia mínima. Colas hasta 32 a 0,45 m entre centros (18 por capa); bloques
  hasta 12 (9 por capa); máquina hasta 4 encima; carros hasta 3.
- Baliza de 0,3 × 0,35 m en la esquina trasera derecha de la máquina, con brillo propio: verde #2E8540
  trabajando, ámbar #B7791F preparando, naranja #C05621 bloqueada o esperando transporte, rojo #A32932
  en avería, gris #8FA3B1 libre, gris claro #CBD7DF fuera de turno.
- Carros de 1,2 × 0,8 × 0,45 m en #8C3B6E; operarios de 1,7 m en #9A4A2F con casco blanco. Ambos
  miran hacia donde se movieron por última vez.
- Modelos del Factory Kit de Kenney (CC0), con su paleta propia (azul violáceo con detalles naranjas):
  tolva para la entrada, máquina con ventana (de frente al observador) para la máquina, caja de cartón
  para la salida y tramo de cinta con laterales repetido a lo largo. Escalados sin deformar a la huella;
  la baliza y las piezas suben o bajan a su parte de arriba. Colas, almacenes, bloques, grupos, carros
  y operarios siguen con las formas simples de arriba.
- Selección: volumen azul translúcido (#176B91 al 28 %) 10 cm más grande que el elemento, y una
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
  están en la pestaña Proyecto y en la tabla de tipos.
- Condiciones «Según atributo»: una fila por conexión con el destino (86 px, recortado) y su caja.
  El botón Ejecutar de la barra superior lleva a este modo.
- Analizar: indicadores y pestañas a pantalla completa; «Guardar como escenario» y «Exportar…» a la
  derecha del título, desactivados hasta que una corrida termina.
- Series: una sola línea de 2 px en #1F6FB2 (el azul de la paleta de tipos; el acento #176B91 no
  llega al mínimo de croma de una serie), sin leyenda porque el título la nombra. Calentamiento en
  #EEF2F5 con su nombre, rejilla #E5EBF0 de 1 px, eje #BDCDD8, marcas redondas (1, 2, 2,5 o 5 × 10ⁿ).
  Lectura: línea vertical #8A9BA8, punto de 8 px con anillo blanco y recuadro blanco con el intervalo
  y el valor en tinta; con el ratón o las flechas.
- Escenarios: cada cifra con su Δ ± IC debajo, en 11 px gris; en tinta y seminegrita si la
  diferencia es clara. Filas de alto automático para que «Diferencias claras» no se corte.
- Salir de Construir aplica el inspector o, si hay un error, se queda y lo muestra. Al abrir o
  cerrar paneles el centro de la vista sigue en el mismo punto de la planta.
- Ejecutar usa un worker; la interfaz recibe instantáneas como mucho cada 200 ms. En pausa la
  planta y los resultados muestran ese instante y el botón principal dice Continuar. Edición bloqueada durante ejecución/E/S y errores en la franja de mensajes.

## Límites de esta entrega

Sin animación durante la corrida (se muestra el estado final), sin rotar elementos ni tamaños
editables, sin planos de fondo ni gráficas. Los transportadores usarán estas distancias.
