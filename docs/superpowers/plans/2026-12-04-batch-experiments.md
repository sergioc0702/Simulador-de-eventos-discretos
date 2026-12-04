# Experimentos en lote — plan de implementación

> **Para agentes:** sigue `AGENTS.md`. Ejecuta las tareas en orden y marca cada paso `- [x]` al
> terminarlo.

**Objetivo:** ejecutar el modelo base y todas las variantes en un solo lote, generar variantes por
barrido de un parámetro y comparar los resultados con una gráfica que señala el mejor escenario.

**Arquitectura:**
- En Application, `VariantBatch` corre las variantes una tras otra con `ProjectRunner`.
- `EditorDocument.GenerateSweep` crea las variantes del barrido en un solo paso de historial.
- `ScenarioComparison.Best` elige el mejor escenario según la dirección de cada medida.
- En Desktop se añaden los botones, la sección Barrido y el control `ScenarioChart`.

**Tecnología:** .NET 10, WPF y xUnit. Sin paquetes nuevos.

**Diseño:** `docs/superpowers/specs/2026-12-04-batch-experiments-design.md` (léelo antes de empezar).

## Restricciones globales

- Hasta 20 valores por barrido (`EditorDocument.MaxSweepValues = 20`).
- Escenarios guarda hasta 30 resultados (`ScenariosViewModel.Limit = 30`).
- Nombre de cada variante del barrido: `$"{parámetro} = {valor.ToString("G", CultureInfo.InvariantCulture)}"`.
- Tolerancia del último valor del barrido: `1e-9 * Math.Max(1, Math.Abs(hasta))`.
- Nombre del modelo base en todo el lote: `ModelScenario.BaseName` («Modelo base»).
- Sin cambio de formato de archivo.

## Puntos a vigilar en la revisión

- Un lote cancelado antes de terminar la primera réplica de una variante no debe registrar esa variante
  vacía en Escenarios. Se prueba en la tarea 3.
- Un barrido con paso que no cae justo en *hasta* (2 a 5 con paso 2) da 2 y 4, sin pasarse. Se prueba
  en la tarea 2.
- Ejecutar todas sin variantes guardadas corre solo el modelo base y no falla. Se prueba en la tarea 4.
- Volver a ejecutar el lote actualiza las filas existentes y no duplica. Se prueba en la tarea 4.
- *Desde*, *hasta* o *paso* vacíos o con letras dan un mensaje en la sección Barrido y no crean nada.
  Se prueba en la tarea 5.

---

### Tarea 1: mejor escenario según la medida

**Archivos:**
- Modificar: `src/Simulador.Application/Analysis/ScenarioComparison.cs`.
- Pruebas: `tests/Simulador.Application.Tests/ScenarioComparisonTests.cs`.

**Interfaces:**
- Produce: `public bool? HigherIsBetter` en `ScenarioMeasure`. Vale true para `OutputsPerHour`; false
  para `WorkInProcess`, `WaitingTime` y `TimeInSystem`; null para `Utilization` y `Content`.
- Produce: `public static Scenario? Best(IReadOnlyList<Scenario> scenarios, ScenarioMeasure measure)`.
  Devuelve el escenario con la mejor media (`EstimateOf(...).Mean`) según `HigherIsBetter`. Ignora
  las medias NaN. En caso de empate gana el primero de la lista. Devuelve null si `HigherIsBetter` es
  null o si ninguna media es finita.

- [x] **Paso 1: escribe las pruebas que fallan.** Arma `ExperimentResult` sintéticos con el mismo
  patrón que ya usa `ScenarioComparisonTests`.
  - `BestPicksTheHighestOutputs`: tres escenarios con salidas por hora medias 10, 14 y 12. Espera el de 14.
  - `BestPicksTheLowestWaiting`: esperas medias 30, 20 y 25. Espera el de 20.
  - `BestIsNullWithoutDirection`: medida `Utilization` → null.
  - `BestSkipsScenariosWithoutTheMeasure`: un escenario con media NaN y otro finito. Espera el finito.
- [x] **Paso 2:** ejecuta `dotnet test tests/Simulador.Application.Tests --filter "FullyQualifiedName~ScenarioComparisonTests"`.
  Lo esperado: no compila porque `Best` no existe.
- [x] **Paso 3:** implementa `HigherIsBetter` y `Best`.
- [x] **Paso 4:** repite el paso 2. Resultado esperado: todo pasa.
- [x] **Paso 5:** ejecuta Verify y haz el commit: `git commit -am "feat: mejor escenario según la dirección de la medida"`.

---

### Tarea 2: barrido de un parámetro

**Archivos:**
- Modificar: `src/Simulador.Application/Editing/EditorDocument.Variants.cs`.
- Pruebas: `tests/Simulador.Application.Tests/ModelScenarioTests.cs` (usa su ayudante `Line()`, con
  «Ciclo» = 4).

**Interfaces:**
- Produce: `public const int MaxSweepValues = 20;` en `EditorDocument`.
- Produce: `public IReadOnlyList<string> GenerateSweep(string parameterName, double from, double to, double step)`.
  Crea las variantes en una sola `VariantsChange` y devuelve sus nombres en orden.
- Errores, como `ArgumentException` sin crear nada:
  - `from`, `to` o `step` no finitos.
  - `step <= 0`: «El paso debe ser mayor que cero.»
  - `from > to`: «"Desde" debe ser menor o igual que "hasta".»
  - Más de 20 valores: «El barrido daría {n} variantes; el máximo es 20. Aumenta el paso o acorta el
    rango.»
  - Un nombre ya existente: «Ya existe una variante llamada «{nombre}».»
  - Un valor inválido para el parámetro o con menos operarios de los que pide una máquina: el mensaje
    de esa validación, la misma que usa `SaveVariant`.

- [x] **Paso 1: escribe las pruebas que fallan.**

```csharp
[Fact]
public void SweepCreatesOneVariantPerValueIncludingBothEnds()
{
    var editor = Line();
    var names = editor.GenerateSweep("Ciclo", 2, 4, 1);
    Assert.Equal(["Ciclo = 2", "Ciclo = 3", "Ciclo = 4"], names);
    Assert.Equal([2d, 3d, 4d], editor.Current.Variants.Select(v => v.Values["Ciclo"]));
}

[Fact]
public void SweepWithDecimalStepEndsExactlyAtTheLimit()
{
    var editor = Line();
    Assert.Equal(["Ciclo = 0.1", "Ciclo = 0.2", "Ciclo = 0.3"], editor.GenerateSweep("Ciclo", 0.1, 0.3, 0.1));
    Assert.Equal(0.3, editor.Current.Variants[^1].Values["Ciclo"]);
}

[Fact]
public void SweepNeverPassesTheLimit()
{
    var editor = Line();
    Assert.Equal(["Ciclo = 2", "Ciclo = 4"], editor.GenerateSweep("Ciclo", 2, 5, 2));
}

[Fact]
public void SweepIsOneUndoStep()
{
    var editor = Line();
    editor.GenerateSweep("Ciclo", 2, 4, 1);
    editor.Undo();
    Assert.Empty(editor.Current.Variants);
}

[Fact]
public void SweepRejectsTooManyValuesAndExistingNamesWithoutCreatingAny()
{
    var editor = Line();
    Assert.Contains("máximo es 20", Assert.Throws<ArgumentException>(() => editor.GenerateSweep("Ciclo", 1, 21, 1)).Message);
    editor.SaveVariant(null, new ModelScenario("Ciclo = 3", new Dictionary<string, double> { ["Ciclo"] = 3 }));
    Assert.Throws<ArgumentException>(() => editor.GenerateSweep("Ciclo", 2, 4, 1));
    Assert.Single(editor.Current.Variants);
}
```

- [x] **Paso 2:** ejecuta las pruebas de `ModelScenarioTests`. Lo esperado: no compila porque
  `GenerateSweep` no existe.
- [x] **Paso 3:** implementa con `value = from + k * step` para `k = 0, 1, …`, y la tolerancia y el
  ajuste a `to` de las restricciones globales. Reutiliza la validación de `SaveVariant` (valores y
  operarios) en un método privado común.
- [x] **Paso 4:** repite el paso 2. Resultado esperado: todo pasa.
- [x] **Paso 5:** ejecuta Verify y haz el commit: `git commit -am "feat: barrido de un parámetro que genera variantes"`.

---

### Tarea 3: ejecutor de lotes

**Archivos:**
- Crear: `src/Simulador.Application/Execution/VariantBatch.cs`.
- Pruebas: `tests/Simulador.Application.Tests/VariantBatchTests.cs`.

**Interfaces:**
- Produce:

```csharp
public sealed record BatchItem(string Name, ExecutionResult Result);
public sealed record BatchProgress(int Index, int Count, string Name);   // Index 1-based: the one starting
public enum BatchStatus { Completed, Cancelled, Faulted }
public sealed record BatchResult(BatchStatus Status, IReadOnlyList<BatchItem> Items, string? Error = null);

public static class VariantBatch
{
    public static Task<BatchResult> RunAsync(SimulationProject project, IProgress<BatchProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
```

- Comportamiento:
  - El orden es el modelo base (`project with { Variants = [] }`) y luego `project.Variants` en orden.
  - Primero materializa y valida todo con `Materialize` y `Validate`. Si algo falla, devuelve `Faulted`
    sin `Items` y con `Error = $"«{nombre}»: {mensaje}"`.
  - Después ejecuta cada una con `new ProjectRunner().RunAsync`.
  - Si una corrida termina `Faulted`, la añade y devuelve `Faulted` con su error.
  - Si termina `Cancelled`, la añade solo si su `Experiment` tiene al menos una réplica, y devuelve
    `Cancelled`.
  - Si se cancela entre variantes, devuelve `Cancelled` con las terminadas.
  - Una corrida `Stalled` cuenta como terminada.

- [x] **Paso 1: escribe las pruebas que fallan.** Usa un `IProgress` síncrono propio, no `Progress<T>`,
  que depende del contexto de sincronización.
  - `RunsTheBaseThenEveryVariantInOrder`: con «Lenta» (Ciclo = 16) y «Rápida» (Ciclo = 2), espera
    nombres `[Modelo base, Lenta, Rápida]` y estado `Completed`. Con el horizonte de `Line()`, el
    modelo base termina 4 piezas y «Lenta» 2, como en la prueba existente
    `VariantRunsWithOverridesWhileUnspecifiedValuesFollowTheBase`.
  - `BatchResultsMatchSingleRuns`: el `Summary.ThroughputPerHour.Mean` de «Lenta» en el lote es igual
    al de `ProjectRunner` sobre `Materialize` por separado.
  - `InvalidVariantStopsBeforeRunningAnything`: crea el proyecto con
    `with { Variants = [new ModelScenario("Rota", { ["Ciclo"] = -1 })] }`, saltándote el editor. Espera
    `Faulted`, `Items` vacío y `Error` que contenga «Rota».
  - `CancellationKeepsFinishedVariants`: cancela el token cuando el progreso informa `Index == 2`.
    Espera `Cancelled`, `Items[0].Name == "Modelo base"`, ninguna `Rápida` y que cada ítem tenga
    `Result.Experiment!.Replications.Count >= 1`.
- [x] **Paso 2:** ejecuta `dotnet test tests/Simulador.Application.Tests --filter "FullyQualifiedName~VariantBatchTests"`.
  Lo esperado: no compila.
- [x] **Paso 3:** implementa `VariantBatch`.
- [x] **Paso 4:** repite el paso 2. Resultado esperado: todo pasa.
- [x] **Paso 5:** ejecuta Verify y haz el commit: `git commit -am "feat: ejecutor de lotes de variantes"`.

---

### Tarea 4: «Ejecutar todas» en la interfaz

**Archivos:**
- Modificar: `src/Simulador.Desktop/ViewModels/MainViewModel.Variants.cs`,
  `ModelVariantsViewModel.cs`, `ScenariosViewModel.cs` (`Limit = 30` y el tooltip «hasta 10» de
  `MainWindow.xaml` pasa a «hasta 30»), `src/Simulador.Desktop/Controls/ModelVariantsPanel.xaml`,
  `MainWindow.xaml` (`x:Name="ScenariosTab"` en la pestaña Escenarios) y `MainWindow.xaml.cs`.
- Pruebas: `tests/Simulador.Desktop.Tests/ModelScenarioEditingTests.cs`.

**Interfaces:**
- Consume: `VariantBatch.RunAsync` (tarea 3) y `ScenariosViewModel.RecordVariant` (existente).
- Produce:
  - `internal int NewRowsFor(IEnumerable<string> variantNames)` en `ScenariosViewModel`: cuántos nombres
    no tienen todavía fila con ese `ModelVariantName`.
  - `internal async Task RunAllVariantsAsync()` en `MainViewModel`.
  - `internal event Action? ScenariosRequested;` en `MainViewModel`. `MainWindow` lo atiende poniendo
    `ResultTabs.SelectedItem = ScenariosTab`.
  - `public ICommand RunAllCommand` en `ModelVariantsViewModel`. Se puede ejecutar si
    `!owner.IsBusy && CanChooseVariant`.
- Comportamiento de `RunAllVariantsAsync`, en este orden:
  1. `Prepare()`. Si falla, termina.
  2. Si `Scenarios.NewRowsFor(nombres) > Limit - List.Count`, informa: «Ejecutar todas necesita
     {n} filas nuevas en Escenarios y quedan {libres}. Quita resultados o variantes.» y termina.
  3. Pone `IsBusy` e `IsRunning` como `RunVariantAsync` y usa el mismo `_runCancellation`, para que el
     botón Detener existente cancele el lote.
  4. Durante el lote, informa «Variante {i} de {n}: «{nombre}»…».
  5. Al terminar registra cada `Item` con `RecordVariant` y muestra el resultado del último ítem con
     `ShowResult`. Después `ShowMode(EditorMode.Analyze)` y `ScenariosRequested`.
  6. Mensaje final según el estado: «Lote terminado: {k} resultados en Escenarios.», «Lote cancelado:
     {k} resultados en Escenarios.» o «Lote detenido: {error}».

- [x] **Paso 1: escribe las pruebas que fallan.**
  - `RunAllRecordsTheBaseAndEveryVariant`: con dos variantes, `await vm.RunAllVariantsAsync()`. Espera
    `Scenarios.List` con los nombres `[Modelo base, Lenta, Rápida]` y `vm.Mode == EditorMode.Analyze`.
  - `RunAllTwiceUpdatesInsteadOfDuplicating`: ejecútalo dos veces y espera 3 filas.
  - `RunAllWithoutVariantsRunsOnlyTheBase`: espera 1 fila.
  - `RunAllRefusesWhenTheComparisonWouldOverflow`: genera 30 variantes con dos barridos de «Ciclo»
    (tarea 2): del 1 al 20 y del 21 al 30, ambos con paso 1. Con la base serían 31 filas. Espera 0
    filas y que `vm.Status` contenga «filas nuevas».
- [x] **Paso 2:** ejecuta las pruebas de `ModelScenarioEditingTests`. Lo esperado: no compila.
- [x] **Paso 3:** implementa. Pon el botón **Ejecutar todas** junto a «Ejecutar variante» en
  `ModelVariantsPanel.xaml`.
- [x] **Paso 4:** repite el paso 2. Resultado esperado: todo pasa.
- [x] **Paso 5:** ejecuta Verify y haz el commit: `git commit -am "feat: ejecutar el modelo base y todas las variantes en un lote"`.

---

### Tarea 5: sección Barrido en el panel de variantes

**Archivos:**
- Modificar: `src/Simulador.Desktop/ViewModels/ModelVariantsViewModel.cs` y
  `src/Simulador.Desktop/Controls/ModelVariantsPanel.xaml`.
- Pruebas: `tests/Simulador.Desktop.Tests/ModelScenarioEditingTests.cs`.

**Interfaces:**
- Consume: `EditorDocument.GenerateSweep` (tarea 2) mediante `_owner.EditProjectFromPanel`.
- Produce, en `ModelVariantsViewModel`:
  - `public IReadOnlyList<string> SweepParameters` (nombres de los parámetros del proyecto).
  - `public string? SweepParameter`.
  - `public string SweepFrom`, `SweepTo`, `SweepStep` (texto).
  - `public string SweepError`.
  - `public ICommand GenerateCommand`. Se puede ejecutar si `!owner.IsBusy && CanChooseVariant &&
    SweepParameter is not null`.
- Comportamiento:
  - Los números se leen con `EditorNumber.Time`, que acepta coma o punto. Un error de lectura o del
    editor se muestra en `SweepError` y no crea nada.
  - Si sale bien, informa «{n} variantes creadas.», limpia `SweepError` y selecciona la primera variante
    creada.

- [x] **Paso 1: escribe las pruebas que fallan.**
  - `GenerateCreatesVariantsFromThePanel`: elige «Ciclo», escribe *desde* «2», *hasta* «4», *paso*
    «1» y pulsa Generar. Espera 3 variantes, `Selected.Name == "Ciclo = 2"` y `SweepError == ""`.
  - `GenerateWithBadTextShowsAnErrorAndCreatesNothing`: *paso* «abc». Espera 0 variantes y
    `SweepError` no vacío.
  - `GenerateAcceptsDecimalComma`: *desde* «0,5», *hasta* «1», *paso* «0,5». Espera 2 variantes.
- [x] **Paso 2:** ejecuta las pruebas. Lo esperado: no compila.
- [x] **Paso 3:** implementa la sección **Barrido** debajo de la tabla de variantes: combo de
  parámetro, tres cajas («Desde», «Hasta», «Paso»), el botón **Generar variantes** y el error en rojo
  debajo. Usa los estilos existentes del panel.
- [x] **Paso 4:** repite el paso 2. Resultado esperado: todo pasa.
- [x] **Paso 5:** ejecuta Verify y haz el commit: `git commit -am "feat: generar variantes por barrido desde el panel"`.

---

### Tarea 6: gráfica de escenarios y mejor escenario

**Archivos:**
- Crear: `src/Simulador.Desktop/Controls/ScenarioChart.cs`.
- Modificar: `src/Simulador.Desktop/ViewModels/ScenariosViewModel.cs` y `MainWindow.xaml` (pestaña
  Escenarios: la gráfica a la derecha de la tabla o debajo, con su selector de medida).
- Pruebas: `tests/Simulador.Desktop.Tests/ScenarioChartTests.cs`.

**Interfaces:**
- Consume: `ScenarioComparison.Measures`, `EstimateOf`, `Compare` y `Best` (tarea 1).
- Produce:
  - `public sealed record ScenarioPoint(string Name, double Mean, double HalfWidth, bool IsBase);` en
    `Controls/ScenarioChart.cs`.
  - `ScenarioChart : FrameworkElement`, con la propiedad de dependencia `Points`
    (`IReadOnlyList<ScenarioPoint>`) y la propiedad `IsPercent`. Dibuja en `OnRender` como `SeriesChart`.
  - En `ScenariosViewModel`:
    - `public IReadOnlyList<ScenarioMeasure> ChartOptions`: las medidas de planta y de elementos.
    - `public ScenarioMeasure? ChartMeasure`: por defecto «Salidas por hora».
    - `public IReadOnlyList<ScenarioPoint> ChartPoints`.
    - `public string BestText`.
- Texto de `BestText`:
  - Sin dirección o sin escenarios: «».
  - Si el mejor es la base: «Mejor en {medida}: «{base}», la base.»
  - Si no: «Mejor en {medida}: «{nombre}», {signo}{diferencia} {unidad} frente a la base ({clara|no
    clara}).». Usa `Compare` y el formato numérico que ya usan las celdas de la tabla.

- [ ] **Paso 1: escribe las pruebas que fallan.**
  - `ChartHasOnePointPerScenarioAndMarksTheBase`: tres escenarios guardados y base en el índice 1.
    Espera 3 puntos y solo `Points[1].IsBase`.
  - `ChartFollowsTheChosenMeasure`: cambia `ChartMeasure` a «Espera media» y espera las medias de espera.
  - `BestTextNamesTheBestScenario`: un escenario claramente mejor en salidas por hora. Espera que el
    texto contenga su nombre y «(clara)».
  - `BestTextIsEmptyForUtilization`.
  - `ChartRendersWithoutErrors`: en un hilo STA, como en `PlantEditingMeasurementTests`, mide y
    dispón un `ScenarioChart` de 600×300 con tres puntos. Renderízalo con `RenderTargetBitmap` y
    comprueba que tiene píxeles no blancos.
- [ ] **Paso 2:** ejecuta las pruebas. Lo esperado: no compila.
- [ ] **Paso 3:** implementa. Los nombres van en el eje horizontal, recortados con «…» si no caben.
  El IC 95 % es una línea vertical con remates, y el punto de la base va relleno con el color de
  acento de `DESIGN.md`. Sin IC (una réplica) se dibuja solo el punto.
- [ ] **Paso 4:** repite el paso 2. Resultado esperado: todo pasa.
- [ ] **Paso 5:** abre la aplicación, ejecuta un lote con tres variantes y mira la pestaña Escenarios.
  Corrige lo que se vea mal: etiquetas encimadas, ejes cortados o texto ilegible.
- [ ] **Paso 6:** ejecuta Verify y haz el commit: `git commit -am "feat: gráfica de escenarios con el mejor resultado"`.

---

### Tarea 7: documentar y subir

- [ ] **Paso 1:** en `docs/EDITOR.md`, añade «Ejecutar todas», «Barrido» y «Gráfica de escenarios»
  dentro de «Variantes del modelo» y de la sección de Escenarios.
- [ ] **Paso 2:** en `docs/DEVELOPMENT.md`, añade «Incremento 34: experimentos en lote» con las
  decisiones del diseño, las pruebas y el total de pruebas.
- [ ] **Paso 3:** en `docs/ROADMAP.md`, en la entrega 9, mueve «experimentos en lote» y «barridos de
  parámetros» a disponible. Deja pendientes la optimización, las series por tipo y `.xlsx`.
- [ ] **Paso 4:** ejecuta Verify, haz el commit (`git commit -am "docs: experimentos en lote"`) y luego
  `git push origin main`.

## Notas de ejecución

- Tarea 4: el botón disponible se llama «Pausar» y solo aparece en Ejecutar. Durante el lote se
  muestra ese modo y se cambia la etiqueta a «Cancelar lote», con el mismo comando y atajo F6.
  El comparador registra los ítems con réplicas disponibles y puede mostrar el último fallo por separado.
- Tarea 4: Verify detectó que una prueba previa de límite todavía esperaba el mensaje de 10. Se
  actualizó para comprobar explícitamente el nuevo límite de 30.
