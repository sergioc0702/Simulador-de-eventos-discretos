# Interfaz por modos y planta en metros

## Objetivo

La planta deja de ser un esquema en una ventanita y pasa a ser el plano de la fábrica, en metros,
ocupando casi toda la ventana. Es la base para los transportadores, que usarán estas distancias.

## Enfoques considerados

Se prototiparon tres distribuciones (.impeccable/mocks/decision/): tres modos (elegida), barra de
iconos con franja de indicadores y planta a pantalla completa con paneles flotantes. El usuario
eligió **tres modos**: cada etapa del trabajo tiene su pantalla y la planta nunca comparte espacio
con las tablas.

## Pantalla

- **Barra superior (56 px):** nombre del proyecto y estado de guardado; selector de modo
  Construir · Ejecutar · Analizar en el centro; Abrir, Guardar y Ejecutar a la derecha. Ejecutar
  cambia al modo Ejecutar.
- **Construir:** a la izquierda (200 px) la lista de elementos para agregar y la lista «En la
  planta» para seleccionar por nombre; al centro la planta; a la derecha (300 px) el inspector, que
  incluye la posición X/Y en metros. Las herramientas de edición (seleccionar, conectar, eliminar,
  deshacer, copiar…) y la pestaña Proyecto se conservan.
- **Ejecutar:** la planta a todo lo ancho con el estado de cada elemento, Ejecutar/Detener y una
  franja con salidas, en sistema, espera y permanencia. Sin animación por ahora (como hoy, el estado
  final de la corrida).
- **Analizar:** los resultados a pantalla completa: indicadores, y pestañas Elementos, Tipos y
  Réplicas.
- **Barra de estado (28 px):** coordenadas del cursor en metros, cuadrícula de 1 m y «Ajustar a la
  cuadrícula».

## Planta en metros

- Reglas arriba y a la izquierda con marcas por metro y número cada 5 m; cuadrícula fina cada metro
  y marcada cada 5 m; barra de escala con el zoom. La rueda sigue haciendo zoom.
- Cada elemento se dibuja a su tamaño real (huella en metros, en horizontal): entrada 2 × 2,
  cola 3 × 1,5, máquina 2,5 × 2, salida 2 × 2, operarios 3,5 × 1,5 y cinta su largo × 1. Nombre
  encima, tipo y dato clave debajo, símbolo del tipo dentro; la cinta muestra sus rodillos.
- **Cotas:** al seleccionar un elemento se muestran su largo y el hueco libre en metros hasta cada
  elemento conectado.
- Al mover, la posición se ajusta a 0,5 m si «Ajustar a la cuadrícula» está activo.

## Datos

- Las posiciones del proyecto pasan a ser el **centro del elemento en metros** (formato v4, aún sin
  publicar). Los archivos v2–v3, guardados en píxeles con la esquina superior izquierda de la caja
  de 152 × 84, se convierten al abrir: centro = (x + 76, y + 42) / 20 (1 m = 20 px de antes).
- El motor no cambia en este incremento; las distancias las usará el de transportadores.

## Fuera de alcance

Animación durante la corrida, rotar elementos, tamaños editables, capas y fondos (planos
importados), gráficas.

## Decisiones mías (corregibles)

- Escala de conversión 1 m = 20 px antiguos: deja la línea de referencia con 10 m entre elementos.
- La cota muestra el hueco libre entre huellas (lo que se ajusta al acomodar la planta); los
  transportadores medirán de centro a centro.
- Ajuste a la cuadrícula de 0,5 m, activado por defecto.
