# Gráficas en vivo e informe — diseño

> Este diseño todavía no tiene plan. Antes de implementarlo, escríbelo en
> `docs/superpowers/plans/2026-12-04-live-charts-report.md`, con el formato de
> `docs/superpowers/plans/2026-12-04-batch-experiments.md`.

## Para qué

Hoy los números y las series se ven al terminar, en Analizar. Mientras corre la simulación solo hay
cuatro indicadores bajo la planta. El usuario quiere dos cosas:

- ver durante la corrida cómo evoluciona la planta y qué hace cada máquina;
- entregar los resultados en un documento presentable sin copiar tablas a mano.

## Objetivos

1. **Panel de gráficas en Ejecutar.** Un panel plegable junto a la planta con cuatro gráficas
   pequeñas que se actualizan al ritmo del refresco que ya existe:
   - «En el sistema» y «Salidas por hora» de la planta;
   - contenido y utilización del elemento seleccionado (o un aviso «Selecciona un elemento»).

   Se alimentan de `RunSession.Series`, que ya mide 200 intervalos, y se dibujan con el estilo de
   `SeriesChart`.
2. **Estados de máquinas.** Una barra apilada por máquina con la fracción del tiempo transcurrido en
   cada estado: procesando, preparando, averiada, bloqueada, fuera de turno y libre.
   - En Ejecutar se ve en vivo.
   - En Analizar va en una pestaña nueva, **Estados**, con la media de las réplicas.
   - Los colores son los de la baliza de la vista 3D (`ScenePalette.Light`): procesando `#2E8540`,
     preparando `#B7791F`, bloqueada `#C05621`, averiada `#A32932`, fuera de turno `#CBD7DF` y
     libre `#8FA3B1`.
   - Hay leyenda y los valores en %, para que no dependa solo del color.
3. **Informe.** En Analizar, el botón **Informe…** escribe un único archivo `.html` autocontenido, sin
   internet ni scripts externos, que se abre en cualquier navegador y se imprime a PDF. Contiene:
   - el nombre del proyecto y la fecha;
   - los ajustes de la corrida: horizonte, calentamiento, réplicas y semilla inicial;
   - los cuatro indicadores con su IC 95 %;
   - la tabla de elementos;
   - los estados de máquinas y las series principales como SVG;
   - la comparación de escenarios con su gráfica, si hay escenarios.

## Fuera de alcance

- Grabar video.
- Paneles que el usuario arma arrastrando gráficas.
- Histogramas y diagramas de Gantt; pueden venir después con los mismos datos.
- Exportar a Word o PDF directamente: necesitaría paquetes nuevos.

## No debe pasar

- Que las gráficas en vivo frenen la simulación. Con el panel visible y el refresco normal, la línea L1
  no debe caer más de un 5 %. Con el panel plegado no se dibuja nada.
- Que el informe muestre números distintos de los de la pantalla. Debe usar los mismos objetos de
  resultado.
- Que un nombre de elemento o de proyecto con `<`, `&` o comillas rompa el HTML. Todo texto se escapa.

## Enfoques considerados

1. **Reutilizar `RunSession.Series` y el dibujo propio de `SeriesChart` (elegido).** Los datos ya
   existen y no se necesitan paquetes.
2. **Una librería de gráficos** (LiveCharts, OxyPlot). Es más rápida de montar, pero agrega un paquete,
   cosa que `AGENTS.md` no permite sin permiso, y otro estilo visual. Se descarta.
3. **Formato del informe:** se elige HTML. PDF o Word necesitarían librerías; HTML se imprime a PDF
   desde el navegador y sirve también por correo.

## Decisiones

- El tiempo bloqueado ya existe en el motor: `BlockedTime` en `NetworkSnapshot`. La ventana de
  resultados (`WindowStatistics`/`NodeWindow`) necesita una fracción `BlockedFraction` nueva,
  calculada igual que `DownFraction`. «Libre» es lo que queda hasta el 100 %.
- El informe usa el formato numérico de la cultura del usuario, igual que los CSV de
  `ResultsCsv`, y escribe las fechas en formato largo en español.
- El informe se arma en Application (`Analysis/ResultsReport.cs`), sin WPF, para probarlo como texto.
  Desktop solo pide la ruta y escribe el archivo.

## Orden sugerido de tareas para el plan

1. `BlockedFraction` en la ventana y el resumen, con pruebas sobre una línea con bloqueo conocido.
2. Control de barras de estados y pestaña **Estados** en Analizar.
3. Panel de gráficas en vivo en Ejecutar: plegable, sin dibujar cuando está plegado.
4. Medición de L1 con el panel visible y plegado.
5. `ResultsReport` en HTML con SVG: pruebas de contenido, escape de texto y cultura.
6. Botón **Informe…**, documentación (`EDITOR.md`, `DEVELOPMENT.md`, `ROADMAP.md`) y subida.

## Lo que decide quien implemente

- La disposición exacta del panel en Ejecutar, siguiendo `DESIGN.md`.
- El estilo del HTML del informe: tipografía sobria, imprimible en A4 y sin colores de fondo pesados.
