# Incremento 54 · Plan de bibliotecas propias

- [x] Probar la copia de referencias internas en expresiones de proceso, envío, jalar y disparadores. Usar el analizador para reconocer los identificadores y conservar el resto del texto al pegar.
- [x] Implementar y probar en Infraestructura el archivo de celda con nodos y posiciones relativas, validación de dependencias, reconocimiento de versión y reemplazo atómico. Reutilizar la representación JSON de nodos del proyecto.
- [x] Incorporar los comandos de guardar selección e insertar archivo en Construir. Probar en el modelo de vista la doble inserción, selección, historial y reapertura del proyecto.
- [x] Actualizar manuales, registro y hoja de ruta. Ejecutar Verify en Release.

## Notas de ejecución

La validación del modelo admite conexiones abiertas únicamente al leer o guardar una celda. La validación del proyecto completo mantiene los requisitos de la corrida. Verify en Release pasó las 1.606 pruebas.

Al incorporar las tablas globales de la revisión `c97cdf3`, se reprodujo y corrigió el remapeo del nombre especial `tabla`. La nueva prueba conserva el prefijo de consulta, traduce los índices y comprueba la asignación a una etiqueta de objeto. Verify pasó 1.622 pruebas.
