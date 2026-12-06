# Coordinación entre Claude y Codex

*5 de diciembre de 2026. El usuario pidió que Claude y Codex trabajen a la vez en el programa de
`docs/superpowers/specs/2026-12-05-flexsim-capabilities-program-design.md`. Claude y Codex no se
hablan directamente: se coordinan con este documento, con las ramas y con el usuario, que lleva los
avisos de uno a otro.*

## Ramas y carpetas

| Quién | Carpeta | Ramas |
|---|---|---|
| Integración | ninguna (no se deja abierta en ninguna carpeta) | `programa-flexsim` |
| Claude | `Simulador tipo FlexSim\Simulador` | `claude/inc-NN-tema` |
| Codex | `Simulador tipo FlexSim\Simulador-codex` (worktree de git) | `codex/inc-NN-tema` |

- `programa-flexsim` empieza en el commit de los incrementos 37 a 41. `main` no se toca hasta que el
  usuario lo pida.
- Cada incremento tiene su rama, que sale de la punta de `programa-flexsim` del momento.
- Un commit por tarea del plan, con Verify en verde y mensaje `tipo: descripción` en español.
- **Nada de push** si el usuario no lo pide. Nada de `push --force`, `reset --hard` ni rebase de lo
  que ya esté en `programa-flexsim`.

## Reparto

| Inc. | Entrega | Quién | Diseño y plan |
|---|---|---|---|
| 42 | Ajuste de distribuciones a datos | Claude | `specs/2026-12-05-distribution-fitting-design.md` |
| 43 | Reglas de envío completas y jalar piezas | Codex | `specs/2026-12-05-routing-pull-design.md`, `plans/2026-12-05-routing-pull.md` |
| 45 | Sistema de tareas y despachador | Claude | se escribe al empezar |
| 47 | Disparadores y mensajes | Claude | se escribe al empezar |
| 49 | Gráficas de curso | Codex | `specs/2026-12-05-course-charts-design.md`, `plans/2026-12-05-course-charts.md` |
| 44 | Multiprocesador y contenedores | después del 45 (toca la misma máquina) | — |
| 46 | Calendario y tiempos con unidad | después; toca todo el modelo | — |

Codex hace el 43 y después el 49. Lo que sigue (44, 46, 48, 50 en adelante) se reparte cuando uno de
los dos quede libre; el usuario decide.

## Zonas: quién toca qué

Cada incremento se queda, en lo posible, en sus archivos. Los archivos compartidos se tocan poco y
en el lugar que corresponde, sin reordenar ni reformatear lo que ya está.

| Incremento | Archivos propios | Compartidos que toca |
|---|---|---|
| 42 | `Application/Analysis/DistributionFit*.cs`, diálogo de ajuste en Desktop | `DistributionEditorViewModel.cs`, `MainWindow.xaml` (un botón) |
| 43 | `Engine/Flow/RoutingState.cs`, `Model/RoutingDefinition.cs`, `Model/PullDefinition.cs` | `NetworkRun.cs`, `NodeState.cs`, `NetworkDefinition.cs`, `InspectorViewModel*.cs`, `ProjectDocument*.cs`, `JsonProjectCodec.cs` |
| 45, 47 | se dicen al escribir su plan | `NetworkRun.cs`, `ProcessorState.cs`, expresiones, persistencia |
| 49 | `Application/Analysis/Course*.cs`, `Engine/Recording/*`, controles de gráficas nuevos | `ProcessorState.cs` (aviso de estado), `RunSession.cs`, modo Analizar |

Si un incremento necesita cambiar algo grande de una zona ajena (por ejemplo, reorganizar
`NetworkRun.DrainTransfers`), lo escribe en las «Notas de ejecución» de su plan y avisa al usuario
antes de hacerlo.

## Versiones del formato de archivo

- Al empezar, la rama toma **la versión siguiente** a la más alta de `programa-flexsim`
  (hoy la 11, así que la siguiente es la 12).
- Al integrar, si otra rama ya usó ese número, **renumera quien integra segundo**: la constante en
  `ProjectDocumentMapper.cs`, la sección de `docs/PERSISTENCE.md`, los mensajes «requieren la versión
  N» y las pruebas de formato.
- Un archivo con funciones de las dos ramas se escribe con la versión más alta; el lector sigue
  aceptando todas las anteriores.

## Cómo se integra un incremento

En la carpeta propia, con la rama del incremento abierta y todo en commits:

1. `git merge programa-flexsim` (trae lo que el otro ya integró). Resolver conflictos: en
   `DEVELOPMENT.md` las dos entradas se conservan, la más nueva arriba; en `ROADMAP.md` se juntan las
   dos líneas; en las versiones de formato, ver arriba.
2. Verify en verde:
   `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Verify.ps1`.
3. L1 contra la base:
   `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Compare-L1.ps1 -BaseRef programa-flexsim`.
   Debe quedar en −3 % o mejor (razón pareada); si no, no se integra.
4. Commit del merge y avance de la integración **solo si es de avance rápido**:
   `git fetch . HEAD:programa-flexsim`. Si git lo rechaza, el otro integró mientras tanto: volver
   al paso 1.
5. Avisar al usuario: qué se integró, total de pruebas y L1.

El incremento siguiente sale de la nueva punta: `git switch -c codex/inc-49-graficas programa-flexsim`.

## Qué no cambia

- Las reglas de `AGENTS.md` siguen valiendo: primero la prueba, Verify en verde, sin paquetes nuevos,
  español en interfaz y documentos, inglés en el código, misma semilla mismos resultados.
- Cada incremento añade su entrada en `docs/DEVELOPMENT.md`, pone al día `docs/ROADMAP.md` y los
  manuales que cambien.
- Si el plan no encaja con el código, se escribe en «Notas de ejecución» del plan y se elige la opción
  más pequeña que cumpla el diseño.
