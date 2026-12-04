# Análisis: series, exportación y escenarios – plan

> Ejecución nativa (superpowers:executing-plans). Sin commits.

**Goal:** series por intervalos, exportación CSV y comparación de escenarios en Analizar.
**Spec:** docs/superpowers/specs/2026-12-04-analysis-series-export-scenarios-design.md · **Stack:** C# .NET 10, WPF, xUnit.

## Global Constraints

- Medir por intervalos no cambia resultados: mismas pruebas, mismos números.
- Memoria de las series fija: 200 intervalos × medidas, sin importar horizonte, eventos o réplicas.
- Textos en español. Sin commits.

## Review Focus

- Pausar, avanzar por eventos y parar en un tiempo dejan la misma serie que una corrida seguida. → Task 1.
- Calentamiento que cae dentro de un intervalo, parada justo en un límite, réplica que falla. → Task 1.
- CSV abierto en Excel en español: separador `;`, coma decimal, acentos, nombres con `;` o comillas. → Task 2.
- Escenarios con distinto número de réplicas o semillas: Welch, no pareada. → Task 2.
- Escenario sin la máquina elegida: «—», no error. → Task 3.

### Task 1: Application – series
`SeriesKind`, `SeriesMeasure`, `RunSeries`, `SeriesRecorder` (límites `k·H/200`, `MoveTo`);
`ProjectRunner` suma las series de las réplicas terminadas; `RunSession` graba la réplica 1 al correr, al
dar pasos, al llegar al calentamiento y al terminar. Pruebas `SeriesTests` (valores en modelos
deterministas, media de réplicas, sesión = corrida seguida, resultados sin cambios).

### Task 2: Application – CSV y escenarios
`ResultsCsv` (tablas elementos, tipos, réplicas, series, escenarios; cultura y comillas) y
`ScenarioComparison` (pareada / Welch, «clara»). Pruebas `ResultsCsvTests`, `ScenarioComparisonTests`.

### Task 3: Desktop
Pestañas «Series» (control `SeriesChart`, medida elegida, calentamiento sombreado) y «Escenarios»;
«Exportar…» (diálogo y archivos) y «Guardar como escenario»; capturas `--capture-series` y
`--capture-scenarios`. Pruebas de escritorio.

### Task 4: Documentación y cierre
STATISTICS, EDITOR, ROADMAP punto 9, DESIGN.md, DEVELOPMENT Incremento 28, Verify.ps1.
