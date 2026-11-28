# Registro de desarrollo

## Incremento 7, segunda entrega: selección y grupos

- Autorización: avanzar en la hoja de ruta paso a paso. Se entrega selección múltiple, portapapeles
  interno y acciones grupales antes de modificar el contrato de ejecución. Se mantiene la rama local
  existente y el lanzador; los pasos siguientes quedan explícitos en ROADMAP.md.
- Nuevas pruebas Application fallaron por ausencia de CopyNodes/Paste/MoveNodes/RemoveNodes. Tras
  implementar fragmentos inmutables y ampliar los cambios reversibles, pasan también las pruebas
  anteriores de historial. No se añadieron paquetes ni cambios en Engine/Model o JSON.
- NodeChange mezcla los índices originales en una pasada y MoveChange aplica todas las posiciones
  juntas. Evita reconstruir toda la definición por cada miembro. La prueba de 5.000 nodos restaura
  una eliminación de 2.500 índices alternos y luego pega/deshace ese grupo como un único paso.
- Desktop usa FrozenSet para selección y conserva solo el último EditorFragment; la edición está
  separada en MainViewModel.Editing y los gestos en GraphSurface.Input. Copiar/Pegar/Ctrl+A/C/Ctrl+V,
  Ctrl+clic y selección de área, arrastre/eliminación grupal y atajos nativos dentro de campos.
- Revisión independiente del historial, remapeo, validación y gestos: sin hallazgos importantes.
  La restauración de selección tras undo usa intersección mediante hash, evitando búsquedas por
  cada nodo seleccionado. Los cambios de selección cancelan gestos previos sin confirmar movimientos.
- Prueba manual real: Ctrl+A/C/V produjo 8 nodos/6 conexiones; arrastrar un miembro movió los cuatro
  de la copia; Supr eliminó el grupo, Ctrl+Z lo restauró y F5 produjo 8 salidas, WIP 0 y permanencia
  4 s. Undo/redo recuperó la referencia y su título limpio. Se cerró esa ventana de prueba sin
  cambios pendientes. Ctrl+clic, área y Escape no tienen todavía pruebas directas de ratón.
- Se inspeccionaron capturas nativas del caso de grupo y de ventana mínima 1000×620. La biblioteca
  incorpora desplazamiento y la barra de herramientas se ajusta en filas; el plano permite zoom.
- Verify.ps1 final: 192 pruebas aprobadas (78 Engine, 47 Persistence, 50 Application, 17 Desktop),
  build Release sin advertencias/errores. G1 añade un benchmark propio sin tocar el benchmark del
  motor: cinco procesos nuevos, 5.000 salidas, grupo de 2.500 y doce mutaciones con validación.
  Mediana 115,5996 ms; 17.949.672 bytes asignados por fase; diferencia gestionada tras GC 876.464
  bytes en cada muestra, con tres pasos de rehacer retenidos. No mide gráficos, rutas ni corridas,
  y no hay comparación antes/después. Datos, equipo y hashes en benchmarks/editor-group-baseline.json.
- Portátil actualizado en artifacts/desktop-history; captura del binario publicado con el caso
  de grupo finalizó con código 0 y actualiza editor-preview.png. Hoja de ruta/guía actualizadas;
  siguiente entrega prevista: sesión de corrida con pausa, continuar y avance por eventos.

## Incremento 7, primera entrega: deshacer y rehacer

- Alcance autorizado: historial acotado, botones y atajos; copiar/animación siguen pendientes.
  Se continúa en la rama local existente para mantener el lanzador y los entregables en su lugar.
- EditorChange contiene operaciones específicas de nodos, movimiento y configuración. EditorHistory
  mantiene hasta 100 entradas entre deshacer/rehacer y un identificador de revisión guardada.
  No retiene definiciones completas de planta por paso ni añade referencias desde Engine/Model a UI.
- Pruebas para orden/rutas/pesos/posiciones, eliminación, conexión, propiedades, punto guardado,
  ramas nuevas, operaciones equivalentes, errores y recorte a 100 pasos. Mover comparte la red
  inmutable actual; las entradas de movimiento solo guardan dos posiciones y el identificador.
- Desktop añade comandos, botones, Ctrl+Z/Ctrl+Y/Ctrl+Mayús+Z y Aplicar configuración. En campos
  de texto los atajos conservan el historial nativo; los botones trabajan sobre el modelo.
- Revisión independiente detectó confirmación parcial de formularios: un inspector válido y horizonte
  inválido descartaban rehacer antes de rechazar la operación. Se reprodujo RED mediante Assert.Same,
  se prevalidaron ambos grupos y la prueba pasó. Revisión de corrección cerrada sin otros hallazgos.
- Verify.ps1 final: 178 pruebas aprobadas (78 Engine, 47 Persistence, 42 Application, 11 Desktop),
  compilación Release sin errores/advertencias. Incluye bloqueo de comandos durante una corrida.
  Una ejecución previa de build falló por la ventana de prueba propia que mantenía el DLL abierto;
  se cerró únicamente ese proceso de prueba limpio y se repitió la verificación completa.
- Controles de historial inspeccionados en la ventana real (ambos desactivados al inicio). La ventana
  se minimizaba durante los intentos de interacción; no se afirma una prueba manual completa de los
  atajos. La captura nativa final del portátil ejecutó la referencia correctamente (código 0) y se
  inspeccionó visualmente. Las pruebas de comportamiento de comandos se ejecutan automáticamente.
- Portátil publicado en artifacts/desktop-history y lanzador actualizado. La versión anterior abierta
  con cambios pendientes permanece intacta; no se sustituye su ejecutable ni se descartan sus datos.
  Publish-Desktop acepta OutputDirectory para publicar sin sobrescribir una sesión en ejecución.
- No se repiten benchmarks del motor porque sus fuentes no cambian. El límite comprobado es de
  operaciones, no de bytes; la memoria de un paso depende de las conexiones afectadas.

## Incremento 6: editor mínimo 2D

- WPF nativo, biblioteca de cuatro elementos, plano de dibujo único, inspector, conexiones,
  configuración de corrida, guardado/apertura y tabla de resultados. Sin animación ni historial.
- EditorDocument coordina definiciones inmutables; ProjectRunner ejecuta en trabajador propio.
  Engine/Model conservan sus fuentes. Persistencia escribe v2 con layout y lee v1/v2.
- Pruebas RED→GREEN para edición y coordenadas; dos pruebas de regresión de resultados obsoletos
  fallaron antes de corregir los cambios de horizonte y propiedades pendientes.
- Cierre de Verify.ps1: 162 pruebas aprobadas (78 Engine, 47 Persistence, 34 Application,
  3 Desktop); compilación Release sin errores ni advertencias. Git diff --check sin problemas.
- Verificación manual real: ejecutar referencia (4 salidas, 4 s, 40 %), modificar máquina a 6 s
  (6 s, 60 %), rechazar capacidad cero, agregar cola de capacidad 2, conectarla a salida, ejecutar
  y guardar. Archivo de prueba comprobado: v2, 5 nodos, 5 posiciones y destino correcto.
- La prueba detectó el botón Aplicar recortado y una conexión interrumpida por cambios pendientes.
  Se corrigieron con pie fijo y conservación del origen al reemplazar el proyecto inmutable.
  Se repitieron conexión/guardado en la ventana corregida.
- La revisión independiente final se solicitó pero el agente falló por cuota del servicio;
  no se considera una revisión independiente aprobada. Revisión local de límites y contratos,
  pruebas automatizadas y comprobaciones manuales completadas.
- Publicación autónoma win-x64 verificada con ejecución de referencia/captura (código 0)
  y arranque visible del ejecutable sin invocar SDK. Se incluye lanzador y script reproducible.
- Muestra inicial de proceso con cuatro nodos: 142.061.568 bytes residentes y 75.235.328 privados.
  Es una observación única de arranque con WPF/runtime, no una prueba de carga ni un límite.
  Equipo/configuración en benchmarks/desktop-startup-sample.json. No se repitieron benchmarks
  del motor porque sus fuentes no cambiaron; falta medir interacción con planos grandes.
- Siguiente: completar herramientas de edición (copiar/deshacer), navegación accesible del plano,
  controles de visualización y pruebas de carga de interfaz antes de animación avanzada.

## Alcance acordado

Implementar únicamente calendario, contratos, pruebas y benchmark. Los incrementos 2–8 son
hoja de ruta; el usuario pidió avanzar paso a paso y evitar mezclar funciones antes de validarlas.

## Decisiones

- Repositorio nuevo en outputs/Simulador, rama feature/event-calendar; no había checkout que aislar.
- SDK 10.0.404 instalado localmente en work/dotnet; configuración global del sistema intacta.
- Mantener Model sin tipos ficticios y posponer Application/Infrastructure/Desktop.
- Cancelación cooperativa con excepción y conservación de eventos pendientes.
- Fallo de callback o límite temporal vuelve la corrida no reanudable.
- Double en segundos; menor prioridad numérica primero; horizonte exclusivo.
- xUnit solo para pruebas y benchmark pequeño sin dependencia externa de rendimiento.

## Evidencia de ejecución

- RED: 19 casos compilaron y fallaron con NotImplementedException del contrato aún vacío.
- GREEN: los mismos 19 casos pasaron con el calendario implementado.
- Primera compilación Release completa: cero advertencias y cero errores.
- Benchmark: cinco procesos Release, un millón de eventos por proceso, mediana 446,50 ms;
  10.000 pendientes al finalizar. Datos en docs/benchmarks/calendar-baseline.json.
- Revisión independiente: ningún hallazgo bloqueante. Revisor repitió las 19 pruebas.
- Se añadieron cuatro casos de cobertura sugeridos por la revisión: inserción dinámica por
  prioridad, cancelación por último callback, límite temporal entre llamadas mixtas y excepción
  de cancelación emitida desde un callback. Verificación final con Verify.ps1.

## Continuidad

Antes del próximo incremento, leer README y ARCHITECTURE, ejecutar Verify.ps1 y mantener los
contratos existentes o documentar explícitamente cualquier cambio. No comenzar el editor mientras
la línea generador/cola/máquina/salida no tenga resultados numéricos verificados.

## Incremento 2

- Se continúa en la rama existente sin crear otro checkout; el árbol inicial estaba limpio.
- Alcance: topología fija, FIFO ilimitada, una máquina, tiempos constantes y cantidad finita.
- Nuevas definiciones en Model y estado privado en Engine. No se cambió Simulation.
- RED: 14 pruebas nuevas fallaron con NotImplementedException de ProductionLineRun.
- GREEN: 37 pruebas en total aprobadas y compilación Release sin advertencias.
- Se verificó el ejemplo de consola: cuatro salidas, espera cero, permanencia 4 s y utilización 40 %.
- Se reprodujo un desbordamiento real en las medias al sumar duraciones muy grandes. Prueba RED
  confirmada y corrección con medias incrementales, sin historial ni sumas potencialmente infinitas.
- Se cubrieron errores al agendar una llegada posterior y al iniciar una entidad retirada de cola:
  ambos conservan entidades y vuelven la corrida no reanudable.
- Verificación final: 40 pruebas aprobadas, compilación sin advertencias y formato sin cambios.
- Revisión independiente cerrada sin bloqueos tras comprobar la corrección y los casos añadidos.
- L1 en cinco procesos: 1.000.000 entidades completadas y 2.000.000 eventos por proceso;
  tiempo mediano 296,30 ms, pico working set máximo 26.525.696 bytes, 232 bytes de asignaciones
  durante la fase medida (incluida instrumentación). Datos en production-line-baseline.json.

## Incremento 3

- Árbol inicial limpio; se continúa en la rama existente.
- Alcance: red conectable con capacidades, FIFO/prioridad, bloqueo tras servicio y cuatro rutas.
- Se eligió fuente con contrapresión explícita: conserva una entidad y pausa su generación al llenarse
  los destinos. No hay pérdida ni agenda creciente de llegadas externas.
- ProductionLineRun pasa a adaptador del núcleo NetworkRun; no se duplica el algoritmo anterior.
- RED: 12 casos de red fallaron por contrato no implementado. GREEN: 52 pruebas con el núcleo.
- Revisión independiente señaló presupuesto de eventos reutilizado para transferencias y posible
  monopolio del primer alimentador. Se reprodujeron con pruebas RED y se corrigieron con presupuesto
  independiente y notificaciones rotatorias. Se añadieron casos de regresión/fallo y elección retenida.
- Revisión de correcciones: sin bloqueos; el revisor repitió 60 pruebas con cero errores/advertencias.
- Se añadió ejemplo paralelo y benchmark con cola finita, conservando los ejemplos anteriores.
- Medición: L1 mediana 650,73 ms y BL1 mediana 561,25 ms para un millón de entidades y dos millones
  de eventos; ambos registran 504 bytes de asignaciones de fase. La generalización añade coste de CPU
  respecto al motor fijo, documentado explícitamente; no se creó un segundo algoritmo para ocultarlo.
- Se añadió prueba de cadena de 5.000 colas para comprobar transferencias iterativas sin límite
  comercial de objetos. Registro de configuración/hashes en los JSON del incremento 3.
- Cierre: 61 pruebas aprobadas, build Release sin errores/advertencias y formato verificado.
  Los hashes de motor/benchmark compilados coinciden con ambos JSON nuevos.

## Incremento 4

- Alcance: medias temporales y máximos por nodo/global, cola vacía/llena, espera por cola,
  inactividad y bloqueo, producción y medias globales ponderadas por entidades completadas.
- Se separaron TimeWeightedCount y StateDuration, sin historial, muestreo o asignación por evento.
- RED: 11 pruebas numéricas nuevas fallaron antes de implementar acumuladores. GREEN: 72 pruebas.
- Se añadió adaptador de estadísticas para ProductionLineRun con caso RED→GREEN específico.
- Revisión independiente encontró cancelación numérica de la ocupación breve tras cola temporal
  larga; se reprodujo en prueba RED y se corrigió con términos positivos ponderados. Otra prueba
  comprueba contribuciones subnormales representables. La tasa fuera de rango se señala con bandera
  explícita sin convertir la consulta en fallo del motor. Estos casos tuvieron prueba RED→GREEN.
- Revisión de las correcciones cerrada sin bloqueos; la suite suma 77 pruebas aprobadas.
- Ejemplos de consola y benchmarks amplían la presentación/verificación de métricas. No hay UI,
  exportación, calentamiento ni cambios en rutas/capacidades/calendario.
- Caso adicional: fuente sin llegadas mide inactividad y cola vacía a lo largo del horizonte.
- L1/BL1 con estadísticas: medianas 960,17/961,39 ms, un millón de entidades y dos millones de eventos;
  6.136 bytes de preparación y 504 bytes de fase medida por proceso, sin historial.
- Cierre: 78 pruebas aprobadas, compilación Release sin advertencias/errores, ejemplos ejecutados
  y hashes de las dos mediciones verificados contra el motor y benchmark actuales.

## Incremento 5

- Árbol inicial limpio. Alcance: definiciones de proyecto JSON v1, configuración reproducible y
  almacenamiento íntegro, con Application/Infrastructure reales. Engine/Model permanecen sin cambios.
- RED: 29 pruebas de persistencia fallaron con contrato vacío. GREEN inicial tras distinguir
  capacity=null explícito de un campo omitido y aceptar ambas clases de error de bloqueo Windows.
- El codec usa streams sin cerrarlos, valida forma/modelo y mantiene errores de E/S/cancelación.
- Revisión independiente encontró combinaciones de nombres enum aceptadas por el conversor estándar.
  Se reprodujeron tres casos RED y se corrigieron con mapas literales explícitos. Una prueba de
  cancelación durante escritura detectó falta de comprobación al finalizar el await; corrección RED→GREEN.
- Se añadieron formas anidadas inválidas, streams con errores, cancelación real, dependencias y
  aplicación de límites sin compartir estado entre corridas. El temporal se limpia solo si fue creado.
- Revisión de correcciones: sin bloqueos. Se entregan ejemplo JSON y comandos de guardar/abrir/ejecutar.
- Cierre: 120 pruebas aprobadas (78 motor, 42 persistencia), compilación Release sin advertencias
  ni errores y formato verificado. Ejemplo de guardado/apertura y archivo incluido ejecutados con
  resultados idénticos; archivo inexistente devuelve código 1 con mensaje controlado.
- Git diff confirmó que las fuentes de Engine/Model y benchmark no cambiaron en este incremento;
  no se repitieron sus benchmarks. Los hashes binarios sí cambian al recompilar después de un commit:
  el SDK incorpora la revisión Git en AssemblyInformationalVersion (actualmente 3e6bd3b). Las
  mediciones previas siguen identificando sus binarios originales, no la compilación posterior.
