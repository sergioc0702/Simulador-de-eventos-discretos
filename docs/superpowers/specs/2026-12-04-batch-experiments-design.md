# Experimentos en lote — diseño

## Para qué

Los parámetros y las variantes (incrementos 32 y 33) ya permiten describir alternativas del modelo,
pero se ejecutan de una en una. El usuario quiere probar muchas alternativas de una vez y ver cuál es
mejor, con la seguridad estadística que la aplicación ya da (réplicas, IC 95 %, comparación pareada).
Es el primer paso del «experimentador»; el optimizador vendrá después.

## Objetivos

1. **Ejecutar todas.** En Construir → Variantes, el botón **Ejecutar todas** corre primero el modelo
   base y después cada variante guardada, en el orden de la lista.
   - Todas usan el horizonte, el calentamiento, las réplicas y las semillas del proyecto. Así la
     comparación es pareada.
   - Cada resultado se registra en Escenarios igual que con «Ejecutar variante».
   - Durante el lote, el mensaje dice «Variante 2 de 5: «Lenta»…».
   - **Cancelar** detiene la variante en curso (sus réplicas terminadas cuentan, como hoy) y no
     empieza las siguientes. Las variantes terminadas quedan registradas.
2. **Barrido de un parámetro.** En Variantes, una sección **Barrido** pide un parámetro, *desde*,
   *hasta* y *paso*, y **Generar variantes** crea una variante por valor.
   - El nombre de cada variante es «{parámetro} = {valor}» y solo cambia ese parámetro.
   - Incluye ambos extremos y genera como máximo 20 valores.
   - Todo se valida antes de crear nada. Una sola acción de deshacer quita todo el barrido.
3. **Más espacio en la comparación.** Escenarios guarda hasta 30 resultados (hoy 10). Ejecutar todas
   comprueba antes de empezar que caben todas las filas nuevas. Si no caben, no empieza y lo dice.
4. **Gráfica de escenarios.** En Analizar → Escenarios, una gráfica muestra la medida elegida para cada
   escenario.
   - Cada escenario es un punto con su IC 95 % como barra vertical.
   - La base va marcada y el orden es el de la tabla.
   - Debajo, una frase indica el mejor escenario y si su diferencia con la base es clara.
5. Al terminar un lote se abre Analizar → Escenarios.

## Fuera de alcance

- El optimizador: búsqueda automática del mejor valor. Tendrá su propio diseño.
- Barridos de dos o más parámetros combinados.
- Guardar resultados en el archivo del proyecto (siguen siendo de la sesión).
- Ejecutar varias variantes a la vez. `ProjectRunner` ya reparte las réplicas entre todos los núcleos.

## No debe pasar

- Que un resultado dependa del orden del lote o del número de núcleos.
- Que la interfaz se congele durante el lote.
- Que un lote a medias deje resultados sin nombre o mezclados.

## Enfoques considerados

1. **Ejecutor de lotes en Application (elegido).** `VariantBatch` reutiliza `ProjectRunner` para cada
   variante y se prueba sin ventana. Así el progreso y la cancelación quedan en un solo lugar.
2. **Bucle en el view model llamando a `RunVariantAsync`.** Es más corto, pero mezcla el lote con la
   interfaz y no se prueba sin WPF.
3. **Variantes en paralelo.** Solo ganaría con una réplica por variante; con más réplicas los núcleos ya
   están ocupados. Gasta más memoria y complica la cancelación. Se descarta hasta medir que hace falta.

## Decisiones

- **Validación previa.** Antes de ejecutar nada se materializa y valida cada variante. Si una falla, el
  lote no empieza y el mensaje nombra la variante y el motivo.
- **Valores del barrido.** Se calculan como `desde + k·paso` con `k` entero, sin sumar el paso en
  bucle, para no acumular error. El último valor se incluye si no supera `hasta + 1e-9·max(1, |hasta|)`;
  si queda dentro de esa tolerancia, se escribe exactamente `hasta`.
- **Formato del valor en el nombre.** Se usa `G` con cultura invariante, el mismo formato que ya usa la
  tabla de variantes.
- **Dirección de mejora.** Más salidas por hora es mejor. Menos en el sistema, menos espera y menos
  permanencia es mejor. La utilización y el contenido no tienen dirección: con ellas no se nombra un
  «mejor».
- **Sin cambio de formato de archivo.** Las variantes del barrido son variantes normales (v7 o v8).

## Lo que decide quien implemente

- El dibujo exacto de la gráfica: colores, márgenes y etiquetas. Debe seguir `DESIGN.md` y el estilo de
  `SeriesChart`.
- Los textos de ayuda (tooltips) de los botones nuevos.
