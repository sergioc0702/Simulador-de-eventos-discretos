# Ventanas secundarias del simulador

## Diseño

Aplicar el lenguaje de Construir a los flujos de configuración, seguimiento y análisis. En un lateral estrecho se debe poder elegir la sección, editar un valor y aplicar cambios. Los editores tabulares sitúan al usuario en la celda nueva o incorrecta. Las acciones que dependen de una selección solo están disponibles cuando proceden. En Analizar, agrupar las vistas por tarea y distinguir una corrida pendiente de un escenario guardado.

## Tarea · Edición y consulta en las ventanas secundarias

- [x] Reproducir los obstáculos mediante pruebas de escritorio y del ajuste de distribuciones.
- [x] Ajustar configuración, formularios y herramientas de planta.
- [x] Ordenar las vistas de análisis y facilitar la vuelta desde los paneles de simulación.
- [x] Revisar las ventanas, actualizar el manual y ejecutar Verify y la comparación L1.
- [x] Integrar en main local y publicar el ejecutable.

## Notas de ejecución

La aplicación WPF de las pruebas de ventanas comparte un hilo STA por clase. Cada prueba abre y cierra sus propias ventanas. La navegación de análisis se ha separado de la ventana principal para poder modificarla junto a sus tablas y gráficas.

La comparación L1 en 15 pares registró 1 255 974 eventos/s en la base y 1 303 991 en la versión actual. La variación pareada fue de +1,0 %.
