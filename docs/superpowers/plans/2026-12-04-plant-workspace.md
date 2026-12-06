# Plano a todo ancho

**Objetivo.** Empezar en la planta con todo el ancho disponible. Abrir los objetos, la lista y el
inspector cuando hagan falta. Ofrecer pantalla completa con `F11` en Construir y Ejecutar.

**Diseño.** Los paneles se superponen al plano y conservan su cámara. El menú `+ Objeto` permite
buscar, agregar con clic o Intro, arrastrar en 2D y fijar el menú para seguir agregando. La lista
busca por nombre o tipo y centra el elemento elegido en la vista activa. El inspector conserva
sus pestañas y los comandos siguen pasando por el editor actual. La pantalla completa conserva la
cinta de herramientas y recupera el estado anterior de la ventana al salir.

### Tarea única. Organizar y comprobar el espacio de trabajo

- [x] Escribir en `WorkspaceLayoutTests` pruebas para una ventana de 1000 × 620, el ancho con
  paneles abiertos, la búsqueda, el alta, el inspector, el centrado y el atajo `F11`.
- [x] Ver fallar las pruebas antes de editar la ventana.
- [x] Implementar la composición en `MainWindow.xaml` y `WorkspaceRibbon.xaml`. Separar la lógica
  de ventana en `MainWindow.Workspace.cs` y el menú en `PlantObjectPalette`.
- [x] Comprobar la ventana compacta, el modo Ejecutar y la recuperación al salir de pantalla completa.
- [ ] Ejecutar Verify, repetir la medición 2D y documentar los resultados.

## Notas de ejecución

- La entrega es de escritorio WPF. El historial del editor y el formato de proyecto siguen siendo
  los mismos.
- La comprobación del ancho falló sobre la ventana de tres columnas. La primera ejecución con la
  nueva composición aprobó la prueba de escritorio.
- El primer perfil detectó que la lista y el inspector seguían enlazados al estar plegados. Se
  comprobó primero ese caso en la prueba de ventana y se activaron sus enlaces solo al mostrarlos.
- El árbol de trabajo ya contenía cambios locales de los incrementos 37 a 39, incluidos los
  controles, el tema y la ventana que usa esta entrega. El incremento se conserva en esa copia.
