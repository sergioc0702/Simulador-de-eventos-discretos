# Formato de proyectos JSON

[Documentación](README.md) · [Inicio](../README.md)

<details>
<summary>Contenido</summary>

- [Recuperación local de la 0.8](#recuperación-local-de-la-08)
- [Versión 33 · Personas y fluidos](#versión-33--personas-y-fluidos)
- [Versión 32 · Estaciones de manipulación](#versión-32--estaciones-de-manipulación)
- [Versión 31 · Tableros por pestañas](#versión-31--tableros-por-pestañas)
- [Versión 30 · Preferencias de tiempo](#versión-30--preferencias-de-tiempo)
- [Versión 29 · Tablero e indicadores de planta](#versión-29--tablero-e-indicadores-de-planta)
- [Versión 28 · Asignación de personal y recursos](#versión-28--asignación-de-personal-y-recursos)
- [Versión 27 · Destinos separados](#versión-27--destinos-separados)
- [Versión 26 · Producción](#versión-26--producción)
- [Versión 25 · Disparadores y mensajes](#versión-25--disparadores-y-mensajes)
- [Versión 24 · Calendario de la corrida](#versión-24--calendario-de-la-corrida)
- [Versión 23 · Etapas y contenedores](#versión-23--etapas-y-contenedores)
- [Versión 22 · Despacho de operarios](#versión-22--despacho-de-operarios)
- [Versión 21 · Batería y recarga AGV](#versión-21--batería-y-recarga-agv)
- [Versión 20 · Sentido y exclusión en pasillos](#versión-20--sentido-y-exclusión-en-pasillos)
- [Versión 19 · Preparación de pedidos en almacenes](#versión-19--preparación-de-pedidos-en-almacenes)
- [Versión 18 · Cintas con puntos y uniones](#versión-18--cintas-con-puntos-y-uniones)
- [Versión 17 · Plano 2D calibrado](#versión-17--plano-2d-calibrado)
- [Versión 16 · Fichas de proceso](#versión-16--fichas-de-proceso)
- [Intercambio de hojas Excel](#intercambio-de-hojas-excel)
- [Usar los proyectos](#usar-los-proyectos)
- [Formato v15 de tablas globales](#formato-v15-de-tablas-globales)
- [Formato v14: experimentos guardados](#formato-v14-experimentos-guardados)
- [Formato v13: costos por elemento](#formato-v13-costos-por-elemento)
- [Formato v12: reglas de envío y jalar](#formato-v12-reglas-de-envío-y-jalar)
- [Formato v11: familias de distribuciones](#formato-v11-familias-de-distribuciones)
- [Formato v10: valores libres, hitos y medidas](#formato-v10-valores-libres-hitos-y-medidas)
- [Formato v9: lógica propia](#formato-v9-lógica-propia)
- [Formato v8: detalles de parámetros](#formato-v8-detalles-de-parámetros)
- [Formato v7: variantes del modelo](#formato-v7-variantes-del-modelo)
- [Formato v6: parámetros del modelo](#formato-v6-parámetros-del-modelo)
- [Formato v5: bloques de lógica](#formato-v5-bloques-de-lógica)
- [Formato v4: tipos de entidad, averías, preparación, lotes, ensamblaje y separación](#formato-v4-tipos-de-entidad-averías-preparación-lotes-ensamblaje-y-separación)
- [Formato v3: distribuciones](#formato-v3-distribuciones)
- [Formatos v1 y v2](#formatos-v1-y-v2)
- [Capas y contratos](#capas-y-contratos)
- [Integridad y cancelación](#integridad-y-cancelación)
- [Evidencia y alcance](#evidencia-y-alcance)
- [Archivos de biblioteca de objetos](#archivos-de-biblioteca-de-objetos)

</details>

## Recuperación local de la 0.8

Las copias se escriben con el almacén atómico de proyectos en `%LOCALAPPDATA%\Simulador\Recuperacion`. Cada documento en edición usa un archivo independiente. La recuperación abre un documento sin ruta asociada y conserva el aviso de cambios pendientes. Las plantillas se integran como recursos del ejecutable. Se mantiene el formato mínimo del proyecto, hasta la versión 33. El historial de edición y el estado de ejecución quedan fuera del archivo.

## Versión 33 · Personas y fluidos

El campo opcional `nodes[].profile` admite `people` y `water` en entradas, `walkway` y `pipe` en cintas, `tank` en colas con capacidad finita y `valve` en procesadores de un puesto sin etapas ni transformaciones. Solo la válvula admite `valveClosed`, omitido si está abierta. La configuración usa los campos existentes de cada objeto y los tiempos internos siguen en segundos. Los perfiles requieren la versión 33. Los proyectos sin perfiles mantienen la versión mínima aplicable.

## Versión 32 · Estaciones de manipulación

Los valores de `processor.role` son `robot`, `crane` y `elevator`. La primera fase se guarda en `processingTime` y las dos siguientes en `stages`, en orden. El lector exige un puesto, dos etapas adicionales y ninguna opción de lote, ensamblaje o separación. El proyecto se escribe en versión 32 cuando usa estos roles. Los archivos anteriores conservan sus versiones mínimas y los nuevos roles requieren la aplicación 0.9.8.1 o posterior.

## Versión 31 · Tableros por pestañas

El tablero guarda en `tabs` los nombres únicos de hasta 40 caracteres. Cada tarjeta puede incluir `tab`, `chart` y `height`. Los valores predeterminados son `Mi tablero`, `value` y 94. La altura de la gráfica admite de 72 a 300 DIP. También se permiten `line`, `bars`, `histogram` y `ring` según el indicador. La métrica `Blocked` representa la fracción del tiempo bloqueado en una máquina. Cada combinación de objeto y métrica puede usarse una vez por pestaña.

Las muestras de la corrida quedan fuera del archivo. Los tableros simples sin funciones nuevas conservan el formato anterior. Los archivos de versión 31 requieren la aplicación 0.9.7 o posterior.

## Versión 30 · Preferencias de tiempo

El formato 30 agrega `run.timeUnit`, `run.clockAsDuration` y `nodes[].timeUnit`. Las unidades válidas son `s`, `min`, `h` y `d`. Omitir la unidad del proyecto equivale a segundos. Omitir la del objeto significa que hereda la del proyecto. El reloj de duración está desactivado por defecto. Estos campos afectan a la presentación y las entradas del editor. Las duraciones numéricas se guardan en segundos.

Los archivos anteriores se abren con sus valores originales. Los proyectos sin preferencias especiales conservan la versión mínima que requieran sus demás funciones. Los lectores anteriores a la 0.9.6.1 no abren archivos de versión 30.

## Versión 29 · Tablero e indicadores de planta

El campo opcional `dashboard` contiene `pins` (identificadores de equipos) y `cards` en orden de presentación. Cada tarjeta guarda `nodeId`, `metric`, `title` (hasta 80 caracteres) y `missing`. Las métricas disponibles según el equipo son `Count`, `Rate`, `Interval`, `Time`, `Content`, `Mean`, `Use` y `Requests`. Una tarjeta activa requiere un equipo compatible y una combinación única de equipo y métrica.

Eliminar un equipo retira su fijación y marca sus tarjetas con `missing` para evitar que hereden datos al reutilizar el identificador. El archivo omite los valores medidos. Si ambas listas están vacías se omite el campo y se usa la versión mínima del resto del proyecto.

## Versión 28 · Asignación de personal y recursos

El escritor usa la versión 28 para una prioridad de máquina distinta de cero (`processor.operatorPriority`), despacho por prioridad sin desplazamiento, interrupción de viajes a máquinas y recogidas, o una regla de recurso distinta del orden de llegada. En `resource.dispatch` se admiten `fifo`, `priority` y `firstFit`. El campo `operators.dispatch` conserva los valores 0 a 2 e incorpora el 3 para interrumpir también viajes a máquinas. Las asignaciones en curso son propias de cada corrida y no se guardan. La lectura de configuraciones anteriores conserva el comportamiento de recogidas.

## Versión 27 · Destinos separados

La regla de salida `byOutput` conserva el orden de las dos conexiones. La primera recibe piezas o copias y la segunda recibe caja u original. El editor admite conexiones pendientes al guardar un borrador. La simulación exige dos destinos y una operación compatible. Los demás proyectos siguen usando la versión mínima anterior. Los grupos en espera y las barras del Gantt pertenecen a cada corrida.

## Versión 26 · Producción

El escritor selecciona la versión mínima. Los proyectos con las opciones nuevas requieren la versión 26. Entre ellas están la cantidad por llegada y las llegadas independientes, el orden y la liberación de grupos de la cola, los roles de inspección y clasificación, las etapas con equipo, prioridad o acciones, los orígenes de la receta, la conservación del grupo y la extracción parcial o inversa. El lector rechaza estas extensiones si se declara una versión previa. Los modelos 3D se distribuyen con la aplicación y no se incrustan en el proyecto.

## Versión 25 · Disparadores y mensajes

`triggers.lifecycle` guarda los eventos y sus instrucciones en orden. `triggers.timer` guarda `first` y el intervalo opcional `repeat`, en segundos. `triggers.receiveInto` indica qué etiqueta recibe el valor de cada mensaje. El escritor conserva las versiones anteriores cuando solo se usan los disparadores clásicos.

## Versión 24 · Calendario de la corrida

`run.calendar` guarda `start` con desplazamiento UTC, `holidays` como fechas civiles, `shifts` con las franjas semanales y sus máquinas, y `failures` con la máquina de referencia y las asignadas. Se conserva dentro de los diseños guardados de experimentos. El escritor omite el calendario si no está configurado. Las definiciones de turno no repetitivo usan `processor.shifts.repeats: false`.

## Versión 23 · Etapas y contenedores

`processor.stages` guarda una lista ordenada de nombres y distribuciones de tiempo. `processor.assembly.packIntoContainer` y `processor.split.unpackContainer` activan el manejo de contenedores. El escritor omite los campos que se dejan sin configurar. La carga de un contenedor pertenece a la corrida.

## Versión 22 · Despacho de operarios

El campo opcional `operators.dispatch` admite `priority` y `preemptivePriority`. Por defecto se conserva el orden de solicitud y se omite el campo. Una ruta puede indicar en `routing.transporter` el identificador de un grupo con velocidad al caminar. El escritor usa la versión 22 cuando aparece una de estas configuraciones.

## Versión 21 · Batería y recarga AGV

El objeto opcional `transporters.battery` guarda `rangeMetres`, `reserveMetres`, `fullChargeSeconds` y `chargingSlots`. La base es la posición del grupo. El escritor usa la versión 21 cuando un grupo tiene batería configurada. La carga restante, la cola y los puestos ocupados se calculan para cada corrida.

## Versión 20 · Sentido y exclusión en pasillos

Los tramos entre puntos de paso admiten `oneWay` y `exclusive` en la ruta del punto de origen. Un valor verdadero indica sentido único hacia `targetId` o capacidad de un viajero, respectivamente. El escritor omite las opciones desactivadas. Un proyecto requiere la versión 20 cuando algún tramo tiene una de estas reglas.

Cada tramo con reglas debe declararse una sola vez entre sus dos extremos. Las reservas se calculan al ejecutar y pertenecen a cada réplica.

## Versión 19 · Preparación de pedidos en almacenes

La propiedad opcional `storage.orders` contiene los pedidos programados. Cada pedido indica `name`, `time` en segundos desde el inicio, `quantity` y, si corresponde, `type`. Una lista vacía mantiene el almacén en modo de salida por pedido, sin solicitudes programadas. Omitir la propiedad conserva la salida automática y la versión mínima anterior.

Los huecos ocupados, los pedidos en curso y la asignación de stock pertenecen a cada corrida y se reconstruyen al ejecutar.

## Versión 18 · Cintas con puntos y uniones

El objeto `conveyor` admite una lista opcional `checkpoints`. Cada punto tiene `name`, `position` en metros desde la entrada y `dwell` en segundos. Con espera cero funciona como sensor. `pull` conserva su formato y se admite también en nodos de cinta.

El escritor usa la versión 18 si una cinta contiene puntos o tiene activado Jalar. Las cintas básicas conservan la versión mínima anterior.

## Versión 17 · Plano 2D calibrado

El campo opcional `plan` conserva el fondo, los muros, los textos y las vistas. El fondo usa `background.bytes` para la imagen PNG o JPEG codificada en Base64, `pixelWidth` y `pixelHeight` para sus dimensiones y `metresPerPixel` para la escala. La imagen ocupa el espacio a partir del origen del plano.

Los muros se guardan como `walls` con dos puntos en metros (`start` y `end`). Los textos se guardan como `labels`, con `position` y `text`. Cada vista en `views` conserva `name`, `center` en metros y el factor de `zoom`. El escritor reserva la versión 17 para proyectos con datos de plano.

## Versión 16 · Fichas de proceso

El campo opcional «processFlows» es una lista ordenada. Cada flujo tiene «name», «activities» y, si arranca automáticamente, «startAt» en segundos. Un subflujo omite «startAt». El orden de «activities» determina la posición de las tarjetas y su ejecución.

| kind | Propiedades |
| --- | --- |
| acquire | target (id del recurso), units (entero positivo) |
| delay | seconds (duración finita desde cero) |
| release | target (id del recurso) |
| call | target (nombre de un subflujo) |

El lector comprueba propiedades de cada actividad, nombres, tamaños de las reservas, llamadas y devoluciones. El escritor omite la colección vacía y selecciona la versión mínima adecuada. Si un proyecto incluye tablas globales y fichas, el archivo usa la versión 16 y conserva las dos colecciones.

## Intercambio de hojas Excel

El intercambio de tablas usa libros `.xlsx` independientes del archivo de proyecto. Cada exportación
crea una hoja con celdas de texto, numéricas, lógicas o vacías. Para preservar el libro anterior,
se escribe un archivo temporal en la misma carpeta antes de reemplazarlo.

El lector resuelve las hojas y las cadenas compartidas por sus relaciones internas. Lee el resultado
que Excel guardó para cada fórmula. Recalcula y guarda el libro si una fórmula carece de resultado.
El intercambio se limita a dos millones de posiciones por hoja y 64 MiB por parte XML al leer.
Las distribuciones importadas se guardan en el proyecto con el formato empírico que ya usaba el modelo.

## Usar los proyectos

Desde la raíz del repositorio, PowerShell:

```powershell
./scripts/Run-Example.ps1 -Scenario persistence
./scripts/Open-Project.ps1 -Path samples/projects/reference.sim.json
```

El primer comando guarda `artifacts/reference.sim.json`, lo abre y compara configuración/resultados
con una corrida original. El segundo abre el ejemplo incluido y ejecuta hasta su horizonte. La
referencia produce cuatro salidas, permanencia media 4 s y WIP medio 0,4 al horizonte de 40 s.
La ruta de Open-Project se interpreta respecto al directorio desde el que se invoca el script.

El proyecto guarda nombre, red, orden de nodos/rutas, tiempos, capacidades, prioridades, pesos,
semilla, horizonte y límites del motor. Abrirlo crea una definición inmutable; cada ejecución de ProjectRunner crea
estado nuevo, con reloj cero y sus propios generadores aleatorios. Se preserva la reproducción
del modelo con la misma versión del motor, semilla e Ids; el runtime de .NET y el orden de nodos no influyen.

## Formato v15 de tablas globales

La red guarda `tables` con un nombre y una matriz numérica rectangular por tabla.
Una entrada vinculada guarda `source.tableName`. Un proyecto sin tablas conserva su versión mínima.

## Formato v14: experimentos guardados

El escritor usa v14 cuando el proyecto tiene al menos un experimento. El lector admite de v1
a v14. Los archivos sin experimentos conservan su versión mínima.

- `experiments[i].name` identifica el diseño sin distinguir mayúsculas.
- `experiments[i].design` guarda una copia del proyecto con su propia versión mínima, sin
  catálogos de experimentos ni de variantes. Conserva la red, la geometría y los ajustes de corrida.
- `experiments[i].results` es opcional hasta que el diseño completa una corrida. Cada fila guarda
  `number`, `seed`, `completed` y `stalled`, los campos `meanWorkInProcess`,
  `meanWaitingTime`, `meanTimeInSystem`, `cost` y `costPerPart` cuando hay valor, y el
  diccionario `measures` para las medidas propias. Una medida propia indefinida se guarda como
  `null`. Los números y las semillas corresponden al número de réplicas del diseño.
- Una versión anterior con `experiments` se rechaza en la ruta `$.experiments`.

## Formato v13: costos por elemento

El escritor usa v13 cuando algún elemento tiene costos configurados. Los demás proyectos
conservan su versión mínima.

El objeto opcional `nodes[i].cost` guarda los importes como números finitos mayores o iguales
a cero. Los campos omitidos valen cero.

| Campo | Uso |
|---|---|
| `perHourWorking`, `perHourIdle` | Máquinas, grupos de operarios o de transportadores. |
| `perPart` | Piezas creadas en entradas, procesadas en máquinas o terminadas en salidas. |
| `perPartHour` | Contenido integrado por hora en colas y almacenes. |
| `perMetre` | Metros recorridos por transportadores. |

Por ejemplo, `"cost": {"perHourWorking": 10, "perPart": 0.5}` configura una máquina.
Un archivo anterior a v13 con `cost` se rechaza con «Los costos requieren la versión 13.» y
la ruta del campo. Las tarifas se guardan en el modelo. Los experimentos guardados pueden
conservar el costo calculado por réplica en v14.

## Formato v12: reglas de envío y jalar

El escritor usa v12 si aparece alguna regla de salida nueva o un elemento que jala. Los demás
proyectos conservan su versión mínima.

- `routing.rule` agrega `firstAvailable`, `randomAvailable` y `byExpression`. Con `byExpression`,
  `routing.expression` guarda la fórmula como texto y es obligatoria.
- `nodes[i].pull` admite `rule` con `inputOrder`, `longestWaiting`, `highestPriority` o `byExpression`.
  `requirement` guarda una condición opcional. `value` es obligatorio con `byExpression` y se omite
  con las demás reglas. Ambas expresiones se guardan como texto.
- Los archivos anteriores a v12 que usan estas funciones se rechazan con el número de versión
  requerido y la ruta JSON del campo.

## Formato v11: familias de distribuciones

Un proyecto se escribe en v11 si alguna de sus distribuciones usa una familia, una exponencial con
ubicación o una tabla empírica continua. Se revisan todos los lugares que guardan una: llegadas,
proceso, tiempos por tipo, averías, preparación, estancia mínima, atributos de la entrada y cambios de
Asignar. Los demás proyectos conservan su versión.

- Una familia es un objeto con `type` y sus parámetros, con los nombres de la tabla y todos
  obligatorios: `{"type":"gamma","location":0,"scale":2,"shape":3}`. El escritor los pone en ese
  orden; el lector acepta cualquier orden.
- La exponencial con ubicación agrega `location` después de `mean`:
  `{"type":"exponential","mean":2,"location":1}`. Con ubicación 0 no se escribe.
- Una tabla continua agrega `interpolation` después de `points`: `"toNext"` (hasta el valor
  siguiente, el empirical de FlexSim) o `"fromPrevious"` (desde el valor anterior, el cempirical).
  La tabla exacta no lo escribe y el lector no acepta `"none"`.

| type | Parámetros, en orden |
|---|---|
| `gamma`, `weibull`, `lognormal2`, `logLogistic`, `logLaplace`, `inverseGaussian`, `pearsonT5`, `invertedWeibull` | location, scale, shape |
| `erlang` | location, scale, shape (entero) |
| `lognormal` | location, logMean, logStdDev |
| `lognormalMeanStdDev` | mean, stdDev |
| `pearsonT6` | location, scale, shape1, shape2 |
| `pareto` | min, shape |
| `johnsonBounded`, `beta` | min, max, shape1, shape2 |
| `johnsonUnbounded` | location, scale, shape1, shape2 |
| `logistic`, `laplace`, `cauchy`, `extremeValueMax`, `extremeValueMin` | location, scale |
| `poisson` | mean |
| `binomial` | trials, probability (%) |
| `bernoulli` | probability (%), success, failure |
| `geometric` | probability (%) |
| `negativeBinomial` | successes, probability (%) |
| `hypergeometric` | draws, successes, population |
| `logarithmic` | theta |
| `discreteUniform` | min, max (enteros) |

Un archivo v10 o anterior con una familia, una ubicación o una interpolación se rechaza con un mensaje
que pide la versión 11. Un tipo desconocido, un nombre de parámetro ajeno a todas las distribuciones,
un número escrito como texto, `null` o un miembro repetido son JSON inválido. Un parámetro que falta o
sobra para ese tipo y los valores que el modelo no admite son proyecto inválido. Por ejemplo, una
escala 0, una logística con mediana negativa o una tabla continua desordenada. Las pruebas de ida y
vuelta cubren cada familia, la ubicación, las dos interpolaciones, los nueve lugares que guardan
distribuciones y que el escritor no sube la versión de un proyecto que no las usa.

## Formato v10: valores libres, hitos y medidas

Un proyecto se escribe en v10 si tiene valores libres, hitos, medidas propias o un parámetro con uno
de los campos nuevos. El lector de entonces admitía v1 a v10. Los que no usan nada de esto conservan su versión.

- `globals`: lista de `{"name":"precio","value":2.5}`. Son los valores libres de la red.
- `milestones`: lista de `{"name":"proceso","from":"cola","to":"salida"}`. `from` y `to` deben ser
  elementos de la red que reciben piezas.
- `measures`: lista de `{"name":"ciclo","expression":"hito(proceso)","goal":"minimize"}`. `goal` es
  `maximize` o `minimize`; se omite cuando no hay objetivo. La expresión se guarda como texto y se
  valida al abrir.
- Nuevos valores de `field` en `parameters`: `queueCapacity`, `machineCapacity`, `transporterCount`,
  `arrivalMean` y `value` (un valor libre, cuyo `nodeId` es el nombre del valor).

Un archivo de versión 9 o anterior que traiga cualquiera de estas secciones o campos se rechaza con un
mensaje que pide la versión 10. Las pruebas de ida y vuelta cubren cada sección sola, todas juntas y
los objetos inválidos (miembros desconocidos, nulos, elementos que no existen, objetivo `none` y
medidas que no validan).

## Formato v9: lógica propia

Un proyecto se escribe en v9 si usa etiquetas, disparadores o expresiones. El lector de entonces
admitía v1 a v9. Un proyecto que no usa lógica propia conserva la versión mínima que admite sus otros datos.

- Cada nodo puede tener `labels` con entradas como `{"name":"contador","value":0}` y `triggers`
  con las listas `enter` y `beforeExit` de textos de acción en orden. `value` es el valor inicial.
- Una ruta con una condición compuesta guarda `conditionText`. Las condiciones simples existentes
  siguen guardándose en `condition`. Una ruta solo puede llevar uno de los dos campos.
- El tiempo de proceso escrito como expresión usa `{"kind":"expression","text":"pieza.peso * 2"}`.
  Las distribuciones anteriores mantienen sus objetos con `type`.

Se guarda el texto. Al abrir se analiza y valida. Las etiquetas de una corrida no se guardan
en el proyecto.

## Formato v8: detalles de parámetros

Los proyectos que guardan un grupo o una descripción en algún parámetro se escriben en v8.
Se añaden `group` y `description`, ambos opcionales, a cada entrada de `parameters`.
Un parámetro sin estos campos se abre sin grupo ni descripción.

## Formato v7: variantes del modelo

Los proyectos con variantes y sin detalles de parámetros se guardan en v7 con una lista
de `variants`. Cada variante contiene `name` y un objeto `values` que asocia un nombre de
parámetro con su valor alternativo. Por ejemplo, `{"name":"Lenta","values":{"Ciclo":16}}`.
Los parámetros ausentes de `values` heredan el valor base. Los resultados de las corridas se
guardan en la comparación de la sesión.

## Formato v6: parámetros del modelo

Sin variantes, el escritor utiliza v6 al guardar un proyecto con parámetros y v5 al guardar un
proyecto sin ellos. Los archivos anteriores a v6 se abren con la lista de parámetros vacía.

`parameters` es una lista de vínculos `{name, nodeId, field}`. El campo `field` admite
`operatorCount`, `conveyorSpeed` y `processingTime`. El valor se conserva en la propiedad del
elemento. Los nombres son únicos sin distinguir mayúsculas y cada propiedad puede tener un solo
vínculo. Al abrir se comprueba que el elemento exista y admita la propiedad indicada.

## Formato v5: bloques de lógica

El formato v5 amplía v4 con seis tipos de nodo.

- `kind: "assign"` con `assign: {changes, newType}` y `routing`. `changes` es un array de hasta 100
  `{name, operation, type, value}`: `operation` `set` o `add`, `type` opcional (solo las piezas de ese
  tipo) y `value` una distribución v3. `newType` es opcional; sin ninguno queda `"assign": {}`.
- `kind: "wait"` con `wait: {rule, count, watched, capacity}` y `routing`: `rule` `untilBelow` (con
  `watched`, el id de otro elemento que guarda piezas) o `batch` (sin `watched`); `count` de 1 a
  100 000; `capacity` opcional y, con `batch`, al menos `count`.
- `kind: "resource"` con `resource: {count}` (de 1 a 10 000) y sin `routing`; ninguna ruta lo apunta.
- `kind: "acquire"` con `acquire: {resource, units, capacity}` y `routing` sin `transporter`: `resource`
  es el id de un recurso, `units` entre 1 y sus unidades, `capacity` opcional.
- `kind: "release"` con `release: {resource}` y `routing`.
- `kind: "synchronize"` con `synchronize: {matchAttribute}` (opcional; si no, `{}`) y `routing`; el
  bloque necesita al menos dos entradas.
- Cada bloque lleva solo su campo, y ese campo no se admite en otro tipo de nodo. Los atributos que fija
  un `assign` cuentan para `condition`, `timeAttribute` y `matchAttribute`.

Ejemplo: `{"id": "tomar", "kind": "acquire", "acquire": {"resource": "tarjetas", "units": 2, "capacity": 5},
"routing": {"rule": "fixed", "routes": [{"targetId": "maquina", "weight": 1}]}}`. Un archivo v1–v4 con
uno de estos tipos de nodo se rechaza nombrando `$.nodes[i].kind` y pidiendo la versión 5; una palabra
desconocida en `rule` u `operation` es JSON inválido.

## Formato v4: tipos de entidad, averías, preparación, lotes, ensamblaje y separación

Desde los incrementos 10 a 14 el escritor genera v4: igual que v3 más campos opcionales, que se omiten
cuando no se usan.

- `source.types`: array de `{type, weight}`; tipos enteros ≥ 1 sin repetir, pesos finitos ≥ 0 con
  suma positiva. Sin el campo, todas las entidades son tipo 1.
- `routing.rule` admite `byType`; cada ruta puede llevar `type` (entero ≥ 1). Con `byType` cada tipo
  aparece una vez y como máximo una ruta queda sin tipo («los demás tipos»). Con otra regla, `type`
  no se admite.
- `processor.timesByType`: array de `{type, time}`, donde `time` es una distribución v3.
- `processor.breakdowns`: `{timeBetweenFailures, repairTime}`, ambas distribuciones v3. Un tiempo
  entre averías constante debe ser mayor que cero.
- `processor.setup`: `{mode, time}`; `mode` es `typeChange` (al cambiar de tipo) o `always`, y `time`
  una distribución v3.
- `processor.batch`: `{size, maxWait}`; `size` entero ≥ 1 y `maxWait` opcional (segundos ≥ 0).
- `processor.assembly`: `{outputType, parts}`; `parts` es un array no vacío de `{type, count}` con
  tipos ≥ 1 sin repetir y cantidades ≥ 1 (100 000 piezas como máximo en total).
- `processor.split`: `{count, outputType}`; `count` entero entre 1 y 100 000 y `outputType` opcional.
- `batch`, `assembly` y `split` se excluyen: una máquina lleva como máximo uno.
- Nodo `kind: "operators"` con `operators: {count, walkSpeed, returnHome}` (entero de 1 a 10 000;
  `walkSpeed` en m/s, finito y > 0, opcional: se omite cuando no caminan; `returnHome: true` solo si
  caminan, y se omite cuando es falso) y sin `routing`; y
  `processor.operators: {poolId, count, mode}` con `mode` `processing`, `setup` o
  `setupAndProcessing`. El grupo debe existir y tener al menos `count` operarios.
- Nodo `kind: "conveyor"` con `conveyor: {length, speed, spacing}` (metros y metros por segundo,
  finitos y mayores que cero, `spacing` ≤ `length`, a lo sumo 100 000 piezas) y `routing` como una cola.
- Nodo `kind: "transporters"` con `transporters: {count, speed, loadTime, unloadTime, returnHome, capacity}`
  (entero de 1 a 1000; velocidad en m/s finita y > 0; tiempos en segundos finitos y ≥ 0;
  `returnHome: true` o se omite; `capacity`, piezas por viaje de 1 a 1000, se omite cuando es 1) y
  sin `routing`; y
  `routing.transporter` con el id de un grupo de transportadores en el elemento que envía. Se omite
  cuando entrega directamente. No se admiten rutas hacia un grupo de operarios o de transportadores.
- Nodo `kind: "waypoint"` (punto de paso) con `routing` obligatorio: sus `routes` son los tramos de
  pasillo hacia otros puntos de paso (sin repetir, sin `transporter`; la regla se guarda pero no se
  usa). Ninguna otra ruta puede apuntar a un punto de paso.
- Nodo `kind: "storage"` (almacén) con `storage: {bays, levels, minimumStay}` (enteros de 1 a 1000 y
  de 1 a 100; `minimumStay` es una distribución v3 opcional que se omite sin estancia mínima) y
  `routing` como una cola. El campo `storage` en otro tipo de nodo se rechaza.
- `source.schedule`: `{cycle, periods}` como `processor.shifts`, sin `atEnd`: los periodos en que
  llegan piezas. `source.table`: `{rows, cycle}`; `rows` es un array de 1 a 10 000 `{time, quantity,
  type}` en orden de `time` (segundos ≥ 0, antes de `cycle` si lo hay), `quantity` entero de 1 a
  100 000 y `type` opcional (se omite cuando la pieza toma el reparto de tipos); `cycle` se omite si la
  tabla no se repite. `schedule` y `table` se excluyen. Ejemplo:
  `{"rows": [{"time": 21600, "quantity": 20}, {"time": 36000, "quantity": 15, "type": 2}], "cycle": 86400}`.
- `processor.capacity`: piezas a la vez, entero de 1 a 1000; se omite cuando es 1 y no se combina con
  `batch`, `assembly` ni `split`.
- `processor.shifts`: `{cycle, periods, atEnd}`; `cycle` en segundos (> 0, hasta 366 días), `periods`
  un array de 1 a 1000 `{start, end}` en segundos dentro del ciclo, ordenados y sin solaparse
  (`start` < `end` ≤ `cycle`), y `atEnd` `pause` o se omite (termina la pieza en curso). Ejemplo:
  `{"cycle": 86400, "periods": [{"start": 21600, "end": 50400}, {"start": 52200, "end": 79200}], "atEnd": "pause"}`.
- `layout`: cada `{nodeId, x, y}` es el **centro del elemento en metros** (entre 0 y 1.000.000). Al
  abrir un v2 o v3, cuyas posiciones eran la esquina superior izquierda de la caja de 152 × 84 px,
  se convierten: centro = ((x + 76) / 20, (y + 42) / 20), es decir 1 m = 20 px de antes. Así la
  línea de referencia conserva su orden y queda con 10 m entre elementos.
- `run.warmUp` (segundos, ≥ 0 y menor que el horizonte) y `run.replications` (entero de 1 a 1000);
  se omiten con sus valores por defecto, 0 y 1.
- `types` (en la raíz, entre `run` y `nodes`): el catálogo de tipos de producto, un array de
  `{type, name, color, priority}`; `type` entero ≥ 1 sin repetir, `name` de 1 a 40 caracteres sin
  espacios al inicio o al final y sin repetir (sin distinguir mayúsculas), `color` `#RRGGBB` opcional
  y `priority` entero opcional. Se omite cuando no hay tipos con nombre. Ejemplo:
  `"types": [{"type": 1, "name": "Tornillo", "color": "#B03A2E", "priority": 2}, {"type": 2, "name": "Tuerca"}]`.
- `source.attributes`: array de `{name, type, value}`; `name` empieza con una letra y usa letras,
  números o `_` (hasta 40), `type` opcional (solo las piezas de ese tipo) y `value` una distribución v3.
  El mismo nombre con el mismo tipo no se repite y la planta usa hasta 32 nombres. Ejemplo:
  `"attributes": [{"name": "peso", "value": {"type": "uniform", "min": 5, "max": 10}}, {"name": "largo", "type": 2, "value": {"type": "constant", "value": 3}}]`.
- `routing.rule` admite `byAttribute`; cada ruta puede llevar `condition: {attribute, comparison, value}`
  con `comparison` `less`, `lessOrEqual`, `greater`, `greaterOrEqual`, `equal` o `notEqual` y `value`
  finito. A lo sumo una ruta queda sin condición («en otro caso»); con otra regla, `condition` no se
  admite. Ejemplo: `{"targetId": "pesadas", "weight": 1, "condition": {"attribute": "peso", "comparison": "greater", "value": 7.5}}`.
- `processor.timeAttribute`: nombre del atributo por el que se multiplica el tiempo; se omite cuando no
  se usa. Un atributo de una condición o de `timeAttribute` que ninguna entrada fija se rechaza.

Ejemplo: `"types": [{"type": 1, "weight": 3}, {"type": 2, "weight": 1}]`. Un archivo v1–v3 que
contenga cualquiera de estos campos (incluidos `breakdowns`, `setup`, `batch`, `assembly`, `split`, `operators`, `capacity`, `shifts`, `schedule`, `table`, `types` en la raíz, `attributes`, `timeAttribute`, `condition`, `warmUp` y `replications`, `routing.transporter` y los tipos de nodo `operators`, `conveyor`, `transporters`, `waypoint` y `storage`) o las reglas `byType` y `byAttribute` se rechaza como proyecto inválido.

## Formato v3: distribuciones

Desde el incremento 9 el escritor genera v3. Igual que v2 (layout obligatorio), pero
`arrivalInterval` y `processingTime` son objetos con `type` y sus parámetros exactos:

| type | Parámetros |
|---|---|
| `constant` | value |
| `uniform` | min, max |
| `exponential` | mean |
| `triangular` | min, mode, max |
| `normal` | mean, stdDev (truncada en 0 repitiendo el sorteo) |
| `empirical` | points: array de `{value, weight}` |

Ejemplo: `"processingTime": {"type": "triangular", "min": 1, "mode": 2, "max": 6}`.
En v1/v2 esos campos son números y se leen como constantes. Se rechazan: un número en v3, un objeto
en v1/v2, tipos desconocidos (incluidas variantes de mayúsculas), parámetros ausentes o ajenos al
tipo, propiedades desconocidas o duplicadas, null y valores no numéricos. La validez de los
parámetros (por ejemplo mínimo ≤ máximo o media > 0) la comprueba el modelo. Un DistributionDocument
con conversor propio implementa estas reglas; el resto del documento sigue usando el serializador.

## Formatos v1 y v2

Desde el incremento 6 el escritor genera v2. El lector mantiene v1 y v2. V2 exige el array `layout`
(puede estar vacío), con entradas `{nodeId,x,y}` de coordenadas visuales finitas entre 0 y 1.000.000.
Se rechazan identificadores repetidos o ajenos a la red. Se permite guardar posiciones solo de una
parte de los nodos; el editor completa las ausentes. V1 no admite layout y continúa leyéndose
sin pérdida de parámetros. El ejemplo histórico incluido sigue siendo v1 para comprobar compatibilidad.

El ejemplo completo está en `samples/projects/reference.sim.json`. La envoltura tiene:

| Campo | Contenido |
|---|---|
| format | Literal exacto `simulador-project`. |
| version | Entero 1, 2 o 3; el escritor genera 3. |
| name | Nombre no vacío del proyecto, Unicode. |
| run | horizon, seed, maxEventsAtSameTime, maxTransfersAtSameTime. |
| nodes | Array ordenado de nodos y su configuración. |

Los tiempos y el horizonte están en segundos. Horizon admite cero y debe ser finito/no negativo;
los límites son enteros positivos y seed es un entero con signo. Las cantidades de fuente son
enteros de 64 bits. Los identificadores se conservan exactamente y se comparan ordinalmente.

Cada nodo tiene id y kind. Los valores de kind son `source`, `queue`, `processor`, `sink`.
Cada fuente/cola/procesador lleva su configuración con el mismo nombre y routing. Una salida
solo lleva id/kind. Configuraciones ajenas al tipo deben estar ausentes o ser null.

- Source: firstArrivalTime, arrivalInterval, count, priority. arrivalInterval es una distribución.
- Queue: capacity y discipline; capacity=null significa ilimitada y se escribe explícitamente.
  Capacidad finita positiva; discipline es `fifo` o `priority`.
- Processor: processingTime, una distribución.
- Routing: rule y routes. rule es `fixed`, `roundRobin`, `shortestQueue` o `weighted`.
  Cada ruta lleva targetId y weight, preservados en su orden.

Las propiedades distinguen mayúsculas y minúsculas. Los valores enumerados son los literales
exactos anteriores: se rechazan enteros, cadenas numéricas, nombres combinados y variantes de
capitalización. Un conversor explícito evita la interpretación permisiva de enums de .NET.

Se escribe UTF-8 indentado y se acepta UTF-8 con BOM. El orden de propiedades no afecta la lectura,
pero el de nodos/rutas sí tiene significado. Se rechazan propiedades duplicadas/desconocidas,
obligatorias ausentes, null no permitido, tipos incorrectos, comentarios y comas finales. La
profundidad máxima del parser es 32; no hay un límite comercial de cantidad de nodos.

El lector valida primero la forma JSON, luego marcador/versión y finalmente la validez del modelo.
Una versión no admitida se rechaza; si su estructura también cambia puede fallar ya en la primera
etapa. No se migra ni se descarta información desconocida silenciosamente. Una evolución del
formato tendrá que incorporar un lector/migración explícitos y sus pruebas.

## Capas y contratos

- Model/Engine permanecen independientes de archivos y JSON, sin cambios en este incremento.
- Application define SimulationProject, RunSettings, IProjectStore, ProjectFormatException y
  ProjectService. Este último abre/guarda mediante el contrato y crea corridas con los parámetros.
- Infrastructure implementa el codec JSON y el almacén de archivos. Los tipos de documento y su
  mapeador están separados del dominio; el archivo no contiene nombres CLR, `$type` ni estado interno.
- La consola y Desktop componen los módulos sobre Application, manteniendo esa separación.

JsonProjectCodec trabaja con streams del llamador y los deja abiertos. WriteAsync escribe desde
la posición actual; el llamador controla truncado y flush. ReadAsync puede consumir bytes antes de
fallar. El codec evita crear una cadena gigante con todo el archivo; aun así, la definición y los
tipos temporales de documento requieren memoria O(nodos + rutas). La lectura valida completamente
antes de devolver un proyecto. Los codecs y el almacén no contienen una corrida activa.

## Integridad y cancelación

JsonProjectStore resuelve la ruta una vez y requiere que la carpeta padre exista. Crea un temporal
único en esa misma carpeta con CreateNew, valida/serializa, vacía buffers y solicita Flush(true).
Cierra el archivo y confirma mediante renombrado con reemplazo, sin truncar el destino en el sitio.
Un error previo conserva la versión anterior. Se limpia únicamente el temporal que esta operación
consiguió crear; una denegación de limpieza del sistema puede dejar ese temporal, sin ocultar el
error original. Las garantías finales del renombrado y su durabilidad dependen del sistema de archivos.

La cancelación es cooperativa: se comprueba antes de E/S, durante serialización/mapeo y justo antes
del commit. Después de ese último punto el guardado puede completarse. El flush final a disco es
síncrono; el futuro host de escritorio deberá ejecutar estas operaciones fuera del hilo visual.
El lector permite compartir borrado para que un renombrado pueda conservar una lectura consistente
del archivo anterior. En guardados concurrentes al mismo destino, el último commit válido gana;
no hay control de revisiones o fusión de cambios.

ProjectFormatException diferencia InvalidJson, UnsupportedVersion e InvalidProject, con JsonPath
cuando está disponible. IOException, UnauthorizedAccessException y cancelación mantienen su tipo;
no se disfrazan de proyecto corrupto. Guardar un objeto inválido desde código produce un error de
argumento. Las pruebas comprueban que se conserva el archivo anterior ante validación fallida,
cancelación previa y reemplazo denegado por un bloqueo de Windows.

## Evidencia y alcance

Se verifican las cuatro políticas, parámetros y orden, Unicode/BOM, reserialización determinista,
resultados completos antes/después de guardar, rechazo estricto de formas anidadas, E/S fallida y
cancelación durante lectura/escritura sin cerrar streams del llamador. Un modelo de 2.002 nodos
se guarda, se abre y completa una entidad. Los tests usan carpetas únicas y limpieza acotada.

El ejemplo guardado describe una simulación nueva. Checkpoints, entidades activas, resultados,
historiales y posiciones del futuro editor se incorporarán como capacidades separadas cuando
corresponda; no se infieren al abrir este formato. El siguiente incremento es el primer editor 2D.

Referencias de API: [opciones JSON estrictas y duplicados de .NET 10](https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-10/libraries)
y [Flush a disco](https://learn.microsoft.com/en-us/dotnet/api/system.io.filestream.flush).

## Archivos de biblioteca de objetos

Cada archivo `.simcelda` contiene un objeto JSON con `format` igual a `simulador-celda` y `version` igual a 1. El campo `nodeVersion` identifica la versión mínima del formato de proyecto que conserva los ajustes de sus nodos. Los campos `nodes` y `layout` usan las representaciones del proyecto. Hay una posición relativa en metros por objeto, con origen en el mínimo X e Y de la selección.

La celda admite conexiones de flujo abiertas en el límite de la selección. Los recursos y los objetos a los que se refieren sus ajustes o expresiones deben pertenecer a la misma celda. Al insertar se asignan identificadores nuevos y se traducen las referencias. El proyecto guarda las copias como objetos normales. La escritura del archivo de biblioteca usa un temporal en la misma carpeta y un reemplazo atómico.
