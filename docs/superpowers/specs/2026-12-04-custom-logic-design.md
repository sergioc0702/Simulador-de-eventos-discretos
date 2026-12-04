# Lógica propia: etiquetas, expresiones y disparadores — diseño

> Este diseño todavía no tiene plan. Antes de implementarlo, escríbelo en
> `docs/superpowers/plans/2026-12-04-custom-logic.md`, con el formato de
> `docs/superpowers/plans/2026-12-04-batch-experiments.md`.

## Para qué

Hoy cada comportamiento nuevo hay que programarlo en C#. Los simuladores comerciales dejan escribir
reglas pequeñas en el propio modelo, por ejemplo:

- «al entrar a la máquina, si la pieza pesa más de 10, súmale 5 s de proceso»;
- «cuenta cuántas piezas rojas pasaron y, al llegar a 50, cambia el tipo».

Esto es lo que más acerca el simulador a esa flexibilidad sin pedirle al usuario que programe.

## Objetivos

1. **Etiquetas de elemento.** Cada elemento puede tener etiquetas numéricas con nombre y valor inicial,
   por ejemplo `limite = 5` o `contador = 0`.
   - Se editan en el inspector, en la sección «Etiquetas».
   - Durante la corrida cambian con acciones; al reiniciar vuelven a su valor inicial.
   - Con la corrida en pausa, el inspector muestra su valor actual.
2. **Expresiones.** Un lenguaje pequeño, numérico, determinista y en español, que se valida al escribir.
   Los errores dicen la columna y qué se esperaba.
3. **Disparadores.** Todo elemento que mueve piezas tiene dos listas ordenadas de acciones:
   - **Al entrar**: cuando la pieza entra.
   - **Antes de salir**: cuando el elemento va a enviar la pieza, *antes* de elegir la ruta, para que
     las acciones puedan decidirla.
   - Cada acción es una línea `destino = expresión`. Hay como máximo 20 acciones por lista.
   - Se ejecutan en orden y sin consumir tiempo simulado.
4. **Expresiones donde hoy hay números fijos:**
   - Las condiciones de ruta «Según atributo» aceptan una expresión completa. Las condiciones actuales,
     como `peso > 10`, siguen valiendo tal cual.
   - El tiempo de proceso de una máquina admite el tipo de distribución **Expresión**, por ejemplo
     `pieza.peso * 2 + uniforme(1; 3)`.
5. **Archivos.** El formato v9 guarda etiquetas, disparadores y expresiones. Los proyectos que no usan
   nada de esto se siguen guardando en la versión de antes.

## El lenguaje

- **Números:** se admite coma o punto decimal (`2,5` o `2.5`). Los argumentos de una función se separan
  con `;`, como en una planilla en español.
- **Operadores**, de mayor a menor precedencia:
  1. `-` unario
  2. `*` y `/`
  3. `+` y `-`
  4. comparaciones `< <= ≤ > >= ≥ = == != <> ≠` (dan 1 o 0)
  5. `no`
  6. `y`
  7. `o`

  Hay paréntesis. Para `y`, `o` y `no`, cualquier valor distinto de 0 es verdadero.
- **Referencias:**
  - Un nombre suelto es un atributo de la pieza (`peso`). Gracias a eso, las condiciones de ruta
    actuales siguen siendo válidas. `pieza.peso` significa lo mismo.
  - `pieza.tipo` es el tipo de la pieza.
  - `esta.contador` es la etiqueta del elemento donde está la expresión.
  - `maquina_1.limite` es la etiqueta de otro elemento.
  - `tiempo` es el reloj de la simulación, en segundos.
  - `contenido(cola_1)` y `salidas(maquina_1)` dan el estado actual de un elemento.
- **Funciones:**
  - `min(a; b)`, `max(a; b)`, `abs(x)` y `redondear(x)`.
  - `si(condición; entonces; si_no)`.
  - Aleatorias: `uniforme(a; b)`, `exponencial(media)`, `normal(media; desviación)` y
    `triangular(mín; moda; máx)`.
- **Atributo ausente:** se comporta igual que hoy en las condiciones de ruta. Revisa
  `RoutingState`/`entity.Attribute(slot)` y documenta el comportamiento.
- **Palabras reservadas:** `pieza`, `esta`, `tiempo`, `tipo`, `y`, `o`, `no`, `si` y los nombres de
  función. No pueden ser nombres de atributo ni de etiqueta en ediciones nuevas. Un archivo antiguo
  con un atributo llamado así se sigue abriendo, y ese atributo se usa como `pieza.<nombre>`.
- **Destinos de una acción:**
  - `pieza.<atributo>` o un nombre suelto.
  - `pieza.tipo`: debe dar un entero existente en el catálogo de tipos.
  - `esta.<etiqueta>` o `<elemento>.<etiqueta>`.
- **Errores en la corrida:** la corrida se detiene (Faulted) con un mensaje que nombra el elemento, el
  disparador y el tiempo. Ejemplo: «maquina_1, antes de salir, a los 123,4 s: división entre cero.»
  Pasa lo mismo con un resultado NaN o infinito, con un tiempo de proceso negativo y con un tipo
  inexistente. Nunca se ignora en silencio.

## Fuera de alcance

- Bucles, variables locales y funciones definidas por el usuario.
- Atributos y etiquetas de texto.
- Tablas globales.
- «Esperar hasta que» con una expresión: necesita saber cuándo reevaluar la condición y tendrá su
  propio diseño.
- Disparadores en averías, turnos o al iniciar o terminar la corrida.
- Un lienzo de lógica aparte de la planta.

## No debe pasar

- Que el lenguaje acceda a archivos, red, reloj del sistema o cualquier cosa fuera del modelo.
- Resultados distintos con la misma semilla. Las funciones aleatorias usan el flujo propio del
  elemento, con un propósito nuevo «expresión», como los demás flujos.
- Que deje de abrirse un archivo existente o cambie el resultado de un modelo que no usa esto.
- Que un modelo sin expresiones se vuelva más lento. La línea L1 de `docs/DEVELOPMENT.md` no debe caer
  más de un 3 %.

## Enfoques considerados

1. **Lenguaje propio pequeño (elegido).** Es seguro y determinista, tiene mensajes en español y se
   valida antes de correr.
2. **Scripts en C# (Roslyn).** Es muy potente, pero necesita un paquete grande, ejecuta código
   arbitrario, da mensajes en inglés y tarda en compilar. Se descarta.
3. **Solo bloques visuales.** Ya existen Asignar y Esperar, pero escribir aritmética con bloques es
   lento. Los bloques siguen; las expresiones los complementan.

## Arquitectura propuesta

- **Model** (`src/Simulador.Model/Expressions/`):
  - `ExpressionDefinition(string Text)`: guarda el texto tal como lo escribió el usuario.
  - El analizador produce un árbol inmutable.
  - Una `ExpressionException(int Column, string Message)` informa los errores.
  - `NetworkDefinition.Validate` comprueba que los elementos y las etiquetas citados existen y que las
    funciones reciben los argumentos correctos.
- **Engine:**
  - Las etiquetas son un `double[]` por elemento en el estado de la corrida.
  - El árbol se compila una vez al crear la corrida, a delegados o a un evaluador sin asignaciones
    por evaluación.
  - Los disparadores se llaman en los puntos de entrada y de envío de cada nodo que mueve piezas.
- **Application/Desktop:**
  - En el inspector, las secciones «Etiquetas» (tabla nombre / valor inicial) y «Disparadores» (dos
    cajas de varias líneas, una acción por línea, con el error debajo de la línea que falla).
  - El tipo «Expresión» en el editor de distribuciones, solo para el tiempo de proceso.
  - La caja de condición de las rutas acepta expresiones.
- **Infrastructure:** formato v9.
  - `labels: [{name, value}]` por nodo.
  - `triggers: {enter: [texto], beforeExit: [texto]}`.
  - El tiempo de proceso `{"kind": "expression", "text": "…"}`.
  - Las condiciones de ruta que no caben en la forma antigua se guardan como `conditionText`.
  - Se guarda el texto, no el árbol, y se analiza al abrir.

## Orden sugerido de tareas para el plan

1. Analizador y árbol, con pruebas de precedencia, errores con columna, coma decimal y palabras
   reservadas.
2. Evaluador y etiquetas en el motor, con pruebas de determinismo y errores en la corrida.
3. Disparadores «Al entrar» y «Antes de salir».
4. Condiciones de ruta con expresiones, con pruebas de compatibilidad con las condiciones antiguas.
5. Tiempo de proceso por expresión.
6. Formato v9 con pruebas de ida y vuelta y de lectura de v1 a v8.
7. Inspector: etiquetas, disparadores y el tipo «Expresión».
8. Medición de la línea L1, documentación (`EDITOR.md` con un capítulo del lenguaje,
   `PERSISTENCE.md`, `DEVELOPMENT.md`, `ROADMAP.md`) y subida.

## Lo que decide quien implemente

- Los nombres de las clases del árbol y del evaluador.
- La técnica de compilación, siempre que cumpla la medición de L1.
- La disposición exacta en el inspector, siguiendo `DESIGN.md`.
