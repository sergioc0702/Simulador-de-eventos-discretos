# Plan del incremento 55

[Diseño del plano calibrado](../specs/2026-12-07-calibrated-plan-design.md).

## Tarea 1 · Plano calibrado, anotaciones y vistas

- [x] Escribir primero pruebas de calibración con una segunda distancia, historial y persistencia v17.
- [x] Implementar las operaciones de plano en Application y la traducción a JSON en Infrastructure.
- [x] Conectar las herramientas de captura y dibujo al plano 2D y comprobar el recorrido de escritorio.
- [x] Actualizar los manuales, ejecutar Verify y medir L1 antes de integrar.

## Notas de ejecución

La imagen se calibra desde el origen del plano. Las anotaciones se colocan en coordenadas de la planta y se recomienda dibujarlas después de calibrar. Los muros son referencias visuales. La memoria de la imagen se comparte entre la escala anterior y la nueva durante una recalibración. El escritor conserva la versión mínima en los proyectos sin plano.

Verify aprobó 1642 pruebas con cero advertencias y errores. L1 se comparó contra `main`, rama principal desde el cierre de `programa-flexsim`, y registró −2,4 %.
