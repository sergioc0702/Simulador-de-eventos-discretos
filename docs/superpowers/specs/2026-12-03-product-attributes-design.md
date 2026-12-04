# Atributos de producto

## Objetivo

Punto 7 del orden acordado (en la hoja de ruta, lo pendiente del punto 4): que los productos tengan
nombre, color y prioridad por tipo, que lleven atributos numéricos (peso, largo, lote) y que la planta
tome decisiones según esas características: a dónde va cada pieza y cuánto tarda. El usuario pidió
hacer los puntos en cadena, con mis decisiones marcadas como corregibles.

## Enfoques considerados

- **Catálogo de tipos en el proyecto y atributos numéricos fijados en la entrada (elegido).** Una
  lista «Tipos de producto» (número, nombre, color, prioridad) y, en cada entrada, atributos con su
  distribución. Las decisiones usan condiciones simples («peso > 10») y un tiempo que se multiplica por
  un atributo. Cubre los casos más comunes de las «labels» de FlexSim sin escribir código.
- Atributos que cambian en el camino (una máquina que fija o suma): más general, pero pide disparadores
  por elemento; queda para la lógica visual con bloques (punto 9), que es donde encaja.
- Expresiones libres (`peso * 2 + largo`): potentes pero fáciles de romper y difíciles de explicar en
  el editor; mismo destino que lo anterior.

## Comportamiento

### Tipos de producto

- En la pestaña Proyecto, una línea por tipo: `1 Tornillo rojo`, `2 Tuerca #1F6FB2 prioridad 1`.
  Número ≥ 1 sin repetir, nombre (hasta 40 caracteres, sin repetir), color opcional (un nombre de la
  paleta —rojo, naranja, amarillo, verde, turquesa, azul, morado, gris— o `#RRGGBB`) y prioridad
  opcional.
- El nombre aparece en la tabla de tipos de los resultados («1 · Tornillo») y en los avisos.
- El color pinta las piezas de ese tipo en las colas, las cintas y los vehículos. Sin color, se dibujan
  como hasta ahora.
- La prioridad del tipo reemplaza la de la entrada para las piezas de ese tipo, y también para las que
  salen de ensamblar o separar con ese tipo. Sin prioridad, sigue la de la entrada.

### Atributos

- En la entrada, «Atributos»: nombre (letras, números y `_`, empezando por una letra, hasta 40),
  tipo opcional (solo las piezas de ese tipo) y una distribución. Cada pieza saca su valor al crearse,
  de un generador propio de la entrada; los atributos no cambian después. Un atributo que una pieza no
  recibió vale 0.
- Las piezas que salen de separar conservan los atributos de la original; el producto de ensamblar
  toma los de su pieza más antigua, de la que ya hereda la hora de creación y la prioridad.
- Hasta 32 atributos distintos en la planta.

### Decisiones

- Regla de salida **«Según atributo»**: cada conexión lleva una condición `atributo operador valor`
  (`<`, `<=`, `>`, `>=`, `=`, `!=`; también `≤`, `≥`, `≠`). Se elige la primera conexión, en orden,
  cuya condición se cumple; una conexión sin condición es «en otro caso». Si ninguna sirve, la corrida
  se detiene con un mensaje claro, como con «Según tipo». La elección se fija al entrar la pieza.
- **Tiempo × atributo** en la máquina: el tiempo sorteado (o el de su tipo) se multiplica por el
  atributo de la pieza (en lotes, el de la primera; en ensamblajes, el de la pieza más antigua, la misma
  de la que el producto hereda). Los atributos usan las mismas distribuciones que los tiempos, que no
  dan valores negativos, así que el tiempo nunca queda negativo.
- Un atributo usado en una condición o en una máquina debe fijarse en alguna entrada: así una falta de
  ortografía no pasa inadvertida.

## Datos

- Model: `NetworkDefinition.Types` (`EntityTypeDefinition(Type, Name)` con `Color` y `Priority`),
  `SourceDefinition.Attributes` (`AttributeAssignment(Name, Value)` con `Type`), `RoutingRule.ByAttribute`
  y `RouteDefinition.Condition` (`AttributeCondition(Attribute, Comparison, Value)`),
  `ProcessorDefinition.TimeAttribute`.
- Engine: `FlowEntity.Attributes` (arreglo compartido e inmutable; null si la planta no usa atributos),
  prioridad por tipo al crear, y en `PlantMotion` los tipos de lo que se dibuja (primeras piezas de cada
  cola, piezas de cintas y carga de los vehículos, en `Cargo`).
- Persistencia v4: `types` en la raíz, `source.attributes`, `routing.rule: "byAttribute"`,
  `route.condition`, `processor.timeAttribute`.

## Fuera de alcance

Atributos que cambian en el camino, atributos de texto, expresiones, estadísticas por atributo en los
resultados, colorear por atributo, leyenda de colores en la planta.

## Decisiones mías (corregibles)

- Nombres, colores y prioridades por tipo viven en el proyecto, no en cada entrada.
- La prioridad del tipo, si la tiene, manda sobre la de la entrada.
- Atributos solo numéricos, fijados al crear la pieza, sin cambios después; los que faltan valen 0.
- Separar conserva los atributos; ensamblar toma los de la pieza más antigua.
- Condiciones en orden, la primera que se cumple; una conexión sin condición es «en otro caso».
- Un atributo usado debe fijarse en alguna entrada.
