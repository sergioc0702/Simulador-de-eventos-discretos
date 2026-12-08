# Rediseño del modo Construir

## Diseño acordado

Construir una línea desde la biblioteca, conectar sus equipos y ejecutar desde el plano. El Inspector presenta las propiedades de la selección. Configuración reúne la corrida, el calendario, los parámetros, las tablas, las variantes y las medidas. Ambos paneles se alternan en el mismo borde y conservan la cámara. Ejecutar y Analizar conservan sus herramientas.

## Tarea 1 · Edición desde el plano

- [x] Ampliar la prueba WPF de ventana compacta con el acceso a Configuración, el contexto de máquina, la conservación de borradores y la vuelta al plano. Comprobar el fallo antes de cambiar la interfaz.
- [x] Reorganizar la cinta y extraer los controles de configuración y opciones avanzadas de la máquina. Usar los comandos y modelos de vista existentes.
- [x] Comprobar los paneles, la ejecución y las capturas de la ventana WPF. Actualizar el manual y el registro.
- [x] Ejecutar Verify, comparar L1 con la base e integrar la tarea en main.

## Notas de ejecución

La rama de integración vigente es main. Esta entrega de interfaz precede a la validación de la planta de queso.

La prueba de cambio de equipo reprodujo un desplazamiento residual de 807 DIP. El Inspector vuelve al inicio al cambiar de selección. En la compilación de base falló una vez la prueba de cambio de velocidad que usa el reloj real; pasó al repetirla de forma aislada.
