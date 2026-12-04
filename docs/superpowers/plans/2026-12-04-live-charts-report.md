# Gráficas en vivo e informe — plan de implementación

> **Para agentes:** sigue `AGENTS.md`. Ejecuta las tareas en orden y marca cada paso `- [x]` al
> terminarlo.

**Objetivo:** mostrar series y estados durante la ejecución, y exportar un informe HTML imprimible
con los mismos resultados que se consultan en Analizar.

**Arquitectura:** Application calcula estados, presenta las cifras compartidas y genera el HTML.
Desktop reutiliza `SeriesChart`, dibuja las barras de estados y escribe el informe en la ruta elegida.
La publicación del motor y la colección de intervalos mantienen su frecuencia actual.

**Tecnología:** .NET 10, WPF y xUnit. Informe HTML y SVG autocontenidos. Sin paquetes nuevos.

**Diseño:** `docs/superpowers/specs/2026-12-04-live-charts-report-design.md` (léelo antes de empezar).

## Restricciones globales

- El panel plegado no presenta datos ni dibuja gráficas. El abierto usa el refresco normal y la
  serie de 200 intervalos existente.
- Se muestran leyenda y porcentajes sin depender del color. Se usan los datos de las réplicas
  terminadas para Analizar.
- El informe escribe un archivo HTML con cifras localizadas, texto escapado y gráficos SVG.
- En cada tarea de código confirma el rojo, después el verde, ejecuta Verify y haz un commit en
  español. Publica el plan completo al cerrarlo.

### Tarea 1: medir la fracción bloqueada

**Archivos:** `Application/Execution/Experiment.cs` y pruebas de Application.

- [x] **Paso 1:** prueba una línea con bloqueo de duración conocida y un resumen de réplicas.
  Confirma el rojo.
- [x] **Paso 2:** calcula `BlockedFraction` por ventana y su estimación por elemento en el resumen.
- [x] **Paso 3:** confirma el verde, ejecuta Verify y haz el commit.

### Tarea 2: representar estados y añadir la pestaña Estados

**Archivos:** `Application/Analysis/`, `Desktop/Controls/`, `ResultsViewModel` y `MainWindow.xaml`.

- [x] **Paso 1:** prueba los porcentajes y la media de réplicas, y que la barra se dibuja con los
  colores previstos. Confirma el rojo.
- [x] **Paso 2:** proyecta estados para instantáneas y experimentos, añade la barra con leyenda y
  porcentajes y enlaza la pestaña Estados.
- [x] **Paso 3:** confirma el verde, ejecuta Verify y haz el commit.

### Tarea 3: mostrar gráficas durante la corrida

**Archivos:** `Desktop/ViewModels/`, `SeriesChart`, `Desktop/Controls/` y `MainWindow.xaml`.

- [x] **Paso 1:** prueba panel plegado, proyección de las cuatro gráficas y cambios de selección
  en pausa. Confirma el rojo.
- [x] **Paso 2:** añade el panel plegable a Ejecutar. Reutiliza la publicación de series y el control
  de estados. El panel cerrado no calcula filas ni renderiza controles.
- [x] **Paso 3:** confirma el verde, ejecuta Verify y haz el commit.

### Tarea 4: medir el panel visible y plegado en L1

**Archivos:** `scripts/Measure-LiveCharts.ps1` y soporte de medición de escritorio.

- [x] **Paso 1:** prepara una medición repetible del flujo L1 de referencia con la ventana WPF,
  el refresco normal y el panel alternativamente visible y plegado.
- [x] **Paso 2:** mide los eventos por segundo y registra las medianas. Si la caída supera el 5 %,
  aísla el costo, corrige y repite.
- [x] **Paso 3:** ejecuta Verify y haz el commit.

### Tarea 5: generar el informe HTML

**Archivos:** `Application/Analysis/ResultsReport.cs` y pruebas de Application.

- [x] **Paso 1:** prueba contenido obligatorio, gráficos SVG, comparación condicional, caracteres
  especiales y números y fecha según la cultura. Confirma el rojo.
- [x] **Paso 2:** crea el informe con los resultados compartidos y el formato para imprimir.
  La comparación usa la referencia y la medida elegidas en Escenarios.
- [x] **Paso 3:** confirma el verde, ejecuta Verify y haz el commit.

### Tarea 6: exportar desde Analizar, documentar y subir

**Archivos:** interfaz de diálogos, ViewModel de escritorio, `MainWindow.xaml` y documentación.

- [x] **Paso 1:** prueba que Informe se habilita con un resultado terminado, escribe el archivo
  elegido y conserva el estado al cancelar el diálogo. Confirma el rojo.
- [x] **Paso 2:** conecta el botón «Informe…» en Analizar. Comprueba la vista en vivo, los estados
  y el archivo de informe. Actualiza EDITOR, DEVELOPMENT y ROADMAP.
- [x] **Paso 3:** confirma el verde, ejecuta Verify, haz el commit y ejecuta `git push origin main`.

## Notas de ejecución

- Tarea 2: los contadores del motor pueden coincidir, por ejemplo con varios puestos de máquina.
  Cuando su suma supera el 100 %, se ajustan proporcionalmente para la barra. «Libre» completa
  el 100 % cuando queda tiempo. Se calcula por réplica antes de promediar.
- Tarea 2: las capturas de Series y Escenarios seleccionaban la pestaña por índice. Se cambió a
  selección por nombre al insertar Estados.

- Tarea 4: la línea L1 se ejecuta en una ventana WPF con el modo «Máxima» y refresco normal. Se
  alternó el estado del panel en 9 pares tras calentar ambos modos. Con 2 000 000 de eventos por
  corrida, las medianas fueron 3,159 millones de eventos/s plegado y 3,116 millones visible
  (−1,37 %). Hubo al menos un refresco intermedio por corrida visible y ninguno con el panel plegado.

- Tarea 5: se movió la presentación de indicadores y filas de elementos a Application para que
  Analizar y el HTML usen el mismo formato. La gráfica de escenarios conserva la medida y
  referencia elegidas. Con más de 12 escenarios se reparte en figuras con la misma escala.
- Tarea 6: la comprobación visual mostró que la cuarta gráfica quedaba cortada en la ventana
  habitual. Se redujo la altura de cada gráfica y se repitieron los 9 pares de L1. Las medianas
  finales fueron 2,364 millones de eventos/s plegado y 2,373 millones visible (+0,37 %).
  Hubo al menos tres refrescos intermedios por corrida visible.
