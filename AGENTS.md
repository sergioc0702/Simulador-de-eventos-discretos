# Instrucciones para agentes

Lee este archivo completo antes de trabajar. Contexto revisado el 9 de diciembre de 2026.
La petición vigente del usuario determina la tarea y el alcance.

## Antes de empezar

1. Comprueba la carpeta y el estado con `git status --short --branch`, `git log -5 --oneline`
   y `git worktree list`. Conserva los cambios ajenos que encuentres.
2. Lee `docs/ARCHITECTURE.md`, `docs/EDITOR.md` y la entrada más reciente de
   `docs/DEVELOPMENT.md`.
3. Consulta `README.md` para instalación y comandos, `DESIGN.md` para la interfaz y
   `docs/PERSISTENCE.md` si cambias datos guardados.
4. Si ejecutas un plan, lee también su diseño y sus «Notas de ejecución». Contrasta sus pasos
   con el código actual antes de modificarlo.

## Estado actual

El proyecto es un simulador de eventos discretos para Windows, en C# sobre .NET 10 y WPF.
La solución es `Simulador.slnx`. El SDK se fija en `global.json`, actualmente 10.0.404 con
`rollForward: latestPatch`. La publicación portátil se genera para Windows x64.

Los incrementos 41 a 60 están integrados, incluidos los trabajos 42, 44, 45, 46 y 47 que se
recuperaron después. También están integrados el rediseño de Construir, las subinterfaces y la
guía de instalación del README. Como referencias del historial, `778ff14` contiene las mejoras
de subinterfaces y `7473626` la guía de instalación.

La última verificación completa aprobó **2075 pruebas**, con **0 advertencias y 0 errores**.
Es una referencia del estado revisado. Ejecuta las comprobaciones de tu cambio y comunica el
resultado real.

### Funciones disponibles

- Editor de planta 2D y vista 3D de la misma planta, selección y movimiento, conexiones, grupos,
  bibliotecas de objetos, deshacer/rehacer y copiar/pegar.
- Personas y sendas peatonales, entradas de líquido, tanques, válvulas y tuberías por litro.
- Fuentes, colas, máquinas, lotes, etapas, ensamblaje y contenedores, averías, preparaciones y
  calendario con horarios compartidos y festivos.
- Distribuciones reproducibles, ajuste a datos, reglas de envío y jalar piezas, tipos de producto,
  atributos numéricos, etiquetas, expresiones, disparadores, mensajes y temporizadores.
- Operarios con despacho de tareas, transportadores y AGV con batería y recarga, cintas con sensores
  y estaciones, almacenes con pedidos y pasillos con sentido único y exclusión.
- Sesión de corrida con pausa, continuación, paso y reinicio, velocidad, animación 2D/3D,
  agenda, bitácora y puntos de parada.
- Parámetros, tablas globales, intercambio de datos con Excel, variantes, medidas e hitos,
  barridos, optimización, experimentos guardados y lienzo de fichas con subflujos.
- Calentamiento y réplicas, gráficas en vivo y de curso, comparación de escenarios, exportación CSV
  e informe HTML.

El detalle del alcance está en `docs/EDITOR.md` y `docs/ROADMAP.md`. Algunas listas históricas
de pendientes describen funciones incorporadas después. Comprueba el registro y el código.
Para la próxima entrega, sigue la petición del usuario y el diseño correspondiente.

### Interfaz vigente

La aplicación organiza el trabajo en **Construir**, **Simulación** y **Analizar**.

- Construir prioriza el plano. Biblioteca y Modelo comparten el lateral izquierdo. Propiedades
  ocupa el derecho. Los laterales se fijan, se superponen o se separan en ventanas y F11 recupera la distribución al salir
  de pantalla completa. Las preferencias se guardan en
  `%LocalAppData%/Simulador/workspace.json`.
- El plano guía la elección de origen y destino al conectar. El diagnóstico de Construir localiza
  salidas requeridas pendientes. Propiedades permite navegar entre los equipos conectados.
- Configuración usa un selector de sección para Corrida, Parámetros, Tablas, Variantes y Medidas.
  Aplicar configuración permanece visible al recorrer el formulario de corrida.
- Analizar agrupa resultados, gráficas y comparaciones en un lateral. Guardar escenarios pertenece
  a su propia vista. Los monitores de Simulación se pueden cerrar desde su cabecera.
- Los editores tabulares enfocan la nueva fila y la celda que necesita corrección. Cambiar los
  tiempos medidos invalida el ajuste estadístico anterior.

Conserva el lenguaje visual de `DESIGN.md`, las acciones accesibles por teclado, los borradores
y el comportamiento de guardado. Revisa cambios visuales en ventanas compactas y amplias.
FlexSim sirve como referencia funcional. El producto mantiene su identidad, textos y recursos propios.

## Arquitectura y organización

| Proyecto | Responsabilidad |
|---|---|
| `Simulador.Model` | Definiciones inmutables y validación del modelo. |
| `Simulador.Engine` | Calendario de eventos y estado de cada corrida. Depende de Model. |
| `Simulador.Application` | Edición, historial, proyectos, ejecución y análisis. Depende de Engine y Model. |
| `Simulador.Infrastructure` | Archivos JSON e intercambio de datos. Implementa contratos de Application. |
| `Simulador.Desktop` | Interfaz WPF y composición de servicios. Depende de Application e Infrastructure. |

- El motor usa la biblioteca estándar de .NET. `src/` conserva su implementación sin paquetes NuGet.
  Las pruebas xUnit están en `tests/`, por capa.
- Reutiliza los servicios y comandos existentes. Separa las responsabilidades por función y evita
  ampliar la ventana o el modelo de vista principal con lógica que corresponde a otro componente.
- En Desktop, los controles viven en `Controls/`, los modelos de vista en `ViewModels/`, los
  servicios en `Services/` y los estilos compartidos en `Themes/Workspace.xaml`.
  `Controls/AnalysisPanel.xaml` contiene la interfaz de análisis.
- La composición se realiza en `App.xaml.cs`. Las ventanas y modelos de vista reciben sus
  servicios por constructor. Model y Engine se mantienen independientes de WPF y de la E/S.
- Cada corrida tiene su propio estado. La misma semilla reproduce los resultados. El motor utiliza
  sus flujos aleatorios por elemento y propósito.
- Las corridas se ejecutan fuera del hilo de interfaz. Conserva las actualizaciones locales y el
  refresco acotado. Perfila antes de atribuir una lentitud a un componente. Evita validar la red
  completa o reconstruir la geometría en cada edición.

## Reglas de cambio

1. Escribe primero una prueba significativa para una función nueva o una corrección de comportamiento.
   Comprueba el fallo, implementa y verifica el resultado.
2. Los textos de interfaz, errores, documentación y commits van en español. El código, sus nombres
   y comentarios siguen el inglés empleado en el proyecto. Los errores explican cómo corregirlos.
3. Instalar paquetes, añadir dependencias NuGet o descargar herramientas requiere autorización.
4. El escritor JSON usa la versión mínima que conserva el contenido. Mantén la lectura de las
   versiones anteriores admitidas. La versión más alta documentada actualmente es la 33.
   Consulta `docs/PERSISTENCE.md` y el mapeo antes de cambiarla. Cada versión nueva requiere
   documentación y pruebas de ida y vuelta.
5. Cada incremento de producto actualiza `docs/DEVELOPMENT.md`, con la entrada más reciente arriba,
   `docs/ROADMAP.md` y los manuales afectados. Registra decisiones, pruebas y mediciones reales.
6. Ejecuta los planes tarea por tarea y marca `- [x]` al terminar cada paso. Si algo no encaja,
   documenta el desajuste en «Notas de ejecución» y elige la solución más pequeña que cumpla el diseño.
7. Incluye en Git los archivos propios del proyecto. Los ejecutables publicados, `artifacts/`,
   `bin/`, `obj/` y capturas locales permanecen fuera del repositorio.

## Pruebas y verificación

Desde la raíz, en PowerShell, ejecuta antes de dar una entrega por terminada o crear su commit.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Verify.ps1
```

Debe terminar con todas las pruebas aprobadas, 0 advertencias y 0 errores. El script compila la
solución en Release y ejecuta todas las suites. Comunica cualquier fallo pendiente y su causa.

Para pruebas de Desktop, usa `TestServices.Projects()` y una clase privada
`Dialogs : IWindowDialogs` según las pruebas existentes. Las pruebas de ventanas
`WorkspaceLayoutTests` comparten el fixture `DesktopDispatcher` y ejecutan sus acciones con
`OnDesktop` sobre un hilo STA. Reutiliza ese patrón para las pruebas de interfaz.

Si la entrega requiere la comparación L1, guarda el commit base antes de editar y úsalo
explícitamente. El valor predeterminado del script sigue apuntando a la antigua rama de integración.

```powershell
$baseRef = git rev-parse HEAD
# Conserva este valor como base de la entrega antes de modificar el producto.
# Al verificar el cambio, utiliza el mismo valor.
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Compare-L1.ps1 -BaseRef $baseRef -Pairs 15
```

La variación pareada debe ser de −3 % o mejor para integrar la entrega. Registra los resultados
medidos. Ejecuta las mediciones sin otras compilaciones o capturas simultáneas que alteren la carga.

## Ejecutar y publicar

`README.md` contiene la guía completa para instalar el SDK, descargar el proyecto y resolver
problemas. Los comandos principales son los siguientes.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Desktop.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Publish-Desktop.ps1
```

Publicar genera `artifacts/desktop-history/Simulador.Desktop.exe` con su runtime y archivos de
soporte. `Abrir-Simulador.cmd` abre esa publicación. Después de modificar Desktop, vuelve a publicar
si la entrega debe quedar disponible en el lanzador. Para distribuirla, conserva toda la carpeta.

## Git y contexto histórico

- **La rama principal y de integración vigente es `main`.** El usuario pidió concentrar allí el
  trabajo y dejarla como única rama permanente.
- En este equipo, la carpeta de trabajo de main es
  `C:\Users\sergio\Desktop\Simulador tipo FlexSim\Simulador-codex`.
  Comprueba el estado real antes de operar. Hay otras carpetas de worktree históricas con HEAD separado.
- Si necesitas aislamiento, usa un worktree temporal. Integra el trabajo verificado en main y
  elimina la rama temporal solo después de comprobar que está integrada.
- Usa un commit por tarea con mensaje `tipo: descripción` en español, con Verify en verde.
  Conserva el historial integrado.
- Haz push cuando el usuario lo solicite. Comprueba la URL del remoto y el estado de la rama.
  El repositorio es `https://github.com/sergioc0702/Simulador-de-eventos-discretos`.
- Los planes del 4 y 5 de diciembre y el reparto entre Claude y Codex documentan trabajo ya integrado.
  La antigua `programa-flexsim` y las colas de incrementos 43 y 49 son contexto histórico.
  Los diseños y las notas de aquellos planes siguen siendo referencias para sus funciones.
- Para retomar la interfaz reciente, consulta
  `docs/superpowers/plans/2026-12-07-espacio-construir.md` y
  `docs/superpowers/plans/2026-12-08-subinterfaces.md`, ambos terminados.
