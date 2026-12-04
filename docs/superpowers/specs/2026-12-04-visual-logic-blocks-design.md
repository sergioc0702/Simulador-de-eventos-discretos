# Lógica visual con bloques

## Objetivo

Punto 9 del orden acordado (punto 8 de la hoja de ruta): decisiones, esperas, atributos, recursos y
sincronización sin escribir código, dibujando bloques unidos con las mismas flechas que la planta.
Hoy la lógica está repartida en los ajustes de cada elemento (reglas de reparto, atributos de la
entrada); no se puede cambiar un atributo en el camino, limitar cuántas piezas hay en un tramo ni
esperar a que pase algo. El usuario pidió hacer los puntos en cadena, con mis decisiones marcadas como
corregibles.

## Enfoques considerados

- **Bloques en la misma red (elegido).** Como los módulos de proceso clásicos de la simulación de
  eventos (Asignar, Esperar, Tomar y Soltar recurso, Sincronizar): las piezas pasan por ellos igual
  que por una cola, se dibujan en el plano como fichas pequeñas y se conectan con flechas. Reutiliza
  motor, editor, archivo, resultados, series y animación; la lógica queda a la vista junto a lo que
  controla.
- Lienzo de lógica aparte con fichas que no son piezas (al estilo de un diagrama de proceso): más
  potente (lógica sin piezas, eventos, temporizadores), pero es otro motor, otro editor y otra forma
  de enlazarse con la planta. Queda para después si los bloques no alcanzan.
- Reglas por elemento en el inspector («al entrar», «al salir»): no es visual y esconde la lógica.

## Comportamiento

Grupo «Lógica» de la paleta:

- **Asignar**: al pasar, cada fila fija (`=`) o suma (`+=`) a un atributo un valor sorteado de una
  distribución, opcionalmente solo para un tipo; además puede cambiar el tipo. Tiempo 0: retiene la
  pieza solo mientras lo de adelante está lleno. Sin filas sirve para decidir con su regla de reparto.
  Lo que fija un Asignar cuenta como atributo dado (condiciones y máquinas pueden usarlo). Cambiar el
  tipo es como separar con tipo nuevo: la pieza se consume y aparece una del tipo nuevo, con su tiempo
  en el sistema, sus atributos y sus recursos.
- **Esperar**: una fila que deja salir solo si se cumple su condición: «hasta que un elemento tenga
  menos de N piezas» (limitar lo que entra a un tramo) o «hasta juntar N» (salen de a N). Capacidad
  opcional; el tiempo ahí cuenta como espera en cola.
- **Recurso**: N unidades (palés, tarjetas, utillajes). No recibe ni envía piezas; se dibuja como
  los grupos.
- **Tomar recurso**: las piezas esperan en fila hasta que haya unidades libres (1 a N por pieza) y
  se las llevan. Varios Tomar del mismo recurso se atienden en el orden en que se quedaron esperando.
  No envía con transportadores (una cola después lo resuelve). Capacidad opcional.
- **Soltar recurso**: al pasar, la pieza devuelve todas las unidades que lleva de ese recurso.
  Tiempo 0.
- Una pieza que llega a una salida devuelve lo que lleve. Al ensamblar o separar, las piezas
  consumidas devuelven lo suyo y las nuevas empiezan sin recursos (al separar sin tipo nuevo la
  original conserva los suyos).
- **Sincronizar**: espera una pieza de cada conexión de entrada y las deja salir juntas; cada una
  sigue por la regla del bloque. Opcional: emparejar por un atributo (salen juntas las de igual valor,
  p. ej. «orden»). Necesita al menos dos entradas.
- **Decidir**: cualquier bloque reparte con las reglas que ya existen (según tipo, según atributo,
  probabilidad, por turno…).

En el plano los bloques son fichas de 1,5 × 1,5 m con un símbolo y no ocupan lugar físico; están donde
se dibujan (un viaje en vehículo desde un bloque empieza ahí). En Ejecutar muestran las piezas que
esperan y su estado. En los resultados cada bloque tiene su fila (contenido, contenido medio, salidas);
el recurso da su utilización (unidades en uso entre N). Las series incluyen el contenido de Esperar,
Tomar y Sincronizar y la utilización de los recursos.

## Datos

- Model: `FlowNodeKind` Assign, Wait, Acquire, Release, Synchronize, Resource; `AssignNodeDefinition`
  (`AttributeChange` con `ChangeOperation` Set/Add, tipo nuevo opcional), `WaitNodeDefinition`
  (`WaitRule` UntilBelow/Batch, elemento, límite, capacidad), `ResourceNodeDefinition`,
  `AcquireNodeDefinition`, `ReleaseNodeDefinition`, `SynchronizeNodeDefinition`. La validación nombra
  el bloque y lo que falta.
- Engine: un estado por bloque; `FlowEntity.Held`; el traslado consulta si el bloque deja salir; los
  elementos vigilados avisan al cambiar su contenido; salir, consumirse o cambiar de tipo devuelve o
  conserva recursos como arriba.
- Persistencia v5: `assign`, `wait`, `acquire`, `release`, `synchronize`, `resource`; un archivo
  v1–v4 que los tenga se rechaza nombrando el campo.

## Fuera de alcance

Lienzo de lógica aparte, fichas sin pieza, señales entre bloques, expresiones entre atributos (solo
fijar o sumar un valor sorteado), tomar operarios o vehículos como recurso, esperar a una hora,
prioridades entre bloques Tomar, emparejar por varios atributos.

## Decisiones mías (corregibles)

- Bloques en la misma red y el mismo plano, no un lienzo aparte.
- Asignar fija o suma un valor sorteado; cambiar el tipo cuenta como en separar.
- Esperar con dos condiciones: menos de N en un elemento, o juntar N.
- Recursos sin lugar ni movimiento; Tomar sin transportadores; se atiende por orden de espera.
- Se devuelven los recursos al salir de la planta o al consumirse la pieza.
- Sincronizar: una de cada entrada, con emparejado opcional por un atributo.
