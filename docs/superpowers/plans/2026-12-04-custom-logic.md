# Lógica propia — plan de implementación

> **Para agentes:** sigue `AGENTS.md`. Ejecuta las tareas en orden y marca cada paso `- [x]` al
> terminarlo.

**Objetivo:** configurar etiquetas, expresiones y disparadores en la planta con resultados
reproducibles y con mensajes de error en español.

**Arquitectura:** Model analiza el texto y valida referencias. Engine evalúa los árboles en la
corrida con estado y azar propios. Infrastructure guarda el texto original. Desktop edita
las definiciones por el historial existente y muestra el estado publicado por Engine.

**Tecnología:** .NET 10, WPF y xUnit. Sin paquetes nuevos.

**Diseño:** `docs/superpowers/specs/2026-12-04-custom-logic-design.md` (léelo antes de empezar).

## Restricciones globales

- Máximo de 20 acciones por lista. Se ejecutan en orden y antes de elegir destino.
- Los resultados y errores son reproducibles. Los modelos existentes conservan sus flujos y valores.
- La versión v9 solo se usa si el proyecto contiene lógica propia.
- En cada tarea ejecuta primero las pruebas nuevas en rojo, luego en verde, y finalmente Verify.
  Haz un commit en español por tarea. Publica el conjunto después de la tarea 8.

### Tarea 1: analizar el lenguaje

**Archivos:** `src/Simulador.Model/Expressions/` y `tests/Simulador.Engine.Tests/ExpressionTests.cs`.

- [x] **Paso 1:** prueba precedencia, comparación, referencias, palabras reservadas, separadores
  decimales, aridad y columna de un error. Confirma el rojo.
- [x] **Paso 2:** implementa el árbol inmutable y el analizador. Conserva el texto del usuario.
- [x] **Paso 3:** confirma el verde, ejecuta Verify y haz el commit.

### Tarea 2: evaluar expresiones y mantener las etiquetas

**Archivos:** `FlowNodeDefinition.cs`, `NetworkDefinition.cs`, Engine y pruebas de motor.

- [x] **Paso 1:** prueba evaluación, cortocircuito, etiquetas por corrida, ausencia de un atributo,
  errores no finitos y azar reproducible. Confirma el rojo.
- [x] **Paso 2:** modela las etiquetas, valida referencias y enlaza los árboles al crear la corrida.
  Publica las etiquetas en una instantánea. Usa el flujo de propósito Expresión.
- [x] **Paso 3:** confirma el verde, ejecuta Verify y haz el commit.

### Tarea 3: ejecutar los disparadores

**Archivos:** Model, `Engine/Flow/` y pruebas de motor de flujo y disparadores.

- [x] **Paso 1:** prueba orden, entrada, salida antes del enrutamiento, contrapresión, cambios de
  tipo y un error con nodo, disparador y tiempo. Confirma el rojo.
- [x] **Paso 2:** integra los disparadores en los puntos de entrada y preparación de salida de los
  distintos estados; conserva la ruta rápida de los casos sin acciones.
- [x] **Paso 3:** confirma el verde, ejecuta Verify y haz el commit.

### Tarea 4: habilitar las expresiones en rutas

**Archivos:** `RoutingDefinition.cs`, `NetworkDefinition.cs`, `RoutingState.cs`, editor de rutas y pruebas.

- [x] **Paso 1:** prueba expresiones compuestas y que las rutas previas conservan su resultado.
  Confirma el rojo.
- [x] **Paso 2:** habilita expresiones en el motor y acepta su texto en la edición de rutas.
- [x] **Paso 3:** confirma el verde, ejecuta Verify y haz el commit.

### Tarea 5: calcular la duración de máquina por expresión

**Archivos:** `Distribution.cs`, `NetworkDefinition.cs`, `ProcessorState.cs` y pruebas.

- [x] **Paso 1:** prueba duración dependiente de una pieza, azar por semilla y fallo por valor
  negativo o no finito. Confirma el rojo.
- [x] **Paso 2:** añade la distribución de expresión solo al tiempo de proceso y usa el árbol ligado.
- [x] **Paso 3:** confirma el verde, ejecuta Verify y haz el commit.

### Tarea 6: guardar y abrir la versión 9

**Archivos:** `Infrastructure/Projects/` y `tests/Simulador.Persistence.Tests/`.

- [x] **Paso 1:** prueba ida y vuelta de etiquetas, disparadores, duración y rutas. Comprueba la
  regresión de escritura mínima y lectura v1–v8. Confirma el rojo.
- [x] **Paso 2:** mapea los campos del diseño y conserva sus textos y las versiones anteriores.
- [x] **Paso 3:** confirma el verde, ejecuta Verify y haz el commit.

### Tarea 7: editar lógica propia desde el inspector

**Archivos:** `Desktop/ViewModels/`, vista del inspector y `tests/Simulador.Desktop.Tests/`.

- [x] **Paso 1:** prueba etiquetas, mensajes de disparadores, deshacer, distribución de expresión
  solo en máquinas y lectura del valor en pausa. Confirma el rojo.
- [x] **Paso 2:** añade las secciones en español y usa el mismo flujo de edición de definiciones.
  Muestra cada error con su línea y columna. Muestra el valor actual durante la pausa.
- [x] **Paso 3:** confirma el verde, ejecuta Verify y haz el commit.

### Tarea 8: medir, documentar y subir

- [x] **Paso 1:** compara las medianas de L1 contra la revisión anterior en la misma sesión.
  Si la caída supera 3 %, aísla el costo, ajusta y repite la medición.
- [x] **Paso 2:** actualiza `EDITOR.md`, `PERSISTENCE.md`, `DEVELOPMENT.md` y `ROADMAP.md` con el
  lenguaje, la versión, la medición y el total de pruebas.
- [x] **Paso 3:** ejecuta Verify, haz el commit y ejecuta `git push origin main`.

## Notas de ejecución

- Tarea 3: el motor fija los destinos de algunas rutas cuando entra la pieza. Cuando hay
  «Antes de salir» se difiere esa decisión y se conserva por pieza al encontrar un bloqueo.
  La salida ejecuta «Al entrar» en el sumidero. Allí no hay envío que dispare «Antes de salir».
- Tarea 4: «pieza.tipo» tiene dos sentidos en el diseño si un archivo antiguo daba a la pieza el
  atributo «tipo». «pieza.tipo» indica el tipo y «pieza.atributo.tipo» lee ese atributo antiguo.
  Las condiciones antiguas conservan su representación y su resultado.
- Tarea 4: «peso > diez» es sintácticamente válido si «diez» es un atributo. La prueba existente
  ahora comprueba que se informa el atributo ausente en lugar de exigir un número en esa posición.

- Tarea 7: el modo Ejecutar ya ocupa la planta completa. En pausa se muestra un inspector de
  solo lectura sobre la planta para las etiquetas del elemento seleccionado. La edición queda en
  Construir y sigue el historial existente.
- Tarea 8: la primera medición cayó un 4,66 %. La salida del JIT mostró que Accept y
  DrainTransfers crecieron al integrar los disparadores. La misma rutina de transferencia se
  especializa para omitir la lógica propia en modelos que no la usan. L1 cayó un 1,55 % en la
  comparación final de 15 pares.
- Tarea 8: dos pruebas de regresión añadidas cubren un atributo heredado no finito y una cadena
  de operadores demasiado larga para evaluarse de forma segura.
