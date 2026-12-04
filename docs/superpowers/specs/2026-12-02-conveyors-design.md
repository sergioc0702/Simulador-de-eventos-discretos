# Cintas transportadoras (Nivel 2, segunda pieza)

## Objetivo

Hoy una pieza pasa de un elemento al siguiente en el mismo instante. Una cinta hace que moverla
tarde (largo ÷ velocidad) y que el tramo tenga capacidad: si la pieza del frente no puede salir, las
de detrás se juntan y, cuando la cinta se llena, bloquea lo que viene antes.

## Enfoques considerados

- **Cintas (elegido por el usuario).** Elemento nuevo con largo escrito a mano. Autocontenido y
  encaja con el bloqueo que ya existe.
- **Transportadores (vehículos).** Grupo de vehículos parecido a los operarios que viaja entre
  nodos. Queda para la pieza siguiente; necesita distancias entre nodos y lógica de asignación.
- **Distancia medida en el dibujo.** Descartado por ahora: el motor no conoce posiciones y mover un
  elemento cambiaría los resultados.

## Modelo

- `ConveyorNodeDefinition(Id, ConveyorDefinition(Length, Speed, Spacing), Routing)`, tipo
  `FlowNodeKind.Conveyor`. Recibe y envía piezas como una cola (rutas iguales).
- `Length` (m) y `Speed` (m/s) finitos y > 0; `Spacing` (m, distancia mínima entre piezas) finito,
  > 0 y ≤ `Length`. Por defecto en el editor: 10 m, 1 m/s, 1 m.
- Capacidad = ⌊Length / Spacing⌋ + 1 (piezas en 0, s, 2s, …, L); a lo sumo 100 000.

## Comportamiento (cinta con acumulación)

Todas las piezas avanzan a la misma velocidad o están paradas; nunca quedan a menos de `Spacing`
de la de delante. La posición de cada pieza es min(v·(t − entrada), posición de la de delante − s);
la del frente, además, no pasa de L ni de L − s + v·(t − última salida).

- Una pieza llega al final en max(entrada + L/v, última salida + s/v). Allí queda lista para
  salir; si el destino no la acepta, la cinta queda bloqueada y las demás se juntan detrás.
- Entra una pieza nueva cuando la última ya avanzó `Spacing`: en
  max(entrada de la última + s/v, última salida + ((m + 1)·s − L)/v), siendo m las piezas sobre la
  cinta, y solo si m·s ≤ L (si no, hasta que salga alguna). La cinta programa ese instante para
  avisar a quien le envía.
- Orden FIFO estricto. El tiempo en la cinta cuenta como permanencia pero no como espera (la espera
  sigue siendo la de las colas).
- Estadísticas como las de una cola: contenido, contenido medio y máximo, tiempo vacía, llena y
  bloqueada; transferidas. Sin utilización.

## Formato de proyecto (v4, aún sin publicar)

`{"id": "cinta", "kind": "conveyor", "conveyor": {"length": 10, "speed": 1, "spacing": 1},
"routing": …}`. Las versiones 1–3 lo rechazan.

## Editor

Paleta: «Cinta». Inspector: largo (m), velocidad (m/s), espacio entre piezas (m), y una línea
calculada «Recorrido 10 s · caben 11 piezas». La planta la dibuja con su propio color y el estado
«n de N» y «Recorrido 10 s». Resultados: como una cola, con estado «Bloqueada», «Llena»,
«Moviendo» o «Vacía».

## Fuera de alcance

Cintas sin acumulación (todo se para), velocidad variable o aleatoria, largo de cada pieza según su
tipo, curvas y largo tomado del dibujo, transportadores.

## Decisiones mías (corregibles)

- La cinta es un elemento de la red (se conecta entrada → cinta → salida), no una propiedad de la
  flecha: así reutiliza rutas, bloqueo y estadísticas.
- Siempre con acumulación, que es lo habitual en líneas con bandas.
- Unidades fijas en metros y segundos.
