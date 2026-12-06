# Incremento 43: reglas de envío completas y jalar piezas

*5 de diciembre de 2026. Parte del nivel 1 del programa
(`2026-12-05-flexsim-capabilities-program-design.md`). Lo implementa Codex; ver
`docs/superpowers/plans/2026-12-05-coordinacion-codex.md`.*

## Intención

En FlexSim casi todo modelo usa «enviar al primero disponible», «al azar entre los disponibles» o un
número de puerto calculado, y muchos usan que la máquina siguiente **jale** la pieza que quiere en
lugar de recibir la que le empujan. Hoy tenemos destino fijo, por turnos, cola más corta, por pesos,
según tipo y según atributo. Faltan esas reglas y jalar.

Prueba de aceptación del programa: con «primero disponible» ninguna pieza espera si hay un destino
libre; con jalar, el destino elige por prioridad.

## Lo que ya existe y se reutiliza

- `RoutingRule` y `RoutingState` (`Engine/Flow/RoutingState.cs`): `Preselect` fija la elección de las
  reglas que dependen de la pieza; `Select` elige entre los destinos que aceptan; `Commit` avanza los
  turnos.
- Las rutas con expresión se deciden **al primer intento de salida** y la decisión queda fija aunque
  la pieza espere bloqueada (`TriggerRuntime.Prepare` y su diccionario `_prepared`).
- «Por pesos» ya es «por porcentaje»: un peso de 25 entre pesos que suman 100 es el 25 %. No se añade
  otra regla.

## Reglas nuevas

Se añaden al final de `RoutingRule`, en este orden, para no mover los literales que ya existen.

| Regla (código) | En la interfaz | JSON | Qué hace |
|---|---|---|---|
| `FirstAvailable` | «Primer destino libre» | `firstAvailable` | Recorre las conexiones en su orden y envía a la primera que acepta la pieza ahora. Si ninguna acepta, la pieza espera y se vuelve a probar cuando se abre lugar. No sortea. |
| `RandomAvailable` | «Al azar entre los libres» | `randomAvailable` | Entre las conexiones que aceptan ahora, sortea una según sus pesos (con los pesos de siempre, 1, es uniforme; peso 0 = nunca). Sortea un número solo si hay dos o más candidatas. Si ninguna acepta, espera. |
| `ByExpression` | «Según expresión» | `byExpression` | Una expresión da el **número de conexión** (1 a N, en el orden de la lista). Se evalúa al primer intento de salida y la elección queda fija mientras la pieza espera, como las condiciones con expresión. |

Detalles:

- `RandomAvailable` usa el mismo generador de rutas del nodo (`StreamPurpose.Routing`). Las reglas que
  ya existen no cambian su consumo de números: los proyectos guardados dan las mismas cifras.
- `ByExpression`: la expresión vive en `RoutingDefinition.Expression` (`ExpressionDefinition?`). Si
  da un valor que no es entero o está fuera de 1..N, la corrida se detiene con
  «La expresión de envío de '{nodo}' dio {valor}; debe ser un número de conexión entero entre 1 y {N}.»
- La validación del modelo exige la expresión con `ByExpression` y la rechaza con otras reglas; con
  `RandomAvailable` exige peso total positivo, igual que «Por pesos».
- `ShortestQueue` y `RoundRobin` ya saltan los destinos llenos (son las variantes «si está
  disponible» de FlexSim); no cambian.

### Lo que pasa a otros incrementos

- **Por hora del día** necesita la fecha y hora de inicio y las funciones de hora del incremento 46
  (calendario). Allí se escribirá con «Según expresión», por ejemplo `si(hora() < 14; 1; 2)`.
- **Por tabla** necesita las tablas globales del incremento 51; también será «Según expresión» con
  una función que lea la tabla.

## Jalar piezas

Un elemento que jala **elige qué pieza entra** cuando se le abre un lugar, en vez de tomar la primera
que le empujen.

- Pueden jalar las colas, las máquinas y los almacenes. Los demás elementos no (validación).
- `PullDefinition(PullRule Rule)` con `Requirement` y `Value` opcionales (`ExpressionDefinition?`), en
  una propiedad `Pull` de `FlowNodeDefinition` (null = no jala, como hoy).

| Regla (código) | En la interfaz | JSON | Cuál gana |
|---|---|---|---|
| `InputOrder` | «En orden de las entradas» | `inputOrder` | La primera entrada, en el orden de los elementos de la planta, que tiene una pieza esperando. |
| `LongestWaiting` | «La que más esperó» | `longestWaiting` | La entrada que lleva más tiempo bloqueada esperando este lugar. |
| `HighestPriority` | «La más urgente» | `highestPriority` | La pieza con menor número de prioridad (la misma regla que las colas por prioridad). |
| `ByExpression` | «Mayor valor de una expresión» | `byExpression` | La pieza con el mayor valor de `Value` (se evalúa con `pieza.*` de cada candidata). |

- Empates: gana la entrada que va antes en el orden de los elementos de la planta.
- **Requisito** («Solo jalar si»): si hay `Requirement`, el elemento no acepta piezas para las que la
  expresión vale 0. Para quien envía, el destino está lleno para esa pieza: «Destino fijo» espera,
  «Primer destino libre» busca otro.
- **Cuándo se elige.** Solo cuando se abre un lugar y hay piezas esperando. Si el elemento tiene lugar
  y llega una pieza que cumple, entra enseguida: es la única candidata (así lo hace FlexSim).
- **Candidatas.** Las entradas bloqueadas cuya pieza de adelante iría a este elemento según su propia
  regla de envío, que este elemento acepta y que pueden salir ahora. Si la ganadora no puede salir
  (un bloque de lógica cuya condición no se cumple), se prueba la siguiente.
- Con transportador, la pieza ganadora pide su vehículo como siempre y su lugar queda reservado.
- Un modelo sin `Pull` sigue exactamente el camino de hoy (mismos resultados, L1 sin pérdida).

## Archivo

Versión siguiente del formato (12 si nadie la usó al integrar; ver la regla de renumerar en la
coordinación):

- `routing.rule` admite `firstAvailable`, `randomAvailable` y `byExpression`.
- `routing.expression`: texto de la expresión, solo con `byExpression`.
- `nodes[i].pull`: `{ "rule": "inputOrder" | "longestWaiting" | "highestPriority" | "byExpression",
  "requirement": "…"?, "value": "…"? }`; `value` solo con `byExpression`, donde es obligatorio.
- El escritor usa la versión 12 solo si aparece algo de esto. Antes de la 12, el lector rechaza estos
  campos con «Las reglas de envío nuevas y jalar piezas requieren la versión 12.» y la ruta JSON del
  campo.

## Interfaz

- El desplegable de regla del inspector suma las tres reglas. La lista de conexiones muestra su número
  («1», «2», …) para «Según expresión». Con esa regla aparece «Número de conexión» (expresión).
- Sección «Jalar piezas» en el inspector de colas, máquinas y almacenes: casilla «Este elemento elige
  qué pieza entra», regla, «Solo jalar si» (opcional) y «Valor» (solo con «Mayor valor de una
  expresión»). Los errores dicen qué falta y cómo corregirlo.
- El plano no cambia; el elemento que jala muestra en su ficha «Jala: la más urgente» (o su regla).

## Pruebas de aceptación

1. **Primer destino libre**: con llegadas cada 1 s y dos máquinas de 0,5 s y 1 s, la primera recibe
   todas las piezas (con «Por turnos» recibiría la mitad).
2. **Ninguna pieza espera con un destino libre**: llegadas exponenciales y tres máquinas tras una cola
   con «Primer destino libre»; recorriendo la corrida evento por evento, nunca hay piezas en la cola
   mientras alguna máquina está libre.
3. **Al azar entre los libres**: con dos salidas siempre libres y pesos 1 y 3, la segunda recibe el
   75 % ± 3 % de 4000 piezas; con la misma semilla, las mismas cuentas; nunca elige un destino lleno si
   hay otro libre.
4. **Según expresión**: `pieza.tipo` envía el tipo 1 a la conexión 1 y el tipo 2 a la 2; un valor 3
   con dos conexiones detiene la corrida con el mensaje de arriba.
5. **Jalar por prioridad**: dos colas llenas (tipo 1 con prioridad 5 y tipo 2 con prioridad 1) antes de
   una máquina que jala «La más urgente»: sale primero todo el tipo 2.
6. **Requisito**: una máquina que solo jala `pieza.tipo = 2` nunca recibe el tipo 1.
7. **La que más esperó** y **En orden de las entradas**: orden de entrada verificado con tiempos fijos.
8. Ida y vuelta del archivo para cada regla y para jalar; rechazo antes de la versión 12; un proyecto
   sin nada nuevo se sigue escribiendo con la versión 11.
9. L1 dentro de −3 % frente a `programa-flexsim`.

## Documentos

`docs/NETWORK.md` (semántica de reglas y jalar), `docs/EDITOR.md` (cómo se usa), `docs/PERSISTENCE.md`
(versión 12), `docs/DEVELOPMENT.md` (entrada del incremento 43) y `docs/ROADMAP.md`.
