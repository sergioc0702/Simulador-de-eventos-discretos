# Instrucciones para agentes

Este archivo es para Codex u otro agente que trabaje en el proyecto. Léelo completo antes de empezar.

## El proyecto

Simulador de eventos discretos para Windows con editor de planta 2D y vista 3D. Se inspira en las
capacidades de FlexSim, pero es un producto propio: no copies nombres, iconos, textos ni el aspecto de
FlexSim.

- .NET 10, C#, WPF. Solución: `Simulador.slnx`.
- Capas: `Simulador.Model` (definiciones inmutables y validación) → `Simulador.Engine` (motor de
  eventos) → `Simulador.Application` (proyecto, edición con deshacer, ejecución, análisis) →
  `Simulador.Infrastructure` (archivos JSON versionados) → `Simulador.Desktop` (WPF).
- Pruebas xUnit en `tests/`, una carpeta por capa.
- Documentación: `README.md`, `DESIGN.md` (aspecto), `docs/ARCHITECTURE.md`, `docs/EDITOR.md`
  (manual de uso), `docs/PERSISTENCE.md` (formatos de archivo), `docs/DEVELOPMENT.md` (registro por
  incremento, el más nuevo arriba) y `docs/ROADMAP.md`.

## Reglas

1. **Verificar antes de dar algo por hecho.** Ejecuta
   `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Verify.ps1`. Debe terminar con
   0 advertencias, 0 errores y todas las pruebas correctas.
2. **Primero la prueba.** Escribe la prueba, comprueba que falla, implementa y comprueba que pasa.
3. **Sin paquetes NuGet nuevos ni descargas** sin permiso del usuario.
4. **Idiomas.** Textos de la interfaz, mensajes de error y documentación en español. Los mensajes
   dicen qué está mal y cómo corregirlo. Código, nombres y comentarios en inglés, como el resto del
   proyecto.
5. **Formatos de archivo.** El escritor usa la versión más baja que conserve el contenido; el lector
   acepta todas las anteriores. Cada versión nueva va en `docs/PERSISTENCE.md` y tiene pruebas de ida
   y vuelta.
6. **Reproducible.** La misma semilla da los mismos resultados, sin importar el número de núcleos ni
   el orden de ejecución. El motor no usa el reloj del sistema ni un `Random` compartido.
7. **Interfaz fluida.** Las corridas van fuera del hilo de la interfaz. No valides la red completa en
   cada edición.
8. **Cada incremento** añade su entrada en `docs/DEVELOPMENT.md` (qué se hizo, decisiones, pruebas y
   total de pruebas), actualiza `docs/ROADMAP.md` y los documentos de usuario que cambien.
9. **Git.** Trabaja en tu carpeta y en tu rama, como dice
   `docs/superpowers/plans/2026-12-05-coordinacion-codex.md`. Haz un commit por tarea del plan con
   mensaje `tipo: descripción` en español (`feat`, `fix`, `docs`, `refactor`, `test`), siempre con
   Verify en verde. Al terminar un incremento, intégralo en `programa-flexsim` con el protocolo de la
   coordinación. No hagas push si el usuario no lo pide. No reescribas historia: nada de
   `push --force`, `reset --hard` ni rebase de lo integrado.
10. **Si el plan no encaja con el código**, no improvises un cambio grande. Escribe el problema en la
    sección «Notas de ejecución» al final del plan y elige la opción más pequeña que cumpla el diseño.
11. Marca cada paso `- [x]` en el plan cuando lo termines, para que se pueda retomar.

## Cola de trabajo, en este orden

1. **Correcciones de la revisión y guardar lo pendiente.**
   Plan: `docs/superpowers/plans/2026-12-04-review-fixes.md`.
2. **Experimentos en lote.**
   Diseño: `docs/superpowers/specs/2026-12-04-batch-experiments-design.md`.
   Plan: `docs/superpowers/plans/2026-12-04-batch-experiments.md`.
3. **Lógica propia: etiquetas, expresiones y disparadores.**
   Diseño: `docs/superpowers/specs/2026-12-04-custom-logic-design.md`.
   Todavía no tiene plan: escríbelo primero en `docs/superpowers/plans/2026-12-04-custom-logic.md`,
   con el mismo formato que los anteriores, y después impleméntalo.
4. **Gráficas en vivo e informe.**
   Diseño: `docs/superpowers/specs/2026-12-04-live-charts-report-design.md`.
   Igual que el 3: primero el plan, después la implementación.

No empieces un punto hasta terminar, verificar y subir el anterior.

Los cuatro puntos anteriores ya están hechos. Lo siguiente es el programa por niveles de
`docs/superpowers/specs/2026-12-05-flexsim-capabilities-program-design.md`. Cada incremento tiene su
diseño corto en `docs/superpowers/specs/`.

## Trabajo en paralelo con Claude (desde el 5 de diciembre de 2026)

Claude y Codex avanzan el programa a la vez, cada uno en su rama. Lee primero
`docs/superpowers/plans/2026-12-05-coordinacion-codex.md`: carpetas, ramas, quién toca qué,
versiones del formato, cómo se integra y cómo se mide L1 (`scripts/Compare-L1.ps1`).

Cola de Codex, en este orden:

1. **Incremento 43: reglas de envío completas y jalar piezas.**
   Diseño: `docs/superpowers/specs/2026-12-05-routing-pull-design.md`.
   Plan: `docs/superpowers/plans/2026-12-05-routing-pull.md`.
2. **Incremento 49: gráficas de curso.**
   Diseño: `docs/superpowers/specs/2026-12-05-course-charts-design.md`.
   Plan: `docs/superpowers/plans/2026-12-05-course-charts.md`.

Claude hace los incrementos 42, 45 y 47. No empieces el 49 hasta integrar el 43.
