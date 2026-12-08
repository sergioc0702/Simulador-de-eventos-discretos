# Ajuste de distribuciones a datos: plan de implementación

> **Para agentes:** lo ejecuta Claude en la rama `claude/inc-42-ajuste` (ver
> `docs/superpowers/plans/2026-12-05-coordinacion-codex.md`). Pasos con casillas (`- [ ]`).

**Objetivo:** pegar una columna de valores en el editor de distribución, estimar cada familia por
máxima verosimilitud, ordenarlas por AIC con Kolmogórov–Smirnov y Anderson–Darling a la vista, y
cargar la elegida con un clic.

**Arquitectura:** funciones especiales nuevas en `SpecialFunctions` (Model). Un módulo sin estado
`DistributionFit` en `Application/Analysis` lee los datos, estima, calcula verosimilitud, función de
distribución y pruebas, y ordena. Desktop añade una ventana de ajuste que abre el editor de
distribución y devuelve la elegida con `DistributionEditorViewModel.Load`.

**Tecnología:** .NET 10, C#, WPF, xUnit. Sin paquetes nuevos.

**Diseño:** `docs/superpowers/specs/2026-12-05-distribution-fitting-design.md`.

## Restricciones globales

- Entre 5 y 100 000 valores finitos y no negativos; separadores: salto de línea, tabulador, punto y
  coma o espacio; coma o punto decimal; sin separador de miles.
- Veredicto al 5 %: rechazada si √n·D > 1,358 o A² > 2,492; si no, «Sin evidencia en contra». Las
  discretas solo con KS.
- Orden por AIC = 2k − 2 ln L, empates por el orden del catálogo de ajuste. Discretas aparte.
- Todas las familias con ubicación 0. Parámetros en el orden del catálogo (`DistributionFamilies`).
- «Usar» con 6 cifras significativas (la exacta si el redondeo la invalida como tiempo).
- Familias discretas solo con todos los valores enteros y el mayor ≤ 1 000 000.
- Interfaz y mensajes en español; código en inglés. Sin cambios en el motor ni en el formato.
- Verify en verde tras cada tarea; L1 sin pérdida al final (`scripts/Compare-L1.ps1`).

## Puntos a vigilar en la revisión

1. **Columna de Excel con miles** («1.234,5»): error claro que nombra el valor, nunca leer 1,234.
   Prueba en la tarea 2.
2. **Ceros en los datos:** las familias con logaritmo o inversa salen de la lista con su motivo; nada
   de NaN ni excepciones. Prueba en la tarea 3.
3. **Datos casi constantes** (todos iguales menos uno): ninguna ecuación se cuelga; la que no tiene
   raíz dice «no se pudo estimar» y el resto se ordena. Prueba en la tarea 3.
4. **Escala:** multiplicar los datos por 1000 multiplica escalas y ubicaciones por 1000 y deja el mismo
   orden (segundos o milisegundos dan lo mismo). Prueba en la tarea 3.
5. **Familia válida en estadística pero no como tiempo** (logística o normal con centro ≤ 0): aparece
   en la lista con el motivo y sin «Usar». Prueba en las tareas 3 y 4.

---

### Tarea 1: funciones especiales

**Archivos:**
- Modificar: `src/Simulador.Model/SpecialFunctions.cs`
- Prueba: `tests/Simulador.Engine.Tests/SpecialFunctionTests.cs` (nuevo)

**Produce:** `public static double Digamma(double x)` (x > 0), `public static double RegularizedGammaP(double a, double x)`
y `RegularizedGammaQ(double a, double x)` (a > 0, x ≥ 0), `public static double NormalTailRatio(double z)`
(Φ(−z)/φ(z), z ≥ 0, sin desbordar para z grande).

- [x] **Paso 1: pruebas que fallan** contra valores exactos: ψ(1) = −γ, ψ(1/2) = −γ − 2 ln 2,
  ψ(11) = H₁₀ − γ, ψ(0,1) = −10,423754940411076, ψ(1000) = ln 1000 − 1/2000 − 1/(12·1000²) +
  1/(120·1000⁴) (13 cifras); P(1, x) = 1 − e⁻ˣ; P(3, 2) = 1 − 5e⁻²; P(1/2, 2) = erf(√2);
  P(a, x) + Q(a, x) = 1 en una rejilla; Q(n, x) = suma de Poisson; P(100, 100) con su valor de
  referencia (calculado aparte con precisión alta); `NormalTailRatio` igual a Φ(−z)/φ(z) para
  z ≤ 8 y a la fracción continua para z = 40. Tolerancia relativa 1e-13 (1e-12 en a grande).
- [x] **Paso 2:** ejecutar y ver que fallan.
- [x] **Paso 3: implementar.** Digamma: recurrencia hasta x ≥ 6 y serie asintótica. Gamma
  incompleta: serie si x < a + 1, fracción continua de Lentz si no (Numerical Recipes).
  `NormalTailRatio`: `Erfc` para z < 5 y fracción continua de Laplace para z mayores.
- [x] **Paso 4:** pruebas en verde; Verify.
- [x] **Paso 5:** commit `feat: digamma, gamma incompleta y cola de la normal`.

### Tarea 2: datos y familias continuas

**Archivos:**
- Crear: `src/Simulador.Application/Analysis/FitData.cs`, `src/Simulador.Application/Analysis/FitFamilies.cs`
- Prueba: `tests/Simulador.Application.Tests/FitDataTests.cs`, `tests/Simulador.Application.Tests/FitEstimatorTests.cs`,
  `tests/Simulador.Application.Tests/FitSamples.cs` (generador de las pruebas con `System.Random` y semilla)

**Produce:**
- `public sealed class FitData` con `static FitData Parse(string text)` (lanza `ArgumentException` en
  español), `IReadOnlyList<double> Sorted`, `int Count`, `double Mean`, `double StandardDeviation`,
  `double Minimum`, `double Maximum`, `bool HasZeros`, `bool AllIntegers`, `bool AllEqual`.
- `public enum FitFamily { Exponential, Gamma, Erlang, Weibull, Lognormal, LogLogistic, LogLaplace,
  InverseGaussian, PearsonV, InvertedWeibull, Normal, Uniform, Logistic, Laplace, ExtremeValueMax,
  ExtremeValueMin, Poisson, Geometric, NegativeBinomial, DiscreteUniform }` (orden = orden de empates).
- `public static class FitFamilies` con `Distribution? Estimate(FitFamily, FitData)` (null si no se
  puede estimar), `Distribution Create(FitFamily, ReadOnlySpan<double>)`,
  `double LogLikelihood(Distribution, IReadOnlyList<double>)`, `double Cdf(Distribution, double)`,
  `int ParameterCount(FitFamily)`, `bool IsDiscrete(FitFamily)`, `string Label(FitFamily)`.
  Distribuciones: `ExponentialDistribution`, `NormalDistribution`, `UniformDistribution` y
  `ParametricDistribution` (Gamma, Erlang, Weibull, Lognormal2, LogLogistic, LogLaplace,
  InverseGaussian, PearsonT5, InvertedWeibull, Logistic, Laplace, ExtremeValueMax/Min, Poisson,
  Geometric, NegativeBinomial, DiscreteUniform).

- [x] **Paso 1: pruebas que fallan.**
  - Lectura: `"1,5\n2.5\t3;4 5"` da 1,5 2,5 3 4 5; `"1.234,5"`, `"1,2,3"` y `"abc"` dan error que cita
    el texto; 4 valores, 100 001 valores, un negativo, `NaN` o `∞` dan su error; líneas vacías se
    ignoran.
  - Recuperación (n = 5000, una semilla por familia): cada familia continua estima sus parámetros
    dentro de 4 errores estándar, con el error estándar sacado de la matriz de información observada
    (hessiana numérica de `LogLikelihood`).
  - Máximo de verdad: en la estimación, la derivada numérica de `LogLikelihood` respecto de cada
    parámetro continuo vale 0 (|∂ln L/∂θ|·|θ|/n < 1e-6), salvo la uniforme extendida.
  - Erlang: la forma es el entero vecino de la forma de la gamma con mayor verosimilitud.
  - `Cdf` de cada familia contra la fórmula cerrada o `SpecialFunctions` en tres puntos.
- [x] **Paso 2:** ejecutar y ver que fallan.
- [x] **Paso 3: implementar** según el diseño: cerradas (exponencial, lognormal, gaussiana inversa,
  normal, Laplace, log-Laplace); bisección en log para la forma gamma (ln k − ψ(k) = ln x̄ − media ln x),
  Weibull (con los datos divididos entre el máximo) y escala de valor extremo (con los datos menos el
  mínimo); Newton 2D con paso acortado para la logística; transformaciones para log-logística,
  Pearson V y Weibull invertida; uniforme extendida R/(n − 1) sin bajar de 0.
- [x] **Paso 4:** pruebas en verde; Verify.
- [x] **Paso 5:** commit `feat: lectura de datos y estimadores continuos`.

### Tarea 3: discretas, pruebas de ajuste y orden

**Archivos:**
- Crear: `src/Simulador.Application/Analysis/DistributionFit.cs`
- Modificar: `src/Simulador.Application/Analysis/FitFamilies.cs` (discretas)
- Prueba: `tests/Simulador.Application.Tests/DistributionFitTests.cs`

**Produce:**
- `public enum FitVerdict { NoEvidenceAgainst, Rejected, NotEstimated, Excluded }`
- `public sealed record FitCandidate(FitFamily Family, string Label, Distribution? Exact, Distribution? ForUse,
  double LogLikelihood, double Aic, double KolmogorovSmirnov, double AndersonDarling, FitVerdict Verdict,
  string Note)`: `KolmogorovSmirnov` es √n·D; `AndersonDarling` es A² (NaN en discretas); `ForUse` es
  null si no sirve como tiempo y `Note` dice por qué (o qué prueba la rechazó).
- `public sealed record FitReport(FitData Data, double? Constant, IReadOnlyList<FitCandidate> Continuous,
  IReadOnlyList<FitCandidate> Discrete)`; listas ordenadas por AIC, con las excluidas y no estimadas al
  final.
- `public static class DistributionFit` con `FitReport Fit(FitData data)`,
  `double KolmogorovSmirnov(Distribution, IReadOnlyList<double> sorted)`,
  `double AndersonDarling(Distribution, IReadOnlyList<double> sorted)`.

- [x] **Paso 1: pruebas que fallan.**
  - KS y AD de `[0,5; 1; 2]` con exponencial de media 1: √3·D = √3·0,393469… y A² = 0,51195… (valores
    calculados a mano con 12 cifras en la prueba).
  - Primera familia: con n = 2000 y semilla fija, exponencial, gamma (forma 3), Weibull (forma 2),
    lognormal, normal (media 20, desviación 3) y uniforme quedan primeras o a menos de 2 de AIC de la
    primera, y en cada muestra fija el orden exacto queda comprobado.
  - Veredicto: datos exponenciales ajustados a la normal se rechazan; la exponencial queda «Sin
    evidencia en contra».
  - Discretas: con datos de Poisson(4) la Poisson queda primera de las discretas; geométrica y binomial
    negativa recuperan sus parámetros; con varianza menor que la media la binomial negativa dice «la
    varianza no supera la media: usa Poisson»; con valores > 1 000 000 no hay discretas.
  - Puntos a vigilar 2 a 5: ceros, casi constantes, escala ×1000, logística con centro ≤ 0 (sin
    `ForUse`, con la nota de `DistributionFamilies.Problem`), todos iguales (`Constant` con el valor y
    listas vacías).
  - `ForUse` lleva 6 cifras significativas y es válida como tiempo.
- [x] **Paso 2:** ejecutar y ver que fallan.
- [x] **Paso 3: implementar.** Discretas: Poisson λ = x̄; geométrica p = 100/(1 + x̄) %; binomial
  negativa con búsqueda entera del número de éxitos (doblando hasta que baja, luego búsqueda en el
  tramo; tope 1 000 000) y p = 100·r/(r + x̄) %; uniforme discreta [mín, máx]. KS discreto exacto
  sobre los enteros de mín − 1 a máx.
- [x] **Paso 4:** pruebas en verde; Verify.
- [x] **Paso 5:** commit `feat: pruebas de ajuste y orden de las familias`.

### Tarea 4: ventana de ajuste

**Archivos:**
- Crear: `src/Simulador.Desktop/ViewModels/DistributionFitViewModel.cs`,
  `src/Simulador.Desktop/DistributionFitWindow.xaml(.cs)`, `src/Simulador.Desktop/Controls/FitChart.cs`
- Modificar: `src/Simulador.Desktop/MainWindow.xaml` (botón «Ajustar a datos…» al pie de la plantilla
  del editor de distribución), `src/Simulador.Desktop/MainWindow.xaml.cs` (abre la ventana)
- Prueba: `tests/Simulador.Desktop.Tests/DistributionFitEditorTests.cs`

**Produce:** `DistributionFitViewModel(DistributionEditorViewModel editor)` con `Data` (texto),
`FitAsync()` (corre fuera del hilo de la interfaz), `Error`, `Summary` («30 valores · media … ·
desviación … · mín … · máx …»), `Rows` (continuas y, si hay, discretas), `Selected`, `CanUse`,
`Use()` (llama a `editor.Load(Selected.ForUse)`), `Chart` (histograma de los datos y la densidad o
probabilidades de la seleccionada).

- [x] **Paso 1: pruebas que fallan.**
  - Ajustar un texto exponencial pone primera la exponencial y la selecciona; `Use()` deja el editor en
    «Exponencial» con la media redondeada y marca el inspector como cambiado.
  - Texto inválido: `Error` con el mensaje de `FitData` y sin filas.
  - Una fila sin `ForUse` no se puede usar y muestra su nota.
  - Todos iguales: `Summary` sugiere la constante y `Use()` carga «Constante».
  - Cada fila muestra familia, parámetros con sus nombres, AIC, diferencia con la primera, √n·D, A² y
    veredicto en español.
- [x] **Paso 2:** ejecutar y ver que fallan.
- [x] **Paso 3: implementar** con el estilo de `DESIGN.md` (Segoe UI, paneles #F8FAF8, bordes
  #CDD9D1). La gráfica: barras de frecuencia relativa en un tono neutro y la curva de la familia
  elegida en #265844, una sola escala, eje con unidades.
- [x] **Paso 4:** pruebas en verde; Verify. Abrir la aplicación, pegar 30 valores en el tiempo de
  una máquina, ajustar, usar y aplicar; revisar que la ventana se lee bien al 100 % y al 150 %.
- [x] **Paso 5:** commit `feat: ventana para ajustar distribuciones a datos`.

### Tarea 5: documentos e integración

- [x] **Paso 1:** `docs/EDITOR.md` (cómo ajustar y leer la tabla), `docs/STATISTICS.md` (estimadores,
  AIC, KS, AD, umbrales y qué significa «sin evidencia en contra»), `docs/DEVELOPMENT.md`
  («## Incremento 42: ajuste de distribuciones a datos») y `docs/ROADMAP.md`.
- [x] **Paso 2:** Verify pasó 1886 pruebas con 0 advertencias y errores. L1 contra `main` quedó en +3,9 % (15 pares).
- [x] **Paso 3:** commit `docs: incremento 42`.
- [x] **Paso 4:** integrar por avance rápido en `main` y avisar al usuario.

## Notas de ejecución

- **Integración.** Se recuperaron las tareas 1 a 4 del respaldo `d5edd29` y la documentación del
  parche adjunto. Se mantuvieron las pruebas vigentes de velocidad y del lienzo de fichas, junto con
  la del ajuste en el inspector. La base de integración actual es `main`.
- **Diagnóstico.** Se mantuvieron los umbrales del diseño como referencias. La ventana evita
  presentarlos como una prueba formal al 5 % sobre parámetros ajustados a los mismos datos.

*(Lo que no encaje con el código y la decisión tomada.)*

- **Tarea 1.** Digamma sube con la recurrencia hasta x ≥ 10 (no 6): con la serie hasta el término
  de k⁻¹⁴ el error queda por debajo de 1e-16 desde ahí.
- **Tarea 2, interfaz de `FitFamilies`.** `Distribution` no tiene verosimilitud ni función de
  distribución, y los estimadores trabajan con los parámetros libres (ubicación 0 fija), así que la
  API usa arreglos de parámetros libres y deja `Distribution` solo para `Create`:
  `double[]? Estimate(FitFamily, FitData)`, `double LogLikelihood(FitFamily, ReadOnlySpan<double>,
  IReadOnlyList<double>)`, `double LogDensity(…, double)`, `double Density(…, double)`,
  `double Cdf(FitFamily, ReadOnlySpan<double>, double)`. Orden de los parámetros: exponencial
  [media]; gamma, Erlang, Weibull, log-logística, log-Laplace, Pearson V y Weibull invertida
  [escala, forma]; lognormal [escala = e^μ, forma = σ]; gaussiana inversa [media, forma λ]; normal
  [media, desviación]; uniforme [mín, máx]; logística, Laplace y valores extremos [ubicación,
  escala]; Poisson [media]; geométrica [p %]; binomial negativa [éxitos, p %]; uniforme discreta
  [mín, máx]. Se añaden `FitData.From(IEnumerable<double>)`, `FitFamilies.All` y
  `FitFamilies.NeedsPositive(FitFamily)` (familias con logaritmo o inversa, fuera si hay ceros).
  En la tarea 3, KS y AD toman `(FitFamily, ReadOnlySpan<double>, IReadOnlyList<double> sorted)`.
- **Tarea 2, pruebas.** La prueba de Laplace y log-Laplace usa el error estándar analítico b/√n (la
  mediana no es derivable) y la de derivada nula solo en la escala; la Erlang comprueba la forma
  exacta 3 y la escala con β/√(nk); la uniforme, la extensión de medio hueco y el tope en 0.
- **Tarea 3, interfaz.** `FitCandidate` lleva también `IReadOnlyList<double> Parameters` (los
  parámetros libres exactos, vacío sin estimación) para que la ventana dibuje la densidad.
  `FitFamilies.Survival` (1 − F calculada directamente) se añade porque Anderson–Darling necesita
  ln(1 − F) en la cola derecha, donde 1 − F redondea a 0: cada familia tiene su fórmula de cola
  (para la gaussiana inversa, φ(z₁)·(R(z₁) − R(z₂))).
- **Tarea 3, punto a vigilar 5.** Con datos no negativos la logística siempre tiene el centro mayor que
  0 (la ecuación Σ tanh((x − μ)/2s) = 0 no tiene raíz en μ ≤ 0), así que la prueba usa la Laplace con
  más de la mitad de ceros: mediana 0, sin «Usar» y con la nota de `DistributionFamilies.Problem`.
- **Tarea 3, A² infinito.** Si para algún dato F vale 0 o 1 en el cálculo (un cero en la exponencial o
  en la uniforme que empieza en 0, o un dato tan lejos que su probabilidad se anula), A² es infinito: la
  familia queda «Rechazada» con la nota «Anderson–Darling da infinito: para algún dato la familia da
  probabilidad acumulada 0 o 1, como pasa con los ceros.». El orden por AIC no cambia.
- **Tarea 3, logística.** Cerca del máximo la ganancia de un paso de Newton es menor que el redondeo
  de ln L (1e-9 con 100 000 valores) y comparar ln L decidía al azar: la log-logística tardaba 33 s.
  Ahora, con el paso por debajo de una millonésima de s, se toma tal cual y para el gradiente.
- **Tarea 3, binomial negativa.** ln Γ(r + k) − ln Γ(r) se calcula como diferencia de la serie de
  Stirling desde r = 10, para que un r grande no reste dos logaritmos enormes. El perfil se evalúa
  sobre la tabla de frecuencias de los valores.
- **Tarea 3, tiempos.** Con 100 000 valores, el ajuste completo (16 continuas y 4 discretas) tarda
  entre 0,5 y 2,4 s en esta máquina; por eso la ventana lo corre fuera del hilo de la interfaz.
- **Tarea 3, orden fijo.** En la muestra lognormal (σ = 0,5, semilla 24) queda primera la gaussiana
  inversa, de asimetría casi igual, a menos de 2 puntos: la prueba fija ese orden real.
- **Tarea 4, interfaz.** Además de lo previsto: `FitRow` (textos en español de cada fila, `Group`,
  `Delta` con la mejor de su grupo, `VerdictKind`, `CanUse`), `FitHistogram` y `FitShape` (barras en %
  y lo que la familia espera en cada una), `FitCommand`, `IsBusy`, `SelectedNote`, `UseLabel` y
  `ChartHint`. `Chart` se reparte en `Histogram` y `Shape`, que se calculan junto con el ajuste fuera
  del hilo de la interfaz: las discretas suman su probabilidad valor por valor. Con 100 000 enteros
  hasta un millón eso añade 0,55 s (2,4 s en total); con media 500 000, 0,1 s.
- **Tarea 4, histograma.** Datos enteros: barras de ancho entero con bordes en las mitades, una por
  valor hasta 60 valores distintos posibles; si no, regla de Rice (2·∛n barras, entre 5 y 40). La
  curva continua es la densidad por el ancho de barra en %; la discreta, un punto por barra. Señalar
  una barra compara «x % de los datos · modelo y %», con y = F(borde derecho) − F(borde izquierdo).
- **Tarea 4, pruebas.** Se cubrieron con el modelo de vista (sin abrir la aplicación) más una prueba de
  punta a punta dentro de `WorkspaceLayoutTests`, la única que crea la aplicación WPF: pulsa «Ajustar a
  datos…» del tiempo de la máquina, ajusta, usa, comprueba que la ventana se cierra y aplica.
- **Tarea 4, revisión visual.** Captura nueva `--capture-fit`. A 1 240 × 740 la tabla entra completa;
  al tamaño que toma al 150 % en esta pantalla (1 027 × 540) la tabla quedaba aplastada por el alto
  fijo del gráfico, así que gráfico y tabla se reparten el alto (2:3, con mínimos). La herramienta de
  control del escritorio no encuentra la aplicación sin instalar, así que el recorrido real lo hace la
  prueba de punta a punta.
