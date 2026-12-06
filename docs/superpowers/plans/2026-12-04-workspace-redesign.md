# Rediseño del espacio de trabajo

**Objetivo.** Hacer reconocibles las acciones de edición, ejecución y análisis en una estación de
trabajo de escritorio. Un encabezado oscuro separa proyecto, modos y acciones de archivo. El plano
sigue siendo el centro y la cinta de herramientas aprovecha el ancho completo.

**Alcance.** Organización visual, estilos WPF y navegación por los controles ya disponibles.
Se preservan los comandos, los atajos, los datos y sus capas. La biblioteca debe dejar espacio para
la lista de la planta incluso con la sección de lógica abierta. El análisis usa una banda de
indicadores y pestañas con selección visible. Sin paquetes ni recursos externos.

### Tarea 1: rediseñar y comprobar la ventana

- [x] Crear y ver fallar una prueba WPF para la cinta, la biblioteca y los modos en la ventana mínima.
- [x] Implementar el encabezado, la cinta, las áreas de trabajo y los estilos reutilizables.
- [x] Revisar capturas de Construir, Ejecutar y Analizar y comprobar la ventana de 1000 × 620.
- [x] Ejecutar Verify y actualizar el diseño, el manual y el registro.

## Notas de ejecución

- El directorio ya contenía cambios locales de los incrementos 37 y 38 antes del rediseño. El
  rediseño queda aplicado en esa copia de trabajo, sin agrupar esos cambios en un commit.
- La primera verificación del estado previo tuvo un fallo intermitente en una prueba de
  temporización. La verificación del rediseño pasó las 1195 pruebas.
- Se comprobaron capturas de Construir, Ejecutar, Analizar, Medidas y 3D. El armado 2D tuvo una
  mediana de 3,77 s con 120 elementos y 100 conexiones.
