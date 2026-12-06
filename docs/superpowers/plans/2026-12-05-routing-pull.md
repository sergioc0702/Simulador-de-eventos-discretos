# Reglas de envío completas y jalar piezas: plan de implementación

> **Para agentes:** este plan lo ejecuta Codex en su worktree, siguiendo
> `docs/superpowers/plans/2026-12-05-coordinacion-codex.md`. Pasos con casillas (`- [ ]`); márcalas
> al terminarlas.

**Objetivo:** añadir las reglas «Primer destino libre», «Al azar entre los libres» y «Según
expresión», y que colas, máquinas y almacenes puedan jalar la pieza que eligen.

**Arquitectura:** las reglas nuevas viven en `RoutingState` junto a las de hoy. Jalar es una
propiedad del elemento que recibe: su requisito entra en `Accepts` y su elección se hace en el bucle
de traslados de `NetworkRun` cuando se le abre un lugar. Todo lo nuevo es opcional: un modelo que no
lo usa sigue el mismo camino de hoy.

**Tecnología:** .NET 10, C#, WPF, xUnit. Sin paquetes nuevos.

**Diseño:** `docs/superpowers/specs/2026-12-05-routing-pull-design.md` (léelo antes; este plan
argumenta desde él).

## Restricciones globales

- Rama `codex/inc-43-reglas` desde `programa-flexsim`, en `Simulador tipo FlexSim\Simulador-codex`.
- Verify en verde después de cada tarea: 0 advertencias, 0 errores, todas las pruebas correctas.
- Misma semilla, mismos resultados: las reglas que ya existen no cambian su consumo de números.
- L1 (`scripts/Compare-L1.ps1 -BaseRef programa-flexsim`) con razón pareada de −3 % o mejor.
- Formato: versión siguiente a la más alta de `programa-flexsim` (hoy 12). Constante
  `RoutingVersion`; el escritor la usa solo si hace falta.
- Interfaz, mensajes y documentos en español; código en inglés. Los literales JSON del diseño, tal cual.
- Los valores nuevos de `RoutingRule` van **al final** del enum.

## Puntos a vigilar en la revisión

1. **Proyectos de siempre, mismas cifras.** Un modelo sin reglas nuevas ni `Pull` da el mismo
   `NetworkSnapshot` que en `programa-flexsim` con la misma semilla y se sigue guardando con la
   versión 11. Prueba en la tarea 5 (archivo) y en la tarea 2 (motor).
2. **Editar solo la expresión de envío o de jalar.** `NetworkDefinition.ValidateNodeExpressions`
   hoy sale temprano si el nodo no tiene disparadores, condiciones ni tiempos con expresión. Con un
   error de escritura solo en `Routing.Expression` o en `Pull`, el inspector debe mostrar el error al
   aplicar, no la corrida. Prueba en la tarea 3.
3. **Jalar con transportador.** La ganadora reserva su lugar y pide vehículo; el lugar no se cuenta dos
   veces (`Reserved`). Prueba en la tarea 4.
4. **Ganadora que no puede salir.** Si la mejor candidata es un bloque de lógica cuya condición no se
   cumple, entra la siguiente; el elemento no se queda con el lugar vacío y piezas esperando. Prueba en
   la tarea 4.
5. **Borrar una conexión con «Según expresión».** Los números se corren; un valor fuera de rango da el
   mensaje del diseño, no una excepción sin explicar. Prueba en la tarea 3.

---

### Tarea 1: modelo y validación

**Archivos:**
- Modificar: `src/Simulador.Model/RoutingDefinition.cs`, `src/Simulador.Model/FlowNodeDefinition.cs`,
  `src/Simulador.Model/NetworkDefinition.cs`
- Crear: `src/Simulador.Model/PullDefinition.cs`
- Prueba: `tests/Simulador.Engine.Tests/RoutingRuleValidationTests.cs`

**Interfaces que produce:**
- `RoutingRule`: se añaden `FirstAvailable, RandomAvailable, ByExpression` al final.
- `RoutingDefinition.Expression { get; init; }` de tipo `ExpressionDefinition?`; `With(rule, routes)`
  conserva `Expression` y `TransporterId`.
- `public enum PullRule { InputOrder, LongestWaiting, HighestPriority, ByExpression }`
- `public sealed record PullDefinition(PullRule Rule)` con `ExpressionDefinition? Requirement` y
  `ExpressionDefinition? Value` (`init`).
- `FlowNodeDefinition.Pull { get; init; }` de tipo `PullDefinition?`.

- [x] **Paso 1: pruebas que fallan.** Cada una espera `ArgumentException` (o pasa) al llamar a
  `Validate()`:
  - `ByExpressionNeedsItsExpression`: regla `ByExpression` sin `Expression` → excepción.
  - `ExpressionOnlyWithByExpression`: `Expression` con regla `RoundRobin` → excepción.
  - `RandomAvailableNeedsPositiveWeights`: dos rutas con peso 0 → excepción.
  - `OnlyQueuesMachinesAndStoragesPull`: `Pull` en una salida, una entrada o un bloque Asignar →
    excepción; en cola, máquina y almacén → válido.
  - `PullByExpressionNeedsAValue`: `PullRule.ByExpression` sin `Value` → excepción; `Value` con otra
    regla → excepción.
  - `RoutingAndPullExpressionsAreChecked`: `Expression = new("pieza.peso +")` o un atributo que la
    planta no tiene, en la ruta o en `Pull.Requirement` → excepción con el texto de la expresión.
- [x] **Paso 2:** ejecutar y ver que fallan
  (`dotnet test tests/Simulador.Engine.Tests --filter RoutingRuleValidationTests`).
- [x] **Paso 3: implementar.** Las expresiones se validan con el mismo camino que las condiciones de
  ruta (`ValidateRouteExpressions`), con los contextos «Número de conexión de '{nodo}'», «Solo jalar
  si de '{nodo}'» y «Valor para jalar de '{nodo}'».
- [x] **Paso 4:** las pruebas pasan; Verify en verde.
- [x] **Paso 5:** commit `feat: reglas de envío nuevas y jalar en el modelo`.

### Tarea 2: «Primer destino libre» y «Al azar entre los libres» en el motor

**Archivos:**
- Modificar: `src/Simulador.Engine/Flow/RoutingState.cs`
- Prueba: `tests/Simulador.Engine.Tests/RoutingRuleTests.cs`

**Interfaces:** consume la tarea 1. `RoutingState.Select(FlowEntity)` devuelve el índice elegido o −1,
como hoy; `Preselect` devuelve −1 para estas dos reglas (se eligen al salir).

- [x] **Paso 1: pruebas que fallan.**
  - `FirstAvailableUsesTheFirstFreeDestination`: llegadas constantes cada 1 s, una cola, máquinas
    `M1` (0,5 s) y `M2` (1 s) con «Primer destino libre», `RunUntil(10)`: `M2.ReceivedCount == 0` y
    `M1` recibió todas las piezas creadas. La misma red con `RoundRobin` reparte casi a la mitad
    (diferencia de 1 como mucho), como contraste.
  - `NoPartWaitsWhileADestinationIsFree`: llegadas exponenciales de media 1 s, una cola sin límite y
    tres máquinas exponenciales de media 2,5 s con «Primer destino libre». Con `Step()` hasta
    t = 2000: después de cada evento, si la cola tiene contenido > 0, las tres máquinas están ocupadas.
  - `RandomAvailableFollowsTheWeights`: dos salidas con pesos 1 y 3, 4000 piezas: la segunda recibe
    entre 0,72 y 0,78 del total; dos corridas con semilla 7 dan las mismas cuentas.
  - `RandomAvailableSkipsFullDestinations`: `M1` de 100 s y `M2` de 0,1 s, llegadas cada 1 s:
    mientras `M1` trabaja, todas van a `M2`.
  - `ExistingRulesKeepTheirResults`: la línea de `tests/Shared/ProductionLineFixture.cs` con
    semilla 42 da el mismo `CompletedCount` y la misma `MeanTimeInSystem` que hoy (copiar las cifras
    de una corrida en `programa-flexsim` antes de cambiar el motor).
- [x] **Paso 2:** ejecutar y ver que fallan.
- [x] **Paso 3: implementar en `Select`.** `FirstAvailable`: primer índice que `Accepts`.
  `RandomAvailable`: suma de pesos de los que aceptan; si hay uno, ese sin sortear; si hay dos o más,
  un `NextDouble()` del generador de rutas y el acumulado; si ninguno, −1. Las otras reglas no tocan
  el generador.
- [x] **Paso 4:** las pruebas pasan; Verify en verde.
- [x] **Paso 5:** commit `feat: primer destino libre y al azar entre los libres`.

### Tarea 3: «Según expresión»

**Archivos:**
- Modificar: `src/Simulador.Engine/Flow/RoutingState.cs`, `src/Simulador.Engine/NetworkRun.cs`
  (donde se calcula `hasExpressions`), `src/Simulador.Model/NetworkDefinition.cs`
  (`ValidateNodeExpressions`)
- Prueba: `tests/Simulador.Engine.Tests/RoutingRuleTests.cs`, `tests/Simulador.Engine.Tests/RoutingRuleValidationTests.cs`

**Interfaces:** consume la tarea 1. La expresión se compila con `node.Expressions` y se evalúa en
`Preselect`, que con expresiones ya se llama desde `TriggerRuntime.Prepare` al primer intento de
salida; devuelve `valor − 1`.

- [x] **Paso 1: pruebas que fallan.**
  - `ByExpressionSendsEachTypeToItsConnection`: entrada con tipos 1 y 2 (pesos iguales), expresión
    `pieza.tipo`, dos salidas: cada salida recibe solo su tipo.
  - `ByExpressionKeepsTheChoiceWhileBlocked`: expresión `si(tiempo < 5; 1; 2)`, destino 1 lleno hasta
    t = 8: la pieza que intentó salir en t = 3 entra en el destino 1 en t = 8.
  - `ByExpressionOutOfRangeStopsTheRun`: expresión `3` con dos conexiones: `IsFaulted` y el mensaje
    contiene «debe ser un número de conexión entero entre 1 y 2». Lo mismo con `1,5`.
  - `EditingOnlyTheRoutingExpressionIsValidated` (en validación): `ValidateNodeExpressions` con un nodo
    cuyo único texto es `Routing.Expression = new("pieza.")` lanza `ArgumentException`; igual con
    `Pull.Requirement`.
- [x] **Paso 2:** ejecutar y ver que fallan.
- [x] **Paso 3: implementar.** `hasExpressions` también es verdadero con `Routing.Expression`; la
  salida temprana de `ValidateNodeExpressions` considera `Routing.Expression` y las expresiones de
  `Pull`. El mensaje fuera de rango es el del diseño.
- [x] **Paso 4:** las pruebas pasan; Verify en verde.
- [x] **Paso 5:** commit `feat: envío según expresión`.

### Tarea 4: jalar piezas

**Archivos:**
- Modificar: `src/Simulador.Engine/Flow/NodeState.cs`, `src/Simulador.Engine/NetworkRun.cs`
- Crear (si ayuda a separar): `src/Simulador.Engine/Flow/PullState.cs`
- Prueba: `tests/Simulador.Engine.Tests/PullTests.cs`

**Interfaces:** consume la tarea 1. Comportamiento exacto en la sección «Jalar piezas» del diseño.

- [x] **Paso 1: pruebas que fallan.**
  - `HighestPriorityPullsTheUrgentPartsFirst`: `Q1` con 5 piezas tipo 1 (prioridad 5) y `Q2` con 5
    piezas tipo 2 (prioridad 1), ambas creadas en t = 0 y enviadas a `M` (1 s, jala «La más
    urgente»). La primera pieza entra sin elegir porque `M` está libre; después `M` elige. En t = 6,5
    terminaron 6 piezas: 5 del tipo 2 y 1 del tipo 1 (`Types` del snapshot), sea cual sea la primera.
    Sin `Pull`, el reparto alterna y no da 5 y 1 (contraste).
  - `InputOrderPullsFromTheFirstInput`: igual con «En orden de las entradas» y `Q1` antes que `Q2` en
    la lista de nodos: en t = 6,5, 5 del tipo 1 y 1 del tipo 2.
  - `LongestWaitingPullsTheOldestBlockedInput`: dos máquinas que terminan en t = 1 y t = 2 y quedan
    bloqueadas ante `M` ocupada hasta t = 3: en t = 3 entra la de la máquina bloqueada desde t = 1.
  - `ByExpressionPullsTheLargestValue`: atributo `peso` 2 y 9 en dos entradas, con `M` ocupada hasta
    que las dos esperan: al liberarse, entra la de 9.
  - `RequirementLeavesOtherPartsOut`: `M` jala con requisito `pieza.tipo = 2`; una cola con «Primer
    destino libre» hacia `M` y `M2`: `M` no recibe ninguna pieza tipo 1 y `M2` las recibe todas.
  - `FreeRoomTakesTheArrivingPartAtOnce`: `M` vacía que jala; llega una pieza: entra en el mismo
    instante (tiempo de espera 0).
  - `WinnerThatCannotLeaveGivesWayToTheNext`: la mejor candidata es un bloque Esperar cuya condición
    no se cumple; entra la de la otra entrada.
  - `PullWithTransporterReservesOnce`: la ganadora llega con transportador; `M` con capacidad 1 nunca
    tiene más de 1 pieza más reserva (`Content + Reserved <= 1` en cada evento).
  - `SameSeedSameOrder`: dos corridas con semilla 11 dan la misma secuencia de `ReceivedCount`.
- [x] **Paso 2:** ejecutar y ver que fallan.
- [x] **Paso 3: implementar.** Requisito: `Accepts` del elemento que jala evalúa `Requirement` (sin
  `Pull`, `Accepts` no cambia). Elección: cuando un elemento que jala libera lugar, en vez de avisar a
  todas sus entradas, pide al bucle de traslados (`DrainTransfers`, sin recursión) que elija: recorre
  `Incoming` bloqueadas con pieza delante, prepara su pieza como hoy (`Triggers.Prepare`), comprueba
  con su `RoutingState.Select` que irían a este elemento, ordena por la regla (empates: orden de
  `Incoming`) y traslada la mejor con el mismo código del traslado normal (extraerlo a un método que
  reciba la selección ya hecha, para no volver a sortear). Si la ganadora no puede salir
  (`MayRelease` falso), prueba la siguiente. Repite mientras haya lugar. Para «La que más esperó»,
  `NodeState` guarda el instante en que `IsBlocked` pasó a verdadero.
- [x] **Paso 4:** las pruebas pasan; Verify en verde; L1 con `scripts/Compare-L1.ps1`.
- [x] **Paso 5:** commit `feat: jalar piezas`.

### Tarea 5: archivo (versión 12)

**Archivos:**
- Modificar: `src/Simulador.Infrastructure/Projects/ProjectDocument.cs`,
  `src/Simulador.Infrastructure/Projects/ProjectDocumentMapper.cs`,
  `src/Simulador.Infrastructure/Projects/JsonProjectCodec.cs`
- Prueba: `tests/Simulador.Persistence.Tests/RoutingPullFormatTests.cs`

**Interfaces:** `RoutingDocument.Expression` (`string?`), `NodeDocument.Pull` (`PullDocument?` con
`Rule`, `Requirement`, `Value`), literales del diseño en `JsonProjectCodec`.

- [x] **Paso 1: pruebas que fallan.**
  - Ida y vuelta (`[Theory]`) de cada regla nueva y de cada `PullRule`, con y sin requisito: el
    proyecto leído es igual al escrito y el archivo dice `"version": 12`.
  - `OlderVersionsRejectTheNewFields`: un archivo versión 11 con `firstAvailable`, con
    `routing.expression` o con `pull` → `ProjectFormatException` con «requieren la versión 12» y la
    ruta JSON (`$.nodes[0].routing.rule`, `$.nodes[0].routing.expression`, `$.nodes[0].pull`).
  - `PlainProjectsStayAtVersion11`: el proyecto de `ProjectFixture` se sigue escribiendo con la 11.
  - `UnknownPullRuleIsRejected`: `"rule": "lifo"` en `pull` → error de formato.
- [x] **Paso 2:** ejecutar y ver que fallan.
- [x] **Paso 3: implementar** con el mismo patrón que la versión 11 (`VersionOf`, `Reject…`).
- [x] **Paso 4:** las pruebas pasan; Verify en verde.
- [x] **Paso 5:** commit `feat: versión 12 del archivo con reglas de envío y jalar`.

### Tarea 6: inspector

**Archivos:**
- Modificar: `src/Simulador.Desktop/ViewModels/InspectorViewModel.cs` (o un archivo parcial nuevo
  `InspectorViewModel.Pull.cs`), `src/Simulador.Desktop/MainWindow.xaml`,
  `src/Simulador.Application/Editing/EditorDocument.cs` si conectar necesita algo
- Prueba: `tests/Simulador.Desktop.Tests/RoutingPullEditorTests.cs`

**Interfaces:** `RoutingOptions` con las tres reglas y sus textos del diseño; propiedades
`RoutingExpression` (texto), `Pulls` (casilla), `PullChoice`, `PullRequirement`, `PullValue`,
`ShowPull` (solo cola, máquina y almacén), `ShowPullValue`.

- [x] **Paso 1: pruebas que fallan.**
  - Las opciones del desplegable terminan en «Primer destino libre», «Al azar entre los libres»,
    «Según expresión».
  - Aplicar «Según expresión» sin texto → error «Número de conexión: escribe una expresión que dé un
    número entre 1 y {N}.»; con `pieza.tipo` → `Routing.Expression.Text == "pieza.tipo"`.
  - Marcar «Este elemento elige qué pieza entra» con «La más urgente» → `Pull.Rule ==
    HighestPriority`; desmarcar → `Pull == null`.
  - «Mayor valor de una expresión» sin «Valor» → error que nombra el campo.
  - `ShowPull` es falso para entradas, salidas y bloques; verdadero para cola, máquina y almacén.
  - Las conexiones muestran su número en orden (1, 2, …).
  - Deshacer devuelve la regla y el `Pull` anteriores.
- [x] **Paso 2:** ejecutar y ver que fallan.
- [x] **Paso 3: implementar** siguiendo el patrón de «Según atributo» (visibilidad por regla, textos
  de error que dicen cómo corregir).
- [x] **Paso 4:** las pruebas pasan; Verify en verde. Abrir la aplicación
  (`scripts/Run-Desktop.ps1`), poner cada regla y jalar en una máquina, correr y mirar que no hay
  errores ni textos cortados.
- [x] **Paso 5:** commit `feat: reglas de envío y jalar en el inspector`.

### Tarea 7: documentos e integración

**Archivos:** `docs/NETWORK.md`, `docs/EDITOR.md`, `docs/PERSISTENCE.md`, `docs/DEVELOPMENT.md`,
`docs/ROADMAP.md`.

- [x] **Paso 1:** `NETWORK.md`: semántica de las tres reglas y de jalar (candidatas, empates,
  requisito, transportador). `EDITOR.md`: cómo elegir cada regla y cómo hacer que un elemento jale,
  con un ejemplo. `PERSISTENCE.md`: «Formato v12: reglas de envío y jalar». Mencionar que «por hora
  del día» y «por tabla» llegan con los incrementos 46 y 51.
- [x] **Paso 2:** `DEVELOPMENT.md`: «## Incremento 43: reglas de envío completas y jalar piezas»
  (qué se hizo, decisiones, pruebas, total de pruebas, L1). `ROADMAP.md`: línea en «Disponible» y
  «(hecho en el 43)» en el programa.
- [x] **Paso 3:** Verify en verde y `scripts/Compare-L1.ps1 -BaseRef programa-flexsim` (15 pares).
- [x] **Paso 4:** commit `docs: incremento 43`.
- [x] **Paso 5:** integrar según la coordinación (merge de `programa-flexsim`, Verify, L1,
  `git fetch . HEAD:programa-flexsim`) y avisar al usuario.

## Notas de ejecución

*(Codex escribe aquí lo que no encaje con el código y la decisión que tomó.)*

- La prueba de elección bloqueada ejecuta con `Step` el evento a los 8 s. `RunUntil(8)` excluye
  los eventos del horizonte por contrato.
- La línea fija de referencia dio cuatro salidas y 4 s de permanencia media antes del cambio de
  motor. Se añadió un caso que separa el primer destino libre de la cola más corta cuando ambas
  colas tienen espacio.
- La máquina ya especializaba `Accepts` por receta. Se conserva esa comprobación después del
  requisito de jalar. El estado de bloqueo ya conservaba su instante de inicio y se reutiliza.
- `ProjectFixture.Create()` ya se escribía en v5. La prueba conserva esa versión y verifica v11
  por separado con una distribución paramétrica. El escritor elige la versión mínima en ambos casos.
- La revisión agregó dos regresiones comprobadas en rojo. Un viaje conserva la decisión de jalar
  tomada al reservar, aunque el requisito cambie antes de descargar. Al abrirse un puesto, si el
  origen elige otro destino, se conserva la elección y se respeta el arbitraje si ya estaba pendiente.
