# Incremento 51 · Tablas y listas globales

Diseño en [Tablas y listas](../specs/2026-12-06-global-tables-design.md).

- [x] Probar primero dos entradas con la misma tabla, su edición y lectura en expresiones.
- [x] Implementar el catálogo inmutable, validación, referencias de entrada y consulta por índices.
- [x] Probar y conectar edición con historial, JSON v15 y panel de escritorio.
- [x] Actualizar manuales, verificar con Verify y comparar L1 antes de integrar.

## Notas de ejecución

La lista utiliza la representación de una tabla con una columna. Los índices se cuentan desde uno. Verify pasó las 1605 pruebas sin advertencias ni errores. L1 obtuvo 2 305 773 eventos/s en la base y 2 427 968 en la rama, con una variación pareada de −2,8 %.
