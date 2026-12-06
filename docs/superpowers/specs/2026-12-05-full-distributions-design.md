# Incremento 41: distribuciones completas

Diseño corto del primer incremento del programa por niveles
(`2026-12-05-flexsim-capabilities-program-design.md`).

## Intención

Un modelo hecho en FlexSim debe poder escribir sus tiempos con la misma familia y los mismos
parámetros. El modelo de queso usa lognormal2, gamma, log-logística y logística en 6 de sus 19
tiempos, y todas llevan ubicación. Sin ellas no se reconstruye.

- **Meta:** las familias continuas y discretas de FlexSim, la ubicación de la exponencial y las
  tablas empíricas continuas, en todos los campos de tiempo, en los atributos y en las expresiones.
  El editor muestra la media y la desviación teóricas.
- **No meta:** ajuste a datos (incremento 42) ni flujos de azar elegidos por el usuario.
- **Anti-meta:** un sorteo que no siga la distribución anunciada, un archivo viejo que deje de
  abrir o una corrida de la línea de referencia que cambie de resultado.

## Enfoques

1. **Una clase por familia en el modelo.** Veintinueve registros nuevos y veintinueve casos en el formato,
   el muestreador y el editor. Es explícito, pero cada familia toca seis archivos.
2. **Un catálogo y una distribución paramétrica (elegido).** `DistributionFamilies` describe cada
   familia: literal del formato, función de expresión, etiqueta, ayuda, parámetros con nombre y
   tipo, momentos y validación. `ParametricDistribution(family, parameters)` la usa en el modelo.
   El formato, el editor y las expresiones leen el catálogo, así que una familia se agrega en un
   solo lugar.
3. **Expresiones como única vía.** Las familias solo existirían dentro de expresiones. No sirve:
   los tiempos de entradas, averías, preparación y almacenes no aceptan expresiones.

## Decisiones

- Veintinueve familias: gamma, Erlang, Weibull, tres lognormales (parámetros del logaritmo, escala y
  forma como lognormal2, y media y desviación), log-logística, log-Laplace, gaussiana inversa,
  Pearson V y VI, Weibull invertida, Pareto, Johnson SB y SU, beta, logística, Laplace, Cauchy,
  valor extremo de máximos y de mínimos, Poisson, binomial, Bernoulli, geométrica, binomial
  negativa, hipergeométrica, logarítmica y uniforme discreta. Se dejan fuera `randomwalk` e
  `inverseweibull` de FlexSim: no se encontró una definición verificable.
- Las probabilidades van en porcentaje, como en FlexSim (bernoulli y binomial lo documentan);
  θ de la logarítmica es una fracción.
- En un tiempo nada puede ser negativo. Las ubicaciones y mínimos que son tiempos no pueden ser
  negativos, y las familias sin límite inferior vuelven a sortear los negativos. Para que el
  sorteo termine se exige una mediana positiva: así al menos la mitad de los sorteos sirve.
- En una expresión el valor sale tal cual, negativo incluido. Los parámetros calculados se
  comprueban en cada llamada y un parámetro inválido detiene la corrida con el mensaje del catálogo.
- Los nombres de las funciones no son palabras reservadas: un atributo antiguo llamado `gamma` se
  sigue leyendo. Un nombre es una llamada solo si lo sigue un paréntesis.
- `exponencial(ubicación; media)` acepta además la forma de FlexSim con ubicación.
- Tablas empíricas: exacta (dempirical), hasta el valor siguiente (empirical) y desde el valor
  anterior (cempirical). Las continuas exigen valores de menor a mayor.
- Los sorteos discretos son exactos: inversión desde la moda para Poisson, binomial e
  hipergeométrica; Kemp para la logarítmica; mezcla gamma–Poisson para la binomial negativa.
- Formato v11: `{"type":"gamma","location":0,"scale":2,"shape":3}`, con los nombres del catálogo en
  su orden. La exponencial escribe `location` solo si no es cero y la tabla escribe
  `interpolation` solo si es continua. Un proyecto sin nada de esto conserva su versión.
- El parámetro de intervalo medio de llegada no se ofrece para una exponencial con ubicación: la
  media sería ubicación + media y el nombre engañaría.

## Aceptación

- Media y varianza de cada familia contra la teoría con 400 000 sorteos y semilla fija, más puntos
  de la función de distribución. Los valores de referencia salen de un generador independiente en
  Python (`tests/Simulador.Engine.Tests/Reference/distribution_reference.py`).
- Las 19 expresiones de tiempo del queso se escriben con sus parámetros, como tiempo de elemento y
  como expresión, y su media coincide con la teórica (`CheeseTimeTests`).
- Ida y vuelta en v11 de cada familia y rechazo de documentos mal formados.
- La línea de referencia L1 no se aleja más de 3 % de su rendimiento.
