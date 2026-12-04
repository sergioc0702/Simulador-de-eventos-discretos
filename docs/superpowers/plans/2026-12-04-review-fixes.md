# Correcciones de la revisión — plan de implementación

> **Para agentes:** sigue `AGENTS.md`. Ejecuta las tareas en orden y marca cada paso `- [x]` al
> terminarlo.

**Objetivo:** guardar en git el trabajo pendiente (incrementos 31 a 33) y corregir los seis hallazgos
de la revisión del 2026-12-04.

**Arquitectura:** son correcciones pequeñas en `EditorDocument` (Application) y en los view models de
parámetros, variantes y escenarios (Desktop). No cambia el formato de archivo.

**Tecnología:** .NET 10, WPF y xUnit, como el resto.

**Diseño:** no tiene especificación aparte. Cada hallazgo y su corrección esperada se describen en su
tarea.

## Restricciones globales

- Verify en verde antes de cada commit.
- Mensajes al usuario en español, con el formato de comillas «…» que usa el resto de la aplicación.
- No cambia la versión del archivo de proyecto (v5 a v8 siguen igual).

## Puntos a vigilar en la revisión

- Cambiar el nombre de una variante solo en mayúsculas («lenta» → «Lenta») también renombra su fila
  en la comparación. Esto se prueba en la tarea 3.
- Una máquina sin petición de operarios, o con una petición a un grupo sin parámetro, se puede
  editar sin que intervengan las variantes. Se prueba en la tarea 2.
- Deshacer el cambio de nombre de una variante no renombra su fila ya guardada en Escenarios. Es una
  limitación aceptada: se documenta en `docs/EDITOR.md` (tarea 5).

---

### Tarea 1: guardar el trabajo pendiente

El árbol de trabajo tiene sin commit los incrementos 31 (edición rápida), 32 (parámetros) y
33 (variantes). Solo el 31 tiene entrada en el registro.

**Archivos:**
- Modificar: `docs/DEVELOPMENT.md`, `docs/ROADMAP.md`.

- [x] **Paso 1:** en `docs/DEVELOPMENT.md`, encima de «Incremento 31», añade «Incremento 33: variantes
  del modelo» y «Incremento 32: parámetros del modelo». Cada entrada resume lo que ya dicen
  `docs/EDITOR.md` y `docs/PERSISTENCE.md` (formatos v6, v7 y v8), las decisiones y las pruebas que
  añadió. Cierra con el total de pruebas que da Verify (hoy son 975).
- [x] **Paso 2:** en `docs/ROADMAP.md`, en «Disponible», añade: «Parámetros del modelo (operarios de un
  grupo, velocidad de cinta, tiempo base de máquina) y variantes con valores alternativos, ejecutadas
  una a una y registradas en Escenarios.» En la entrega 9, cambia el pendiente a: «Pendiente:
  experimentos en lote, barridos de parámetros, optimización, series por tipo y exportación a .xlsx.»
- [x] **Paso 3:** ejecuta Verify. Resultado esperado: 0 advertencias, 0 errores, todo correcto.
- [x] **Paso 4:** haz el commit de todo el árbol de trabajo, incluidos `AGENTS.md`, los planes y los
  diseños de `docs/superpowers`.

```powershell
git add -A
git commit -m "feat: parámetros y variantes del modelo y edición más rápida (incrementos 31 a 33)"
```

---

### Tarea 2: las variantes respetan los operarios que piden las máquinas

**Hallazgo:** `SaveVariant` acepta una variante con menos operarios de los que pide una máquina, y
`ReplaceNode` deja subir la petición de una máquina por encima de lo que deja una variante. El error
solo aparece al ejecutar la variante. `SetParameterValue` ya lo comprueba para el valor base.

**Archivos:**
- Modificar: `src/Simulador.Application/Editing/EditorDocument.Parameters.cs`,
  `src/Simulador.Application/Editing/EditorDocument.Variants.cs`,
  `src/Simulador.Application/Editing/EditorDocument.cs` (`ReplaceNode`).
- Pruebas: `tests/Simulador.Application.Tests/ModelScenarioTests.cs`.

**Interfaces:**
- Produce: `private static ProcessorNodeDefinition? MachineNeedingMore(NetworkDefinition network, string poolId, int count)`
  en `EditorDocument.Parameters.cs`. Devuelve la primera máquina, en orden del modelo, cuya
  `Processor.Operators` pide más de `count` operarios de `poolId`, o null si no hay ninguna.

- [x] **Paso 1: escribe las pruebas que fallan.** Añade un ayudante `LineWithOperators()` en
  `ModelScenarioTests`. Debe devolver un `EditorDocument` con una línea entrada → cola → máquina «maquina»
  → salida, un grupo de operarios «op» con 3 operarios, la máquina pidiendo 2 de «op» para procesar y
  el parámetro «Operarios» vinculado a `("op", OperatorCount)`.

```csharp
[Fact]
public void SaveVariantRejectsFewerOperatorsThanAMachineRequests()
{
    var editor = LineWithOperators();
    var error = Assert.Throws<ArgumentException>(() =>
        editor.SaveVariant(null, new ModelScenario("Reducido", new Dictionary<string, double> { ["Operarios"] = 1 })));
    Assert.Contains("«maquina» necesita 2 operarios de «op»", error.Message);
    Assert.Contains("«Reducido»", error.Message);
    Assert.Empty(editor.Current.Variants);
}

[Fact]
public void SaveVariantAcceptsEnoughOperators()
{
    var editor = LineWithOperators();
    editor.SaveVariant(null, new ModelScenario("Justo", new Dictionary<string, double> { ["Operarios"] = 2 }));
    Assert.Single(editor.Current.Variants);
}

[Fact]
public void MachineCannotRequestMoreOperatorsThanAVariantLeaves()
{
    var editor = LineWithOperators();
    editor.SaveVariant(null, new ModelScenario("Justo", new Dictionary<string, double> { ["Operarios"] = 2 }));
    var machine = Machine(editor);
    var greedy = machine with { Processor = machine.Processor with { Operators = machine.Processor.Operators! with { Count = 3 } } };
    var error = Assert.Throws<ArgumentException>(() => editor.ReplaceNode(greedy));
    Assert.Contains("«Justo»", error.Message);
    Assert.Same(machine, Machine(editor));
}

[Fact]
public void MachinesWithoutABoundGroupIgnoreVariants()
{
    var editor = LineWithOperators();
    editor.SaveVariant(null, new ModelScenario("Justo", new Dictionary<string, double> { ["Operarios"] = 2 }));
    editor.RemoveParameter("Operarios");
    var machine = Machine(editor);
    editor.ReplaceNode(machine with { Processor = machine.Processor with { Operators = machine.Processor.Operators! with { Count = 3 } } });
    Assert.Equal(3, (Machine(editor)).Processor.Operators!.Count);
}
```

  Ayudante de las pruebas: `static ProcessorNodeDefinition Machine(EditorDocument editor) => (ProcessorNodeDefinition)editor.Current.Network.Nodes.Single(node => node.Id == "maquina");`

- [x] **Paso 2:** ejecuta
  `dotnet test tests/Simulador.Application.Tests --filter "FullyQualifiedName~ModelScenarioTests"`.
  Lo esperado es que fallen las dos que deben lanzar error: «Assert.Throws() Failure: No exception was thrown».
- [x] **Paso 3: implementa.**
  - `MachineNeedingMore` como se describe arriba. `SetParameterValue` pasa a usarlo y conserva su mensaje actual.
  - `SaveVariant`: después de `variant.ValidateValues(Current)`, revisa cada valor cuyo parámetro sea
    `OperatorCount`. Si `MachineNeedingMore` encuentra una máquina, lanza:
    `$"«{variant.Name}»: «{machine.Id}» necesita {pedidos} operarios de «{poolId}» y la variante deja {valor}."`
  - `ReplaceNode`: si `replacement` es una máquina con `Processor.Operators` = `{PoolId, Count}`, busca
    el parámetro `(PoolId, OperatorCount)`. Para cada variante con un valor para él menor que `Count`, lanza:
    `$"La variante «{variante}» deja {valor} operarios en «{PoolId}» y «{replacement.Id}» pediría {Count}. Cambia primero la variante."`
  - No añadas esta comprobación a `SimulationProject.Validate`: un archivo antiguo con una variante así
    debe seguir abriéndose. Su ejecución ya informa el problema.
- [x] **Paso 4:** repite el comando del paso 2. Resultado esperado: todas pasan.
- [x] **Paso 5:** ejecuta Verify y haz el commit:
  `git commit -am "fix: las variantes respetan los operarios que piden las máquinas"`.

---

### Tarea 3: la comparación sigue a las variantes y respeta la base elegida

**Hallazgos:**
- Al renombrar una variante, su resultado queda con el nombre viejo y la siguiente corrida crea otra fila.
- Ejecutar el modelo base vuelve a ponerlo como referencia, aunque el usuario haya elegido otra.

**Archivos:**
- Modificar: `src/Simulador.Desktop/ViewModels/ScenariosViewModel.cs`,
  `src/Simulador.Desktop/ViewModels/ModelVariantsViewModel.cs`.
- Pruebas: `tests/Simulador.Desktop.Tests/ModelScenarioEditingTests.cs`.

**Interfaces:**
- Produce, en `ScenariosViewModel`:
  - `internal void RenameVariant(string oldName, string newName)`. Las filas cuyo `ModelVariantName`
    sea `oldName` (sin distinguir mayúsculas) pasan a `ModelVariantName = newName`. Si además su `Name`
    era `oldName`, toman `Name = newName`, salvo que otra fila ya se llame así; en ese caso conservan
    su nombre.
  - `internal void DetachVariant(string name)`. La fila conserva su resultado y pasa a
    `ModelVariantName = null`, como un escenario guardado a mano.

- [x] **Paso 1: escribe las pruebas que fallan.** Arma el modelo como en la prueba existente
  `TableSavesRunsAndUpdatesOneComparisonWithoutChangingTheBase`.
  - `RenamingAVariantRenamesItsComparisonRow`: ejecuta «Lenta», renómbrala «Lenta 16» y vuelve a ejecutarla.
    Espera `vm.Scenarios.List` con una sola fila, de nombre «Lenta 16» y `ModelVariantName` «Lenta 16».
  - `CaseOnlyRenameAlsoRenamesTheRow`: «lenta» → «Lenta». Espera la fila «Lenta».
  - `RemovingAVariantKeepsItsResultAsAPlainScenario`: ejecuta «Lenta» y quítala. Espera una fila con
    `ModelVariantName == null`. Después crea y ejecuta otra «Lenta» y espera dos filas, la segunda
    «Lenta · variante».
  - `RerunningTheBaseKeepsTheChosenReference`: ejecuta la base y «Lenta», pon
    `vm.Scenarios.BaseIndex = 1`, ejecuta otra vez la base y espera que `BaseIndex` siga en 1.
- [x] **Paso 2:** ejecuta
  `dotnet test tests/Simulador.Desktop.Tests --filter "FullyQualifiedName~ModelScenarioEditingTests"`.
  Lo esperado es que fallen las cuatro pruebas nuevas.
- [x] **Paso 3: implementa.**
  - `RecordVariant`: asigna `_baseIndex = index` solo cuando la fila del modelo base es nueva.
  - `ModelVariantsViewModel.Save`: cuando el guardado sale bien y `previousName` no es null y difiere
    del nombre nuevo (comparación ordinal), llama a `_owner.Scenarios.RenameVariant(previousName, name)`.
  - `ModelVariantsViewModel.Remove`: si la eliminación sale bien, llama a
    `_owner.Scenarios.DetachVariant(scenario.Name)`.
- [x] **Paso 4:** repite el comando del paso 2. Resultado esperado: todas pasan.
- [x] **Paso 5:** ejecuta Verify y haz el commit:
  `git commit -am "fix: la comparación sigue el nombre de las variantes y respeta la base elegida"`.

---

### Tarea 4: errores propios en la fila del parámetro y borrador de variante estable

**Hallazgos:**
- La fila de un parámetro muestra `_owner.Status` aunque el fallo venga del inspector.
- El borrador de una variante pierde un valor si el parámetro se renombra mientras tanto.

**Archivos:**
- Modificar: `src/Simulador.Desktop/ViewModels/MainViewModel.Parameters.cs`,
  `src/Simulador.Desktop/ViewModels/ModelParametersViewModel.cs`,
  `src/Simulador.Desktop/ViewModels/ModelVariantsViewModel.cs`.
- Pruebas: `tests/Simulador.Desktop.Tests/ModelParameterEditingTests.cs` y
  `ModelScenarioEditingTests.cs`.

**Interfaces:**
- Produce: `internal bool EditProjectFromPanel(Action<EditorDocument> edit, string message, out string? editError)`.
  `editError` es el mensaje de la `ArgumentException` que lanzó `edit`, o null si el fallo fue otro
  (ocupado o inspector inválido). La versión de dos argumentos llama a esta.
- Cambia: `VariantParameterRow(ParameterTarget target, string name, string baseValue, string value)`,
  con `public ParameterTarget Target { get; }`. `ParameterTarget` ya existe en `ModelParametersViewModel.cs`.

- [x] **Paso 1: escribe las pruebas que fallan.**
  - `ParameterRowIgnoresInspectorErrors`: con el parámetro «Ciclo» expuesto sobre «maquina» y
    «maquina» seleccionada, pon `vm.Inspector.MachineCapacity = "abc"`. Pon `DraftValue = "12"` en la
    fila y ejecuta `ApplyCommand`. Espera `Error == ""` y `GetParameterValue("Ciclo")` sin cambios.
  - `ParameterRowShowsItsOwnError`: `DraftValue = "-1"` y Aplicar. Espera que `Error` contenga
    «mayor o igual a cero».
  - `VariantDraftSurvivesParameterRename`: en Variantes, escribe el nombre «Lenta» y el valor «20» en la
    fila de «Ciclo», sin guardar. En Parámetros, cambia el nombre a «Tiempo ciclo» con
    `EditName` + `SaveDetailsCommand`. Espera que la única fila de Variantes se llame «Tiempo ciclo»
    y valga «20», y que `HasDraft` siga en true.
- [x] **Paso 2:** ejecuta las dos clases de prueba con `--filter`. Lo esperado es que fallen las tres nuevas.
- [x] **Paso 3: implementa.** `ParameterItem.Apply` usa la sobrecarga con `out editError` y pone
  `Error = editError ?? ""`. `ModelVariantsViewModel.Refresh` guarda el borrador por
  `ParameterTarget` en lugar de por nombre, y `SetRows` lo recupera por `Target`.
- [x] **Paso 4:** repite el paso 2. Resultado esperado: todas pasan.
- [x] **Paso 5:** ejecuta Verify y haz el commit:
  `git commit -am "fix: mensajes propios en la fila del parámetro y borrador de variante estable"`.

---

### Tarea 5: documentar y subir

**Archivos:** `docs/EDITOR.md`, `docs/DEVELOPMENT.md`.

- [x] **Paso 1:** en `docs/EDITOR.md`, sección «Variantes del modelo», añade:
  - Renombrar una variante renombra su resultado en Escenarios.
  - Quitar una variante conserva su resultado como escenario guardado.
  - Deshacer un cambio de nombre no renombra el resultado ya guardado.
- [x] **Paso 2:** en `docs/DEVELOPMENT.md`, añade al final del incremento 33 la lista «Correcciones
  de la revisión» con una línea por hallazgo y el nuevo total de pruebas.
- [x] **Paso 3:** ejecuta Verify y haz el commit:
  `git commit -am "docs: correcciones de la revisión de parámetros y variantes"`.
- [x] **Paso 4:** ejecuta `git push origin main`.

## Notas de ejecución

- Tarea 4: el caso de error propio de la fila ya pasaba. Se mantuvo como regresión y se observó
  el fallo en el caso de error del inspector y en los dos borradores renombrados. Para una variante
  seleccionada, al renombrar un parámetro cambia su instancia guardada. Se conserva el borrador
  cuando los valores guardados siguen iguales por elemento y propiedad.
