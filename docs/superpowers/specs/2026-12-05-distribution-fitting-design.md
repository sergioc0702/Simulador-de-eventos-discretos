# Incremento 42: ajuste de distribuciones a datos

Diseño corto. Programa: `2026-12-05-flexsim-capabilities-program-design.md`.

## Intención

Quien tiene tiempos medidos (por ejemplo, la Tabla 18 de la tesis del queso) debe poder pegarlos, ver
qué familia los describe mejor y usarla en el campo, sin otra herramienta. FlexSim lo hace con
ExpertFit.

- **Meta:** pegar una columna de valores en el editor de distribución, estimar cada familia por
  máxima verosimilitud, ordenar y usar la elegida con un clic.
- **No meta:** ajustar la ubicación (todas empiezan en cero), mezclas, datos censurados o leer
  archivos (el incremento 52 trae Excel).
- **Anti-meta:** una familia primera que en realidad ajusta peor, una estimación que no es la de
  máxima verosimilitud o un veredicto «aceptable» que la prueba no respalda.

## Enfoques

1. **Ordenar por Anderson–Darling.** Es lo que pide el programa, pero premia a las familias con más
   parámetros. Con datos exponenciales, la gamma y la Weibull (que contienen a la exponencial)
   quedan delante casi siempre. Así falla la aceptación «la familia correcta queda primera».
2. **Ordenar por AIC y mostrar KS y AD (elegido).** El criterio de Akaike (2k − 2 ln L) castiga cada
   parámetro extra. Kolmogórov–Smirnov y Anderson–Darling se muestran junto a cada familia como
   prueba de ajuste absoluta. Si una familia queda rechazada por esas pruebas, se marca.
3. **Puntaje propio como ExpertFit.** No es público ni verificable.

## Decisiones

- **Familias continuas:** exponencial, gamma, Erlang, Weibull, lognormal (escala y forma),
  log-logística, log-Laplace, gaussiana inversa, Pearson V, Weibull invertida, normal, uniforme,
  logística, Laplace y valor extremo de máximos y de mínimos. Quedan fuera las que necesitan límites
  dados (beta, Johnson SB) o cuyo estimador lleva un parámetro al dato mínimo (Pareto). Con ellas,
  Anderson–Darling no es finito.
- **Familias discretas** (solo si todos los valores son enteros no negativos): Poisson, geométrica,
  binomial negativa (éxitos enteros) y uniforme discreta. Se ordenan aparte, porque su verosimilitud
  usa probabilidades y no densidades.
- **Estimadores:** fórmulas cerradas para exponencial, lognormal, gaussiana inversa, normal, Laplace,
  log-Laplace, Poisson y geométrica. Ecuación de una variable resuelta por bisección para gamma
  (ln k − ψ(k) = ln x̄ − media de ln x), Weibull y valor extremo. Newton en dos variables, con paso
  acortado si no mejora, para la logística. Por transformación: log-logística (logística de ln x),
  Pearson V (gamma de 1/x) y Weibull invertida (Weibull de 1/x). Erlang usa el entero vecino de la
  forma de la gamma con mejor verosimilitud. La binomial negativa busca el entero de éxitos con mejor
  verosimilitud. La uniforme se extiende un tramo medio más allá de los datos (mín − R/(n−1),
  máx + R/(n−1)): con el mínimo y el máximo exactos, Anderson–Darling sería infinito.
- **Veredicto:** se usan los valores críticos al 5 % con parámetros conocidos: √n·D > 1,358 o
  A² > 2,492. Con parámetros estimados los valores críticos reales son menores, así que si una
  familia pasa esos umbrales queda rechazada de verdad. Si no los pasa, se dice «sin evidencia en
  contra», no «aceptada». En las discretas solo se usa KS.
- **Datos:** números separados por saltos de línea, tabuladores, punto y coma o espacios, con coma o
  punto decimal y sin separador de miles: lo que da pegar una columna de Excel. Entre 5 y 100 000
  valores finitos y no negativos. Si hay ceros, quedan fuera las familias con logaritmo o inversa
  de x. Si todos los valores son iguales, se sugiere una constante.
- **Uso:** cada familia se ofrece solo si es válida como tiempo (por ejemplo, una logística con
  mediana positiva). «Usar» carga la distribución en el editor como si se hubiera escrito a mano.
- **Capa:** `DistributionFit` en Application (Analysis), sin estado. El editor de Desktop la llama.

### Decisiones al planificar

- **Familias que contienen a otra.** La gamma, la Erlang y la Weibull contienen a la exponencial: con
  datos exponenciales, su verosimilitud siempre es un poco mayor. El AIC las castiga, pero en cerca de
  1 de cada 6 muestras la diferencia pasa de 2 y quedan delante. La prueba de aceptación dice entonces:
  la familia que generó los datos queda primera **o** a menos de 2 puntos de AIC de la primera
  (diferencia que la estadística considera empate), y para cada muestra fija de las pruebas se
  comprueba el orden exacto.
- **Redondeo al usar.** El orden, el AIC y las pruebas se calculan con los estimadores exactos; la
  distribución que carga «Usar» lleva 6 cifras significativas, para que el editor muestre números
  legibles. Si el redondeo la volviera inválida como tiempo, se usa la exacta.
- **Uniforme y cero.** El mínimo extendido no baja de 0, porque un tiempo no puede ser negativo.
- **Normal.** Se ajusta y se prueba la normal sin truncar; el editor ya avisa qué parte se vuelve a
  sortear por negativa.
- **Enteros grandes.** Las familias discretas se ofrecen solo si el mayor valor no pasa de 1 000 000;
  así sus probabilidades se suman exactas.
- **Sin solución.** Si una ecuación no tiene raíz en su intervalo (datos casi constantes), esa familia
  aparece como «no se pudo estimar» y las demás se ordenan igual.

## Aceptación

- Muestras sintéticas de parámetros conocidos (generador propio de las pruebas, independiente del
  motor) se recuperan dentro de 4 errores estándar (de la información observada), y la familia que las
  generó queda primera o empatada (menos de 2 puntos de AIC) con la primera.
- En la solución, las ecuaciones de verosimilitud valen cero, lo que comprueba que es el máximo y no
  una aproximación.
- Funciones nuevas (digamma, gamma incompleta) contra valores exactos conocidos.
- El editor ajusta un texto pegado y «Usar» deja la distribución elegida.
