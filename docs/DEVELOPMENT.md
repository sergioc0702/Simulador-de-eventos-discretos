# Registro de desarrollo

[Documentación](README.md) · [Inicio](../README.md)

## Documentación · Mapa de arquitectura

- [x] Añadir el [mapa interactivo](arquitectura.html) con tres vistas, búsqueda y exportación SVG.
- [x] Documentar la [regeneración y comprobación](ARCHITECTURE.md) del mapa a partir de la solución y los archivos de Git.

## Preparación del piloto educativo · Unidades de tiempo

- [x] Mostrar la unidad predeterminada con su nombre completo y aclarar la diferencia con una selección fija.
- [x] Probar las cuatro unidades en las 44 instancias y las cinco opciones en la panadería. Verify aprobó 2119 pruebas sin advertencias ni errores.
- [x] Publicar en la documentación el [tutorial](TUTORIAL-PANADERIA.md) y el [informe](INFORME-TIEMPOS.md).

## 1.0.0-RC1.5.2 · Integración con Windows

- Abrir proyectos desde el Explorador y guardar copias .simetra sin cambiar el formato JSON. Se mantiene la lectura de .sim.json.
- Crear accesos en Inicio y escritorio y permitir la retirada desde Aplicaciones instaladas. [Guía de instalación](SIMETRA-RC1.4.md).
- Verify aprobó 2111 pruebas. El ensayo usó accesos y claves temporales. El ejecutable publicado abrió el caso del banco desde una ruta con espacios y tilde. Queda comprobar el doble clic y la retirada interactiva en otro equipo.

## 1.0.0-RC1.5.1 · Auditoría de estabilidad

- [x] Reproducir un retraso de 200 ms a 2000× con reloj controlado. Limitar el avance acumulado de la animación a dos intervalos y contrastar la finalización con el motor sin pausa.
- [x] Validar [diez ejercicios de clase](STABILITY-RC1.5.1.md) con apertura, guardado, paso, pausa, continuación y ejecución en 2D y 3D. Incluir los diez archivos en el instalador además de los cuatro de referencia.
- [x] Repetir el inicio de la animación en software. Conservar el umbral anterior de 20 objetos tras descartar la reducción de resolución a partir de 10. Los tirones requieren seguimiento.
- [x] Verify en Release aprobó 2106 pruebas sin omisiones, advertencias ni errores. La evaluación con estudiantes y en otro equipo queda pendiente.

## Documentación de RC1.4

- [x] Separar la presentación del proyecto, la guía de aula, la compilación, la API y las notas de entrega. Añadir navegación a los manuales y conservar los registros históricos.
- [x] Revisar los ejemplos y los enlaces locales. Verify aprobó 2094 pruebas con 0 advertencias y 0 errores.

## 1.0.0-RC1.4 · SIMETRA Education

- [x] Integrar los siete PNG aportados por el usuario, convertir el icono a ICO multirresolución, mostrar la versión desde el ensamblado y conservar los archivos de proyecto y las rutas existentes.
- [x] Crear un [instalador por usuario](SIMETRA-RC1.4.md) con acceso directo en Inicio y cuatro ejercicios. Verificar en un directorio temporal la instalación, el rechazo de duplicados y la retirada conservando un proyecto.
- [x] Comprobar las capturas de bienvenida y guía compacta. Verify en Release aprobó 2094 pruebas, sin errores ni advertencias. Quedan la validación en otro equipo y la aceptación con estudiantes.

## 1.0.0-RC1.3 · Fluidez en el aula

- [x] Reutilizar dibujos en desplazamientos y arrastres del plano y evitar preparar capas reutilizables para cada paso de zoom.
- [x] Ajustar el detalle durante el movimiento en 3D con recursos gráficos limitados y recuperar la resolución completa en reposo o al acercarse. [Mediciones, límites y reproducción](VALIDATION-RC1.3.md). Con 100 objetos, 3D por software pasó de 22,1 a 48,0 cambios/s. El primer recorrido con 10 objetos aún presenta pausas.
- [x] Verify en Release con 2093 pruebas correctas, 0 advertencias y 0 errores en la segunda ejecución. En la primera, Changing_the_speed_while_running_continues_without_jumping observó 179,5164 → 292,2364 al pasar de 2000× a 100×. Pasó en tres repeticiones independientes y en la segunda suite sin cambiar el motor ni el criterio. Causa sin confirmar.

## 1.0.0-RC1.2 · Validación matemática

- [x] Incorporar cuatro proyectos de clase y [resultados reproducibles](VALIDATION-RC1.2.md). Ejecutar tres comparaciones en FlexSim 2026 y reproducir el autolavado publicado por SimPy. Extender la captura hasta 1211 s para observar el inicio 101 simultáneo con la salida 100.
- [x] Contrastar M/M/1, M/D/1 y M/M/2 con 20 réplicas cada uno. Las esperas teóricas quedaron dentro de los tres intervalos del 95 %. Sin cambios de motor, interfaz ni formato.
- [x] Verify en Release con 2092 pruebas correctas, siete nuevas, sin omisiones, advertencias ni errores.

## 1.0.0-RC1.1 · Auditoría funcional

- [x] Revisar el ciclo de edición, duplicación, eliminación y recuperación de las 44 instancias de la planta de los 33 objetos. Comparar la ficha de cada objeto en 3D con el texto de estado del plano para el segundo 12.
- [x] Corregir la comparación de funciones de estación, excluir rutas con peso cero del análisis de alcance y explicar los bloqueos de válvulas cerradas y errores de pesos.
- [x] Repetir el ejemplo de una máquina de 12 segundos y verificar los indicadores frente al cálculo manual. Aprobar 2085 pruebas, con 0 advertencias y 0 errores. [Hallazgos y alcance](AUDIT-RC1.1.md).

## 0.9.9.2 · Primera simulación

- [x] Incorporar una bienvenida opcional y una práctica de ocho pasos sobre la planta real. Mantener edición manual, historial y confirmación de cambios pendientes.
- [x] Ordenar siete plantillas por nivel, explicar los cuatro indicadores y orientar al estudiante cuando falte una conexión.
- [x] Verificar 2075 pruebas, sin errores ni advertencias. Revisar capturas de bienvenida y guía compacta y repetir la medición en cuatro tamaños de planta. [Resultados](VALIDATION-0992.md).
- [ ] Validar el objetivo de cinco minutos con estudiantes que nunca hayan usado el simulador.

## 0.9.9.1 · Validación previa a distribución

- [x] Auditar las 33 entradas del catálogo en una planta con cinco circuitos y tres semillas. Añadir el proyecto reproducible y contrastar las marcas de salida tras guardar y reabrir.
- [x] Construir mallas 3D por lotes de datos y reutilizar la capa de contenido cuando coincide su estado visual. Verificar los cambios de carga, movimiento de manipuladores y regreso al modo de edición.
- [x] Ejecutar 2072 pruebas sin errores ni advertencias de compilación y revisar las capturas de biblioteca, manipulación, personas e inspector compacto.
- [x] Retirar el ensayo prolongado como requisito para uso educativo. Detener el proceso y medir los intervalos de animación con zoom y giro a 1×. [Resultados y protocolo](VALIDATION-0991.md).
- [x] Sincronizar la animación con WPF y separar el refresco de las tablas. Comprobar la pausa en ambas vistas.

## 0.9.9 · Usabilidad, rendimiento y compatibilidad

- [x] Buscar equipos por palabras y grupo, reconocer alias de personas y fluidos, conservar el nombre especializado en el inventario y limpiar con Esc. Evitar agregar objetos al pulsar Enter con la biblioteca sin filtro.
- [x] Reutilizar cuadrícula, escala y reglas en 2D. Simplificar la geometría del suelo en 3D, reutilizar selección, elementos en reposo y bloques sin cambios geométricos. Comprobar movimientos, reconexión, cambio de perfil y transición a simulación.
- [x] Verificar una línea mínima en las versiones 1 a 33 y rechazar la 34. Aprobar 2069 pruebas, sin errores ni advertencias de compilación. Revisar capturas del ejecutable publicado en 2D y 3D, con ventanas amplias y compactas.
- [x] Medir tres armados por vista. La mediana bajó 8,6 % en 2D y subió 2,7 % en 3D. Quedan pendientes el rendimiento de armado 3D y el ensayo de 24 horas antes de declarar estable la 1.0. [Resultados y reproducción](VALIDATION-099.md).

## 0.9.8.2 · Personas y fluidos (64 y 65)

- [x] Incorporar seis perfiles a la biblioteca y dos plantillas integradas. Representar personas en la senda, el nivel en el tanque y el cierre de la válvula. El caudal se modela en paquetes de 1 L.
- [x] Comprobar que 10 m a 1,25 m/s dan una primera salida a los 8 s. En la línea de cuatro litros con válvula de 2 s y tubería de 6 m a 1 m/s se registran salidas a los 8, 10, 12 y 14 s. Con la válvula cerrada quedan 4 L en el tanque.
- [x] Guardar en versión 33 y validar perfiles incompatibles. Corregir la comparación de cambios del editor para incluir perfil, cierre y unidad. Probar deshacer y rehacer el cierre, recuperar las plantillas y completar 16 salidas en cada una.
- [x] Revisar las capturas `--capture-people`, `--capture-fluid`, `--capture-flow-compact` y `--capture-catalog`. La biblioteca tiene 33 objetos. La verificación completa suma 2059 pruebas. El ensayo de memoria de 24 horas queda pendiente.

## 0.9.8.1 · Manipulación fija (61 a 63)

- [x] Incorporar robot industrial, puente grúa y elevador como estaciones de un puesto con tres fases. Reutilizar el motor multietapa y publicar el índice de fase para representar el movimiento local en la vista 3D.
- [x] Mostrar los tres tiempos en el inspector básico, la fase activa en 2D y 3D y una plantilla integrada en Archivo. Comprobar la recuperación, el historial, el bloqueo de entrada, los tiempos y el formato 32.
- [x] Ejecutar la plantilla de cinco elementos durante 50 s. Se obtuvieron tres salidas, cero pendientes, 22 s de permanencia media y 1,32 piezas de contenido medio. Revisar las capturas `--capture-handling` y `--capture-handling-compact`.
- [x] Aprobar 2052 pruebas sin advertencias ni errores de compilación. El inspector y la colocación 3D recorren los 27 objetos. La prueba de memoria anterior quedó interrumpida tras 4747 s, con estado RUN y sin fila final OK. El ensayo de 24 horas sigue pendiente.

## Rendimiento gráfico y contraste externo · 13 de diciembre de 2026

- [x] Reutilizar los dibujos de estaciones sin cambios en el editor 2D y los bloques de mallas fijas en 3D. Comprobar selección, cambios de tema y desplazamiento de equipos. Revisar capturas del ejecutable publicado.
- [x] Reducir la mediana del armado de 120 equipos de 3044,38 a 2580,90 ms en 2D y de 5152,03 a 4044,29 ms en 3D. [Ensayos y trazas](VALIDATION-41-60.md).
- [x] Contrastar directamente una etapa, dos etapas y congestión FIFO en FlexSim 2026. Coincidieron las salidas, la permanencia, el contenido medio y la utilización con la precisión registrada.
- [x] Verificar 2044 pruebas con cero advertencias y errores en la ejecución final. La primera ejecución completa falló en Running_at_a_chosen_speed_draws_instants_and_keeps_the_result al observar solo un instante intermedio. La prueba pasó tres veces aislada y después en la suite completa sin modificarla. Queda como riesgo de intermitencia.

## Validación de los incrementos 41 a 60 · 13 de diciembre de 2026

- [x] Ejecutar la verificación inicial de 2025 pruebas y la final de 2041 (627 de motor, 554 de aplicación, 403 de persistencia y 457 de escritorio). Cero errores y advertencias.
- [x] Añadir pruebas de integración, 100 repeticiones pareadas por semilla y carga de 10 a 1000 objetos. Medir calendario, línea y armado en ambas vistas. Ejecutar los dos modelos de contraste con el lector de proyectos.
- [x] Corregir pendientes históricos y documentar las [mediciones y límites](VALIDATION-41-60.md).
- [ ] Revisar el CSV al terminar las 24 horas reales y comprobar la evolución de memoria del motor.

## 0.9.8 · Temas y preferencias

- [x] Centralizar preferencias locales con escritura temporal y recuperación de valores iniciales. Mantener los proyectos, el motor y los archivos de distribución de paneles independientes.
- [x] Incorporar temas, tamaño de texto, visibilidad de la cuadrícula, velocidad de inicio y fondo 3D. Comprobar las categorías y el restablecimiento en ventanas de 1000 × 620 y 1360 × 820.
- [x] Añadir capturas reproducibles con `--capture-preferences`, `--capture-dark` y `--capture-dark-compact`.

- [x] Verificación de 2025 pruebas sin advertencias ni errores. Los 24 objetos superaron el recorrido del inspector en Claro y Oscuro. La línea de referencia tuvo la misma serie de tasas por intervalo en los tres temas, con una media de 360 piezas por hora.

## 0.9.7 · Tableros y pestañas

- [x] Crear, renombrar y eliminar pestañas con historial. Mantener indicadores fijados y plantillas de producción, recursos y cuellos de botella.
- [x] Medir transferencias por intervalo en la sesión interactiva y reutilizar las series de contenido y utilización. Limitar las gráficas a intervalos completos posteriores al calentamiento.
- [x] Guardar las presentaciones en el formato 31, exportar PNG e informes HTML y comprobar la navegación en una ventana compacta. Captura con `--capture-dashboard`.
- [x] Verificación completa con 2020 pruebas aprobadas. La línea de referencia registró 4 piezas en 40 segundos y una tasa media de 360 piezas por hora.

## 0.9.6.1 · Duraciones y reloj

- [x] Conservar los segundos en el motor y convertir las duraciones del editor. Mantener los parámetros sin dimensión fuera de la conversión.
- [x] Recorrer los 24 objetos y comprobar la herencia de unidades. Verificar cambios de unidad sin redondear el borrador, reloj, estadísticas y persistencia en formato 30.
- [x] Aislar las pruebas WPF que comparten los recursos de la aplicación y añadir la captura `--capture-duration`. Verify aprobó 2.017 pruebas sin advertencias ni errores.

## 0.9.6 · Paneles flotantes y acoplables

- [x] Separar y acoplar Biblioteca y Modelo, Propiedades y Configuración con una sola acción. Mantener los controles originales y liberar el ancho del lateral.
- [x] Comprobar la distribución en 1000 × 620 y 1360 × 820, la alternancia entre pestañas, F11, los cambios de modo, los borradores y el restablecimiento de la distribución.
- [x] Añadir la captura del contenido de Propiedades con `--capture-floating-properties`.

## 0.9.5 · Construcción interactiva en 3D

- [x] Proyectar las 24 entradas de la biblioteca sobre el suelo con la cámara activa. Comprobar vista previa sin cambios, inserción, variante, coordenadas y deshacer.
- [x] Compartir la elección de extremos con el plano, dibujar flechas en modo Conectar y probar la creación y reversión de una ruta desde la vista 3D.
- [x] Separar las herramientas y bloquear la colocación durante la simulación. Captura reproducible con `--capture-connections-3d`.

## 0.9.4 · Vista básica

- [x] Abrir los 24 objetos en vista básica y conservar las opciones completas al ampliar o editar una conexión. Compartir los tiempos constantes y el borrador entre ambas vistas.
- [x] Priorizar recuentos, tiempos y utilización en la ficha. Mantener las tasas y los promedios adicionales en un desplegable.

## 0.9.4 · Inspector contextual

- [x] Recorrer las 24 entradas y verificar tipo, variante, miniatura y contenido de las pestañas disponibles.
- [x] Probar el borrador compartido entre panel y ventana, la advertencia de capacidad y la recuperación de valores aplicados.
- [x] Comprobar las lecturas de máquina y salida al cambiar la selección y al reiniciar. Capturar la ficha con `--capture-object-stats`. Verify aprobó 2.003 pruebas sin advertencias ni errores.

## 0.9.3 · Ampliación a todo el catálogo

- [x] Sustituir las composiciones predeterminadas de nueve estaciones especializadas por equipos de geometría propia. Diferenciar los seis objetos de lógica y recursos, las bases, los estantes, los tramos de cinta y los puntos de paso.
- [x] Conservar la selección de cada componente y la altura de las piezas sobre las mesas. Verificar que las geometrías se distinguen sin comparar los materiales.
- [x] Revisar las 24 miniaturas con --capture-catalog. Se corrigieron las balizas sin soporte y el operario fijo. Verify aprobó 2.000 pruebas sin advertencias ni errores. El ejecutable local incluye las nuevas representaciones.

## 0.9.3 · Biblioteca y estaciones industriales

- [x] Generar miniaturas de 240 × 168 con el mismo constructor de escena y las mismas luces que la planta. Se conserva un mapa de bits por tipo y variante durante la sesión.
- [x] Diferenciar tolva, mesa de rodillos, cabina, palé, carro automático y operario con geometría propia. Conservar los OBJ CC0 especializados, el tamaño del plano y la lógica de la simulación.
- [x] Verificar imágenes distintas, reutilización, selección por componente y altura de carga. Verify aprobó 1.999 pruebas sin advertencias ni errores. Se revisó la captura del ejecutable con --capture-library.

## 0.9.2 · Ventana principal, menús y herramientas

- [x] Separar marca, nombre y estado de guardado de la navegación. Mantener los siete menús en los tres modos y la barra de corrida en pantalla completa.
- [x] Agrupar herramientas en una fila con iconos, acceso a Organizar y reloj. Reducir los accesos duplicados según el ancho disponible.
- [x] Verificar el menú, los comandos, la navegación a Tablas y el tablero en 1000 × 620 y 1440 × 900. Revisar capturas de construcción, ventana compacta y simulación en 3D. Verify aprobó 1.997 pruebas sin advertencias ni errores y se publicó el ejecutable local.

## 0.9.1 · Sistema visual industrial

- [x] Actualizar el tema WPF, cabeceras, búsqueda, pestañas, controles de ejecución y reloj. Los iconos se dibujan con geometrías vectoriales y conservan etiquetas de texto.
- [x] Unificar fondo, cuadrícula y selección de las vistas 2D y 3D. Se conservan los modelos CC0 y los colores funcionales.
- [x] Comprobar contraste mínimo de 4,5 a 1 en seis pares de colores y presencia de ocho geometrías. Revisar capturas reales de construcción, paneles acoplados y simulación 3D. Verify aprobó 1.995 pruebas sin errores ni advertencias.

## 0.9 · Validación integral y rendimiento

- [x] Verificar las cuatro plantillas en ejecución directa y tras autoguardado, reapertura, paso y continuación. Coinciden las piezas terminadas y las estadísticas por nodo con las del informe.
- [x] Detectar circuitos sin camino a una salida y equipos inalcanzables desde una entrada mediante dos recorridos iterativos. Los avisos orientan la edición sin impedir la ejecución.
- [x] Compartir el cálculo de NodeBetween con el informe completo. Los indicadores recorren la lista de nodos y calculan solo los solicitados. Se comprueban identificadores repetidos, inexistentes, orden y asignaciones de memoria.
- [x] Verify en Release aprobó 1.994 pruebas sin advertencias ni errores. Se publicó el escritorio local.

### Mediciones

Para repetir la consulta en PowerShell, ejecuta `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Measure.ps1 -Scenario indicators -Repetitions 5`. Cada proceso ejecuta una planta de 300 entradas y 300 salidas, realiza 100 consultas de calentamiento y mide 2.000 consultas de tres indicadores sobre una imagen fija. Se verifican 1.200 piezas terminadas y una suma de control de 24.000.

| Mediana de cinco procesos | Antes | Después |
|---|---:|---:|
| Tiempo de las consultas | 504,02 ms | 101,92 ms |
| Bytes asignados en el hilo durante las consultas | 640.988.688 | 4.352.128 |

Otra serie de cinco procesos con el script publicado dio 104,36 ms y la misma asignación. Estas cifras excluyen el dibujo, la ejecución del modelo y la memoria residente total.

L1, 15 pares frente a 35deb58, dio medianas de 2.692.110 y 2.701.790 eventos/s. La mediana de las variaciones por par fue −1,6 %, dentro del límite de −3 %. Se usó una copia de la base obtenida con git archive y el mismo bucle de medición de Compare-L1. Las medianas independientes y la mediana de cocientes se calculan por separado.

### Notas de ejecución

La prueba de ventana compacta detectó avisos derivados de un único puerto sin conectar. Se priorizan los puertos pendientes y se difiere la revisión de recorridos hasta completarlos. La validación de esta entrega es interna y queda pendiente el contraste con FlexSim.

## 0.8 · Editor, autoguardado y plantillas

Se añadieron cuatro plantillas integradas, alineación y distribución mediante MoveNodes y un temporizador de recuperación que se desactiva en capturas. El autoguardado usa un documento temporal para validar cambios pendientes del inspector y la configuración sin alterar el historial. Las pruebas cubren sesiones aisladas, recuperación, limpieza, borradores válidos e inválidos y deshacer cambios de posición.

## 0.7 · Tablero personalizable

DashboardSettings reúne las tarjetas y los indicadores fijados. DashboardChange integra los cambios con el historial y agrupa la pérdida del vínculo con la eliminación del objeto. El panel consulta los indicadores de la primera réplica solo mientras está visible. Cambiar el tablero conserva la corrida. Se añadieron pruebas de persistencia, control de versión, eliminación, historial, orden, títulos, reinicio y visibilidad en dos tamaños de ventana.

## 0.6 · Estadísticas sobre la planta

La sesión publica junto a cada imagen el inicio de la medición y el último intervalo completo. Los indicadores reutilizan WindowStatistics y MachineStates. El editor comparte las tarjetas de sesión entre 2D y 3D y abre el Gantt con la máquina seleccionada en primer lugar. No cambia el esquema JSON.

Se comprobó una tasa de 120 por hora con una pieza en 30 segundos, la exclusión del calentamiento, el corte por hora civil, el reinicio y el dibujo 3D en ventanas de 1000 × 620 y 1440 × 900. Verify aprobó las 1.979 pruebas sin advertencias ni errores.

## 0.5 · Operarios y recursos

Verify aprobó las 1.973 pruebas con cero errores y advertencias. ResourceDispatchTests cubre equipos fijos, prioridad, reasignación durante el desplazamiento y préstamos con capacidad parcial. La interrupción de viajes a máquinas tiene un modo propio para conservar las reglas anteriores. El monitor publica datos de recursos junto con las conexiones. Las pruebas de escritorio y persistencia verifican el inspector y la versión mínima del proyecto.

Open-Project ejecutó el ejemplo de tres máquinas con semilla 42 y horizonte de 12 s. Terminó con tres salidas, cero pendientes, permanencia media de 6 s y contenido medio de 1,5 piezas.

## 0.4 · Puertos, conexiones y diagnóstico

Se numeran los extremos de cada ruta, se separan las flechas opuestas y se conserva la configuración de la fila al moverla. El monitor reutiliza los contadores de RunRecording. Durante la marcha se actualiza como máximo cada 200 ms con el diagnóstico visible. No cambia el formato JSON.

Se verificaron el reinicio de entregas, la espera por tipo, los grupos incompletos, un ciclo de dos máquinas, la geometría de la flecha 3D y la reordenación de salidas. Open-Project confirmó dos piezas pendientes y cero completadas en el ejemplo de espera circular.

## Documentación y ejemplos de la 0.3

Se actualizaron la portada, la guía de redes y la hoja de ruta. Con semilla 42 y horizonte de 40 s,
Open-Project confirmó tres salidas y una pieza pendiente sin plazo, y cuatro salidas con plazo de 5 s.
Las permanencias medias fueron 18 y 9 s, respectivamente. Verify aprobó 1.957 pruebas.

## 0.3 · Colas, separación, lotes y multiprocesamiento

- QueueReleaseTests reprodujo un reemplazo de piezas tras el vencimiento de un grupo LIFO. La cola congela la composición y el orden al liberar cada grupo. El plano distingue pendientes y listas.
- ContainerTests verifica diez piezas distintas y una caja, además de copias del mismo tipo que su original. ByOutput se decide al consultar la pieza pendiente, sin sorteo adicional.
- El registro conserva las fronteras de las etapas de un puesto, incluso si el estado sigue siendo trabajo. Se comprobó una secuencia de 2, 10 y 3 segundos con 5 segundos de ocupación humana y un lote parcial de tres que termina en un único ciclo.
- Las pruebas de editor y persistencia cubren cambio de orden, intercambio de destinos y lectura de la versión mínima.

## Producción por etapas y biblioteca

La caché de la escena 3D compara también los perfiles de estación. Cada pieza del conjunto se selecciona con el mismo identificador y la altura de los indicadores sigue el punto más alto.

MachineCatalog centraliza los nueve perfiles adicionales, sus valores iniciales y sus símbolos. El editor deduce el perfil de la configuración y guarda el rol de inspección o clasificación. Las reservas de ensamble conservan el origen directo. El motor libera los equipos asignados por etapa y mantiene las piezas originales durante la agrupación y el desempaque parcial.

ProductionCatalogTests cubre historial, rutas y formato. QueueReleaseTests y ContainerTests verifican plazos, llegadas agrupadas, operarios, acciones, recetas y conservación de piezas. Los créditos de los nueve modelos OBJ están en Models/CREDITOS.txt.

## Comparación de escenarios con semillas compartidas

- Si hay semillas comunes sin pareo completo, se conserva la diferencia de medias y se omite su intervalo. La pantalla, el CSV y el informe HTML indican la causa.
- Dos pruebas reprodujeron el fallo con un subconjunto de semillas y con una sola semilla común. Verify aprobó las 1939 pruebas.

## Ventanas secundarias de configuración, simulación y análisis

- Configuración agrupa sus cinco secciones bajo un selector. La acción de aplicar la corrida permanece visible al recorrer los campos. Parámetros y Medidas dejan espacio para editar el valor o la expresión en un lateral de 324 DIP.
- Los editores de puntos de cinta y pedidos de almacén abren la nueva fila en edición y devuelven el foco a la celda que requiere corrección. El inventario distingue los huecos ocupados de los pedidos pendientes. En el lienzo de fichas, las acciones de mover y quitar siguen la selección.
- Ajustar a datos separa los tiempos medidos de la comparación de familias. Cambiar los tiempos invalida el ajuste anterior, incluso si el cálculo seguía en curso.
- Analizar reúne las vistas por corrida, gráficas y comparación. Escenarios contiene el formulario para guardar un resultado. En Simulación se puede cerrar cada monitor desde su cabecera.
- Verify aprobó las 1937 pruebas con cero advertencias y errores. Los 20 casos añadidos cubren las ventanas en WPF y la vigencia del ajuste estadístico.

## Modo Construir · Explorador, conexiones y diagnóstico

- Biblioteca y Modelo comparten un lateral que se puede fijar. Propiedades queda a la derecha y puede mostrar las herramientas de vista al seleccionar el fondo. F11 recupera la distribución anterior y los laterales se recuerdan entre sesiones.
- El plano indica si hay que elegir el origen o el destino. Propiedades muestra ambos sentidos de las conexiones y permite localizar el otro equipo. En 2D también resalta la ruta.
- El diagnóstico de Construir comprueba salidas pendientes cuando se abre y al editar el proyecto mientras está visible. La comprobación reutiliza el criterio de validación de la corrida.
- Las pruebas de escritorio cubren la edición en una ventana de 1000 × 620, el centrado desde Modelo, la conexión pendiente, la vuelta de pantalla completa y la recuperación de preferencias.
- Verify aprobó 1917 pruebas con cero advertencias y errores. La comparación L1 en 15 pares registró 2 355 621 eventos/s en la base y 2 357 940 en la rama. La razón pareada fue de −2,9 %.

## Modo Construir · Plano, Inspector y configuración del proyecto

- La cinta compacta mantiene Agregar y Conectar a mano y agrupa las acciones de edición. El plano conserva su tamaño y su cámara al abrir o plegar los paneles.
- Seleccionar un equipo abre sus propiedades. Las máquinas muestran primero proceso, capacidad y conexiones de salida. Operarios, etapas, averías y otras opciones se despliegan por separado. El cambio de equipo devuelve el Inspector al inicio.
- Configuración reúne la corrida, el calendario, parámetros, tablas, variantes y medidas. Alternar con el Inspector conserva la selección y las ediciones pendientes.
- En una ventana WPF de 1000 × 620 se probó crear una línea de cuatro equipos, conectar sus tres tramos, cambiar el proceso a 6 s y ejecutar hasta obtener salidas. Se revisaron las capturas del plano y de ambos paneles.
- Verify aprobó 1916 pruebas, con cero advertencias y errores. En 15 pares L1 midió 2 632 288 eventos/s en la base y 2 598 731 en la rama, con variación pareada de −1,2 %.

## Incremento 47 · Disparadores y mensajes

- Los elementos admiten acciones al entrar, salir, iniciar o reiniciar y recibir un mensaje o temporizador. Las máquinas también emiten fin de preparación y proceso, avería y reparación.
- Los mensajes evalúan un valor al enviarse y se programan en la agenda con una demora. Las entregas simultáneas conservan el orden de programación. Se verificaron los tiempos exactos y la repetición de temporizadores.
- El inspector permite editar los eventos. Copiar un emisor junto con su receptor remapea el destino. El formato 25 conserva la configuración y los archivos anteriores mantienen su versión mínima.
- Verify aprobó 1916 pruebas con cero advertencias y errores. L1 midió 2 749 780 eventos/s en la base y 2 707 226 en la rama. La variación pareada de 15 mediciones fue −1,1 %.

## Incremento 46 · Calendario de la corrida

- La configuración admite una fecha y hora de inicio con desplazamiento UTC explícito y duraciones con sufijo. El reloj muestra la fecha simulada y la del horizonte.
- Los horarios semanales compartidos se expanden sobre la ventana de la corrida. Los festivos cierran todas sus franjas. Los perfiles de avería reutilizan las distribuciones de una máquina de referencia y cada máquina conserva su flujo aleatorio.
- El formato 24 guarda el calendario. Eliminar una máquina actualiza sus asignaciones y deshacer las restaura.
- Verify aprobó 1911 pruebas con cero advertencias y errores. L1 midió 2 695 278 eventos/s en la base y 2 704 968 en la rama. La variación pareada de 15 mediciones fue +0,4 %.

## Incremento 44 · Etapas de proceso y contenedores

- Las máquinas pueden ejecutar etapas adicionales nombradas. El motor conserva el avance al suspender el trabajo y mantiene al operario hasta el final de la secuencia.
- Empacar y desempacar conservan la identidad del contenedor y de las piezas. La prueba recorre las dos máquinas con un traslado por operario entre ellas y comprueba el inventario y las salidas.
- El inspector edita las etapas y activa los dos modos de contenedor. El formato 23 guarda la configuración y preserva la lectura de proyectos anteriores.
- Verify aprobó 1902 pruebas con cero advertencias y errores. L1 midió 2 732 436 eventos/s en la base y 2 700 352 en la rama. La variación pareada de 15 mediciones fue −1,9 %.

## Incremento 45 · Despacho de operarios

- Un grupo de operarios puede preparar, procesar y trasladar piezas. El despacho permite orden de solicitud, prioridad y prioridad con interrupción antes de la recogida. Los empates conservan el orden de solicitud y la elección del operario libre más cercano.
- Se reutilizaron los pasillos, la reserva de espacio en destino y el seguimiento del viaje. Las reservas de tráfico activas se completan antes de cambiar de camino. El inspector y el formato 22 conservan las reglas y la asociación del grupo.
- Las pruebas cubren la secuencia y el tiempo de entrega, la competencia con las máquinas, el guardado y la configuración desde el inspector. Verify aprobó 1896 pruebas con cero advertencias y errores. L1 midió 2 634 888 eventos/s en la base y 2 528 389 en la rama. La variación pareada de 15 mediciones fue −0,9 %.

## Incremento 42 · Ajuste de distribuciones a datos

- Desde el inspector, «Ajustar a datos…» compara hasta 16 familias continuas y 4 discretas a partir de tiempos medidos. El gráfico superpone la familia seleccionada al histograma. La distribución elegida pasa al borrador del inspector y se guarda con «Aplicar propiedades».
- Se recuperó el trabajo de `d5edd29` y se conservaron las funciones del inspector incorporadas después. K–S y A–D muestran umbrales orientativos. El formato del proyecto se conserva.
- Verify aprobó 1886 pruebas con cero advertencias y errores, incluida la transferencia del ajuste al inspector WPF. L1 midió 2 533 053 eventos/s en la base y 2 627 407 en la rama. La variación pareada de 15 mediciones fue +3,9 %.

## Incremento 60 · Batería y recarga de AGV

- El inspector permite configurar autonomía, reserva y puestos de carga en un grupo de transportadores. Cada AGV realiza una vuelta con una pieza y el motor verifica la autonomía incluida la vuelta a la base.
- El consumo sigue los metros recorridos. La recarga proporcional se activa si un pedido supera la carga disponible. El grupo muestra batería media, vehículos recargando y cola de carga. Los ajustes usan el formato 21.
- La prueba de dos vueltas confirmó 20 s de recarga para reponer 20 m de una batería de 30 m. Otras pruebas comprobaron el puesto compartido, la reserva, la espera en un pasillo exclusivo y la reapertura del archivo.
- Verify aprobó 1679 pruebas con cero advertencias y errores. L1 midió 2 682 678 eventos/s en la base y 2 650 183 en la rama, con una variación pareada de −0,6 % en 15 mediciones.

## Incremento 59 · Tráfico en pasillos

- El inspector de puntos de paso permite configurar el sentido único y la exclusión de cada tramo. El plano 2D indica el sentido con una flecha y la exclusión con una banda ámbar. Los proyectos con reglas usan la versión 20.
- Vehículos y operarios reservan los tramos exclusivos en un calendario compartido y esperan en la entrada si coincide otra reserva. El motor usa el recorrido permitido de menor distancia. Un encargo nuevo durante un recorrido protegido se inicia después del recorrido ya reservado.
- Las pruebas comprobaron el cruce entre vehículos en sentidos opuestos, el uso compartido con operarios, el desvío de regreso, la edición y reapertura de tramos y la gestión de reservas consecutivas. Verify aprobó 1668 pruebas con cero advertencias y errores.
- L1 midió 2 715 270 eventos/s en la base y 2 748 688 en la rama. La variación pareada de 15 mediciones fue +1,1 %.

## Incremento 58 · Huecos y preparación de pedidos

- Las piezas conservan su bahía y nivel hasta salir. Se reutiliza el primer hueco libre sin compactar las piezas existentes. El plano 2D y la vista 3D dibujan las posiciones publicadas.
- En modo de salida por pedido se solicita una cantidad a una hora y, opcionalmente, de un tipo. Se cumple la estancia mínima, se atiende el saldo conforme hay stock y el almacén distingue piezas asignadas de piezas retiradas. El inventario completo se consulta tras una pausa o al terminar. El formato 19 conserva los pedidos.
- Las pruebas comprobaron la reutilización del hueco, el pedido parcial, los tipos independientes, la espera por un destino bloqueado, la consulta durante una pausa y el guardado. Verify aprobó 1658 pruebas, con cero advertencias y errores.
- L1 midió 2 711 954 eventos/s en la base y 2 686 330 en la rama. La variación pareada de 15 mediciones fue −0,6 %.

## Incremento 57 · Sensores, estaciones y uniones de cintas

- El inspector configura puntos con nombre y distancia desde la entrada. Un sensor registra el cruce y una estación detiene la pieza el tiempo indicado. El plano 2D distingue los dos tipos de punto y la bitácora muestra su nombre y el identificador de la pieza.
- Las cintas con puntos calculan el movimiento entre eventos de avance y espera. Las cintas básicas conservan su recorrido anterior. Los desvíos por tipo usan la salida de la cinta y las uniones admiten Jalar. El archivo usa v18 cuando corresponde.
- Las pruebas comprobaron que un sensor registra cruces a los 3,5, 4,5, 14,5 y 24,5 s cuando la salida está bloqueada. Otra prueba comprueba que una estación cercana al extremo completa su espera antes de soltar la pieza. El escenario de desvío y unión separó dos tipos de producto y eligió por prioridad entre los ramales bloqueados.
- Verify aprobó 1651 pruebas con cero advertencias y errores. L1 midió 2 658 897 eventos/s en la base y 2 715 052 en la rama. La variación pareada de 15 mediciones fue +2,5 %.

## Incremento 56 · Mover objetos en 3D

- **Construir → Ver en 3D → Mover 3D** permite arrastrar un objeto y previsualizar el destino en metros. El primer plano horizontal pasa por el punto del objeto que se pulsó. Se conserva el ajuste opcional a 0,5 m.
- El destino se aplica una sola vez al soltar dentro de la vista. Escape, pérdida de captura y salida de la herramienta cancelan el arrastre. El plano 2D, el historial y el archivo comparten las posiciones del proyecto.
- Las pruebas comprobaron la proyección, el botón en la ventana, la cancelación, el ajuste, el movimiento reflejado en 2D y la recuperación tras guardar. Verify aprobó 1644 pruebas con cero advertencias y errores.
- L1 midió 2 662 872 eventos/s en la base y 2 636 925 en la rama. La variación pareada de 15 mediciones fue −2,1 %.

## Incremento 55 · Plano de fondo calibrado

- **Construir → Plano 2D** importa PNG y JPEG, calibra su escala con dos referencias y mide tramos en metros. La escala parte del origen y conserva la geometría de la planta.
- El proyecto guarda la imagen, los muros, los textos y las vistas con nombre en la versión 17. La edición del plano admite deshacer y rehacer.
- Las pruebas comprobaron una segunda referencia de 20 m, la lectura de un PNG, el dibujo en WPF, la recuperación de una vista y la reapertura del proyecto.
- Verify aprobó 1642 pruebas, con cero advertencias y errores. L1 midió 2 672 516 eventos/s en la base y 2 635 910 en la rama. La variación pareada de 15 mediciones fue −2,4 %.

## Incremento 54 · Bibliotecas propias de objetos

- **Construir → Guardar celda** conserva una selección en un archivo portátil. **Insertar celda** crea un grupo independiente que se puede mover o deshacer en un paso.
- El archivo guarda nodos y posiciones relativas con los mismos tipos JSON que el proyecto. La validación permite conexiones de flujo abiertas y comprueba las dependencias entre objetos antes de aceptar la celda. Las expresiones y los disparadores se traducen con el analizador para mantener las referencias dentro de cada copia.
- Cuatro pruebas nuevas cubren el remapeo de expresiones, el guardado de grupos abiertos, el rechazo de dependencias ausentes sin sobrescribir un archivo y la doble inserción con edición y reapertura. Verify en la rama del incremento pasó las 1.606 pruebas, con 0 advertencias y 0 errores.

- Tras incorporar las tablas globales, una prueba de regresión distingue la consulta a una tabla de la etiqueta de un objeto llamado `tabla`, incluso dentro de los índices y las asignaciones. Verify conjunto pasó las 1.622 pruebas.

La integración de los incrementos 51 a 54 aprobó 1639 pruebas (538 de motor, 362 de aplicación, 382 de persistencia y 357 de escritorio), con cero advertencias y errores. La comparación L1 de 15 pares dio +1,8 % frente al incremento 53.

Con el plano 2D abierto, `scripts/Measure-PlantEditing.ps1 -Vista 2D -Repeticiones 3` armó 120 elementos y 100 conexiones por los comandos del editor. En dos series consecutivas se midieron 1,988 / 2,406 / 5,216 s y 2,634 / 2,376 / 2,089 s. La mediana conjunta fue de 2,391 s. Cinco de los seis armados quedaron por debajo de 5 s. En el más lento, 4,471 s transcurrieron durante las actualizaciones de WPF.

## Incremento 53 · Lienzo de fichas

- Construir permite editar flujos automáticos y subflujos mediante tarjetas, reordenarlas y deshacer su aplicación.
- Fichas y piezas piden unidades al mismo recurso. El calendario avanza entre actividades, preserva el orden de espera y contabiliza por separado las fichas terminadas.
- El formato 16 conserva las secuencias y sus llamadas. La validación compone el efecto de cada subflujo sobre las reservas y detecta llamadas circulares.
- Pruebas de contención en ambas direcciones, ocupación, inventario, llamadas, validación de reservas, edición y persistencia. La prueba WPF abre la ventana, agrega una tarjeta y aplica y deshace el cambio. Verify pasó las 1611 pruebas con cero advertencias y errores. Al incorporar el 52, el caso combinado de tabla y fichas se reabrió en v16; Verify pasó las 1632 pruebas (538 Engine, 358 Application, 380 Persistence y 356 Desktop).

La integración con la rama del programa aprobó 1634 pruebas sin advertencias ni errores. La comparación L1 de 15 pares dio −1,0 % respecto al incremento 52.

## Incremento 52: intercambio con Excel

- El inspector importa y exporta tablas empíricas `.xlsx`. La bitácora exporta los eventos por orden
  cronológico. El lector y escritor tabulares usan ZIP y XML de .NET.
- Con el archivo original `probabilidades.xlsx` se verificaron las frecuencias 24, 56, 66, 40 y 14
  sobre los umbrales 0, 5, 10, 15 y 20. El último intervalo abierto coloca su frecuencia en 20 s
  y el editor explica cómo completar su límite superior.
- **Construir → Inspector → Tablas** importa la matriz numérica de Excel en el borrador y exporta
  sus valores actuales. Una matriz de llegadas con tiempo, cantidad y tipo conservó las filas y sus
  tipos al volver a abrir el libro. La prueba de listas verificó que se conservan los valores negativos y cero.
- Las tres modalidades empíricas conservan puntos, pesos e interpolación al volver a importar.
  Un lector independiente abrió la hoja exportada y obtuvo los mismos cinco pares numéricos.
- Verify aprobó 1614 pruebas (533 Engine, 356 Application, 370 Persistence y 355 Desktop),
  con 0 advertencias y 0 errores, en la rama individual del incremento. Al integrar el 51 y el panel
  de Excel pasaron 1622 pruebas (535 Engine, 356 Application, 376 Persistence y 355 Desktop),
  también con cero advertencias y errores. La integración aprobó 1624 pruebas, incluidas dos que protegen los hitos utilizados como índices. En 15 pares L1 obtuvo +2,7 % frente al incremento 51.

## Incremento 51: tablas y listas globales

El inspector permite guardar matrices numéricas y listas. Las reglas, medidas, expresiones y entradas leen los datos por nombre. Cada entrada tiene su propio cursor de llegadas. La edición participa en el historial y el proyecto usa v15 si contiene tablas. Dos entradas compartieron el horario y ambas cambiaron su producción al modificar una sola fila. Verify aprobó 1605 pruebas con cero advertencias.

## Incremento 50: experimentos guardados

- **Analizar → Experimentos** guarda con nombre una copia del modelo y los ajustes de corrida.
  La versión 14 conserva ese diseño y los indicadores de cada réplica en el archivo. Los proyectos
  sin experimentos conservan su versión mínima.
- Repetir un diseño usa su red, geometría, horizonte, calentamiento y semillas. La última corrida
  completa queda guardada aunque se cancele una repetición. La ejecución reconstruye en la misma
  pestaña el detalle por elemento y las series del diseño.
- **Variantes → Optimizar** ofrece una búsqueda adaptativa sin rejilla. Los dos métodos pueden
  aplicar mínimos y máximos a las medias de los indicadores, las medidas y los hitos. Las
  combinaciones fuera de límites se muestran en la tabla y se excluyen de la recomendación.
- Las pruebas de guardado y reapertura comparan semillas y resultados tras modificar el proyecto.
  En WPF, repetir la línea de referencia produjo 4 salidas con la semilla 42 y reconstruyó las
  tablas de elementos y la serie de 40 s.
- Verify aprobó 1602 pruebas (533 Engine, 356 Application, 360 Persistence y 353 Desktop),
  con 0 advertencias y 0 errores. Compare-L1 dio +1,6 % en 15 pares, con medianas de
  1 407 941 eventos/s en la base y 1 445 418 en la rama.

## Incremento 48: diagnóstico de la corrida

- El calendario observado expone los próximos eventos en orden de tiempo, prioridad y
  secuencia. La bitácora opcional del registro del 49 conserva los 10 000 últimos y cuenta
  los descartados. Los eventos existentes llevan el elemento que los programó y una actividad.
- En **Ejecutar → Diagnóstico** se pueden configurar paradas por elemento o condición. Se
  evalúan al terminar el evento, con todas sus transferencias resueltas. La vista recibe copias
  al detenerse. Los puntos son de sesión y conservan el formato del proyecto.
- Una condición global se dispara al pasar de falsa a verdadera. Si la fórmula falla durante
  la corrida, la sesión muestra el error y permite continuar. El sistema de diagnóstico no
  usa números aleatorios.
- Las pruebas cubren el orden, el límite de la bitácora, la igualdad con el registro apagado,
  el calentamiento, eventos simultáneos y el panel de escritorio. En WPF la parada de la
  línea de referencia se activó a los 4 s, la agenda mostró una llegada a los 10 s y Paso
  añadió un único evento a la bitácora.
- Verify aprobó 1592 pruebas (533 Engine, 352 Application, 357 Persistence y 350 Desktop),
  con 0 advertencias y 0 errores. L1 en 15 pares dio −3,0 % redondeado dentro del límite,
  con medianas de 2 723 101 eventos/s en la base y 2 691 158 en la rama.
  La comprobación final de integración dio −2,1 % en 15 pares (2 650 446 y 2 558 897 eventos/s).

## Incremento 49: gráficas de curso

- El registro opcional del motor guarda tramos exactos de las máquinas, pasos por elemento,
  terminadas y transferencias. Las corridas observadas copian el registro al detenerse.
  Los experimentos, barridos y optimizador siguen usando estadísticas acumuladas.
- Analizar incluye las siete vistas del curso, con tabla y consulta con el puntero. El Gantt
  dibuja las filas visibles y agrupa tramos subpíxel. Los costos se calculan por elemento y
  réplica en la ventana posterior al calentamiento, con tarifas en formato v13.
- El informe HTML incluye el Gantt de hasta 30 máquinas, el histograma de permanencia, la
  salida por hora y tipo, el diagrama de flujo y los costos. La primera réplica alimenta
  esas figuras y el informe señala cualquier límite de registro alcanzado por sus datos.
- Las pruebas comparan resultados con y sin registro, contrastan sus cifras con los resultados
  del motor y verifican los límites, guardado, visualización e informe. En WPF se revisaron las
  siete pestañas con la ventana normal y maximizada. El Gantt mostró 16 s procesando y 24 s
  libre en la línea de referencia, equivalentes a 40 % y 60 % en la barra de estados.
- La revisión añadió pruebas para un viaje que cruza el calentamiento, dos operarios que llegan
  a distinta hora, una máquina que termina fuera de turno y los cortes de la tabla de salida.
- Verify aprobó 1581 pruebas (530 Engine, 347 Application, 357 Persistence y 347 Desktop),
  con 0 advertencias y 0 errores. L1 contra `programa-flexsim` en 15 pares dio −2,9 % de razón
  pareada, con medianas de 2 831 248 eventos/s en la base y 2 769 645 en la rama.
  La comprobación final de integración dio −0,4 % en 15 pares (2 558 006 y 2 627 863 eventos/s).

## Incremento 43: reglas de envío completas y jalar piezas

- El inspector permite preferir el primer destino que acepta la pieza, sortear entre los destinos
  disponibles con sus pesos o calcular el número de conexión. La elección calculada se conserva
  durante el bloqueo. Las conexiones se numeran en el orden visible.
- Una cola, máquina o almacén puede jalar por orden de entrada, tiempo de espera, prioridad o mayor
  valor de una expresión. El requisito se aplica al elegir y la reserva con transportador conserva
  la elección hasta la descarga. Cuando un origen bloqueado se despierta y elige otro destino,
  mantiene la selección y respeta cualquier arbitraje pendiente del receptor.
- Formato v12 solo para proyectos que usan estas opciones. El escritor conserva la versión mínima y
  el lector señala la versión requerida y la ruta JSON para proyectos incompatibles.
- Pruebas de reparto, capacidad, bloqueo, prioridad, semilla, reserva, formato y edición. En WPF,
  las tres reglas nuevas con una máquina que jala dieron 4 salidas y 4 s de permanencia media en
  la línea de referencia.
- Verify aprobó 1544 pruebas (521 Engine, 325 Application, 356 Persistence y 342 Desktop),
  con 0 advertencias y 0 errores. L1 contra `programa-flexsim` en 15 pares: −2,6 % de razón
  pareada, con medianas de 2 438 889 eventos/s en la base y 2 278 220 en la rama.
  La comprobación final de integración dio −1,0 % en 15 pares (2 486 970 y 2 405 586 eventos/s).

## Incremento 41: distribuciones completas

- Primer incremento del programa por niveles (`docs/superpowers/specs/2026-12-05-flexsim-capabilities-program-design.md`);
  diseño corto en `2026-12-05-full-distributions-design.md`.
- 29 familias de FlexSim en un catálogo único (`DistributionFamilies`): nombre del formato, función
  de expresión, etiqueta, ayuda, parámetros con tipo, momentos y validación. `ParametricDistribution`
  las lleva al modelo. Además, la exponencial con ubicación y las tablas empíricas continuas (empirical
  y cempirical de FlexSim).
- Se usan en todos los campos de tiempo, en atributos, en Asignar y en expresiones. En un tiempo, los
  negativos se vuelven a sortear y se exige mediana positiva; en una expresión el valor sale tal cual.
  `exponencial(ubicación; media)` acepta la forma de FlexSim. Los nombres de familia no son reservados:
  los atributos antiguos `gamma` o `beta` siguen funcionando.
- El editor muestra los campos de cada familia con nombre, la media y la desviación con los valores
  escritos, y propone parámetros con la misma media al cambiar de familia.
- Formato v11 (PERSISTENCE.md). Un proyecto sin estas distribuciones conserva su versión. El parámetro
  de intervalo de llegada ya no se ofrece para una exponencial con ubicación.
- Pruebas: 400 000 sorteos por familia contra referencias calculadas aparte en Python (media, varianza y
  tres puntos de la distribución). Las 19 expresiones de tiempo del queso se escriben como tiempo de
  elemento y como expresión con su media teórica. Además: ida y vuelta de cada familia, los nueve
  lugares que guardan distribuciones, rechazos del formato y el editor.
- Verify: 1488 pruebas aprobadas (491 Engine, 325 Application, 340 Persistence, 332 Desktop), 0
  advertencias y 0 errores.
- L1 en 15 pares alternados contra la línea base del incremento 36: mediana de 1 301 475 eventos/s
  contra 1 265 794 (+2,8 %); la mediana del cociente por par es +0,1 %. El equipo rendía menos que en
  mediciones anteriores (cerca de 1,3 millones frente a 2,5 millones), por eso se compara por pares.

## Incremento 40: plano a todo ancho

- Construir y Ejecutar abren el plano a todo ancho. **+ Objeto** busca y agrega por clic, Intro o
  arrastre en 2D y se puede fijar. **Lista** busca por nombre o tipo y centra lo seleccionado en
  2D o 3D. **Inspector** abre las propiedades sin mover el plano. `F11` amplía la planta y mantiene
  las acciones de la cinta, incluido **Ejecutar**.
- La primera versión de la ventana tardó una mediana de 5,96 s para 120 elementos y 100 conexiones.
  En el perfil, las dos corridas completas de control dieron 6,18 s y 6,21 s. Al desconectar solo la
  lista oculta se midieron 4,95 s y al desconectar solo los campos del inspector, 5,69 s. La lista y
  el inspector seguían recibiendo actualizaciones de WPF cuando estaban plegados. Ahora sus enlaces
  se activan al mostrarlos. La medición verifica la lista después del cronómetro.
- La prueba WPF cubre 1000 × 620, filtros, alta con el teclado, menú fijado, centrado, edición,
  activación de enlaces y restauración de la ventana. La revisión directa confirmó pantalla
  completa de 1600 × 900, salida con `Esc` y arrastre con deshacer.

## Incremento 39: rediseño del espacio de trabajo

- Nuevo encabezado con navegación por modo, cinta de ancho completo y biblioteca con grupos
  plegables. La lista de la planta conserva su espacio al abrir esos grupos.
- El inspector adapta su ancho en las pestañas de datos. Las filas de parámetros crecen para
  mostrar valores, grupos y errores. Ejecutar y Analizar comparten el diseño de los indicadores.
- Tema WPF compartido. La barra superior y la cinta se mantienen en controles independientes.
  Se revisó la disposición normal, la ventana compacta y las vistas 2D y 3D.
- Una prueba WPF comprueba la navegación y el espacio para la planta y su biblioteca a 1000 × 620.
  Verify confirmó 1195 pruebas aprobadas, 0 advertencias y 0 errores.
- El armado de 120 elementos y 100 conexiones con la ventana 2D abierta tuvo una mediana de
  3,77 s en tres repeticiones de `scripts/Measure-PlantEditing.ps1`.

## Incremento 38: validación con teoría de colas

- `QueueingTheoryTests` compara el simulador con fórmulas exactas en siete casos:
  - M/M/1;
  - M/M/3 (Erlang C);
  - M/D/1 y M/G/1 con proceso uniforme (Pollaczek–Khinchine);
  - dos máquinas en serie y un lazo de retrabajo del 20 % (Jackson);
  - dos clases de prioridad sin interrupción (Cobham).
- Se comparan 37 cifras: en el sistema, en cola, permanencia, espera, utilización, piezas en proceso,
  salidas por hora y espera y permanencia por tipo.
- Cada caso corre 20 réplicas de 400 000 s con 40 000 s de calentamiento y la semilla 42.
- Criterio: la fórmula debe quedar dentro del intervalo de Bonferroni para las 37 juntas (95 %
  conjunto) y el semiancho del 95 % debe ser menor que el 5 % del valor. Todas pasan. La mayor
  distancia es de 2,99 errores estándar, con un límite de 3,75. Las desviaciones van de −0,1 % a −2,9 %.
- Todas las desviaciones tenían el mismo signo y se investigó. Los casos comparten semilla y, por tanto,
  las mismas llegadas y tiempos sorteados. Con las semillas 1000 a 5000 el M/M/1 se reparte a ambos
  lados (de −0,7 a +2,3 errores estándar en L). El sorteo exponencial es correcto. La tabla completa y
  el análisis están en STATISTICS.md.
- La clase tarda unos 3 s sola en Release. Dentro de Verify, junto a las demás, las pruebas de
  Application pasan de 8 a 21 s.
- Verify: 1194 pruebas aprobadas (349 Engine, 312 Application, 275 Persistence, 258 Desktop), 0
  advertencias y 0 errores.

## Incremento 37: medidas propias, optimizador e hitos

- Parámetros generales: valores libres (`parametro.nombre` en rutas, tiempos, disparadores y medidas)
  y cuatro propiedades nuevas (capacidad de cola, puestos de máquina, vehículos e intervalo de
  llegada). Un valor libre que usa una expresión no se puede quitar ni renombrar.
- Medidas propias con objetivo, evaluadas en cada réplica sobre lo medido. Si una réplica no da un
  valor, queda fuera de la media. Cada medida tiene su serie, su columna en el CSV, una fila en el
  informe y en Escenarios.
- Hitos entre dos elementos. Solo los elementos que participan pasan por la ruta de lógica propia.
  La marca se renueva al volver al origen y la heredan las piezas que nacen al ensamblar o separar.
- Barrido de hasta 3 parámetros (20 combinaciones como máximo, una sola acción de deshacer).
  Optimizador sobre la misma rejilla: la recorre entera si cabe en el presupuesto y, si no, busca por
  patrones desde los valores actuales. Usa números aleatorios comunes y selecciona con intervalos
  pareados de Bonferroni (95 % conjunto). El mejor y los que no se distinguen de él, 5 como máximo,
  pasan a Escenarios.
- Interfaz:
  - Construir → Medidas, con medidas e hitos como borradores que se guardan en un paso del historial.
  - Analizar → Medidas.
  - «Otra medida» en Escenarios.
  - Filas extra del barrido y sección Optimizar en Variantes. Mientras optimiza se muestra Ejecutar con
    «Cancelar lote».
  - Capturas `--capture-measures`, `--capture-measure-results` y `--capture-optimizer`, revisadas a
    mano. Sirvieron para alinear las cabeceras de Medidas y ensanchar la tabla del optimizador.
- Formato v10: `globals`, `milestones`, `measures` y los campos de parámetro nuevos. Las versiones
  anteriores que los traen se rechazan.
- Las pruebas cubren:
  - hitos: cuenta, duración, ruta por tipo, renovación, ausencia y que no cambian la corrida;
  - el lenguaje de medidas y sus errores;
  - el barrido combinado;
  - el optimizador: rejilla completa, patrones reproducibles, empates, Bonferroni frente a un
    cálculo directo, una réplica, combinaciones no válidas, cancelación y cuantiles de Student;
  - la ida y vuelta v10;
  - los paneles de escritorio.
- L1 frente a `b8b63ca`, 15 pares intercalados en Release con 2 millones de eventos por corrida:
  mediana de 2,500 frente a 2,475 millones de eventos/s (+1,01 %, dentro del límite del 3 %).
- Verify: 1186 pruebas aprobadas (349 Engine, 304 Application, 275 Persistence, 258 Desktop), 0
  advertencias y 0 errores.

## Incremento 36: gráficas en vivo e informe

- Ejecutar muestra las series de planta y del elemento seleccionado en un panel plegable, con el
  mismo refresco de la corrida. Analizar añade la pestaña Estados, con la media de las réplicas.
- Los estados incluyen la fracción de bloqueo del período medido. Cuando los contadores superan
  juntos el 100 %, la barra los ajusta proporcionalmente.
- Informe exporta un HTML autosuficiente en A4 con las cifras de Analizar, las series, los estados
  y la comparación de escenarios. Los nombres se escapan y las cifras usan la cultura del usuario.
- Las pruebas cubren las fracciones, los colores, las gráficas en pausa y plegadas, el HTML y la
  exportación desde el escritorio. Se verificaron el panel, la pestaña y un informe con escenarios
  en la aplicación.
- L1 en escritorio, con 9 pares de corridas de dos millones de eventos y refresco normal.
  La primera comparación dio 3,159 millones de eventos/s plegado y 3,116 millones visible (−1,37 %).
  Tras ajustar la altura de las gráficas, las medianas fueron 2,364 millones plegado y 2,373
  millones visible (+0,37 %, dentro del margen del 5 %). La medición se puede repetir con
  `scripts/Measure-LiveCharts.ps1`.
- Verify: 1080 pruebas aprobadas, 0 advertencias y 0 errores.

## Incremento 35: lógica propia

- Los elementos admiten etiquetas numéricas y disparadores ordenados. El motor enlaza las
  expresiones una vez por corrida y usa un flujo de azar por elemento. La ruta puede elegirse con
  una expresión y la máquina puede calcular su duración al iniciar el proceso.
- El inspector edita los valores iniciales, informa errores de sintaxis y muestra valores de corrida
  en pausa. El formato v9 guarda el texto y conserva la escritura mínima para archivos anteriores.
- Las pruebas cubren el lenguaje, los errores de corrida, el azar reproducible, la contrapresión,
  la edición con historial y la lectura de v1 a v9.
- L1, 15 corridas intercaladas por revisión en Release, 2 millones de eventos por corrida. La
  primera comparación fue 2,51 frente a 2,63 millones de eventos/s (−4,66 %). Tras recuperar el
  camino de transferencia sin disparadores, la mediana fue 2,85 frente a 2,89 millones de
  eventos/s de `97ca3ee` (−1,55 %, dentro del límite del 3 %).
- Verify: 1069 pruebas aprobadas, 0 advertencias y 0 errores.

## Incremento 34: experimentos en lote

- Ejecutar todas corre el modelo base y las variantes guardadas con la misma configuración. La
  interfaz muestra el progreso y permite cancelar conservando los resultados disponibles.
- Un barrido genera variantes de un parámetro y registra el conjunto como una sola acción
  en el historial. Se valida el intervalo, los nombres y la capacidad antes de crear variantes.
- Escenarios admite 30 resultados. La gráfica distingue la base, muestra medias e intervalos
  del 95 % e indica el mejor resultado cuando la medida tiene una dirección definida.
- Las pruebas cubren el barrido y su historial, el orden, la cancelación, la actualización de
  resultados, la capacidad y la gráfica. Se comprobó la pestaña Escenarios tras un lote de tres
  variantes en la aplicación.
- Verify: 1015 pruebas aprobadas, 0 advertencias y 0 errores.

## Incremento 33: variantes del modelo

- La tabla de variantes guarda valores alternativos por parámetro y hereda los valores base que
  se dejan en blanco. Cada variante se ejecuta por separado sobre una copia del modelo. El resultado
  se registra en la comparación de Escenarios durante la sesión.
- El formato v7 guarda las variantes. Las pruebas cubren la comparación, una corrida de 16 s por
  pieza frente al modelo base, la independencia del modelo base y la reapertura del proyecto.
- Verificación conjunta de los incrementos 31 a 33: 975 pruebas aprobadas, sin advertencias.

### Correcciones de la revisión

- Guardar una variante comprueba que sus operarios cubran lo que piden las máquinas.
- Editar una petición de operarios comprueba las variantes vinculadas del grupo.
- Renombrar o quitar una variante actualiza su vínculo con la comparación y conserva el resultado.
- Volver a ejecutar el modelo base conserva la referencia que eligió el usuario.
- La fila de un parámetro muestra solo los errores de su propia edición.
- El borrador de la variante conserva sus valores al renombrar parámetros vinculados.
- Verificación final de la revisión: 988 pruebas aprobadas, sin advertencias.

## Incremento 32: parámetros del modelo

- El panel permite vincular la cantidad de operarios, la velocidad de una cinta y el tiempo base
  constante de una máquina. La tabla edita el mismo valor que el inspector, muestra unidades,
  localiza el elemento y permite renombrar el parámetro manteniendo los valores de las variantes.
- Los vínculos se guardan en v6; v8 añade grupo y descripción opcionales. Las pruebas comprueban
  edición, validación en la fila, historial, efecto en la corrida y la ida y vuelta del archivo.
- Verificación conjunta de los incrementos 31 a 33: 975 pruebas aprobadas, sin advertencias.

## Incremento 31: edición rápida en plantas grandes

La medición arma 20 líneas de seis elementos mediante `MainViewModel.AddNode`, el inspector y
`ApplyCommand`, y `MainViewModel.Connect`. Comprueba 120 elementos, 100 conexiones y los tiempos
de proceso aplicados. Con ventana, deja que WPF procese el siguiente ciclo de actualización tras
agregar y aplicar propiedades, y tras conectar. El cronómetro excluye el arranque, la creación del
proyecto vacío y las comprobaciones finales.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Measure-PlantEditing.ps1 -Vista 2D
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Measure-PlantEditing.ps1 -Vista 3D
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Measure-PlantEditing.ps1 -Vista SinVentana
```

**Causa medida.** En una corrida de perfil 2D de 5,09 s, 3,36 s transcurrieron al dejar actualizar WPF.
Al desconectar solo el enlace de «En la planta» el total bajó a 3,15 s, al desconectar el inspector a
3,94 s, y al desconectar el proyecto del plano 2D a 4,58 s. Cada edición volvía a entregar a WPF una
lista completa, incluso cuando las filas eran idénticas. El inspector notificaba vaciados y valores
provisionales al cargar las distribuciones. En 3D, desconectar el proyecto de la vista bajó una corrida
de 7,74 s a 4,61 s. `PlantView3D` rearmaba las mallas fijas de forma síncrona aunque la geometría siguiera
igual. En la primera corrida sin ventana los comandos tardaron 0,068 s. La ruta de edición conserva
las validaciones existentes y la validación completa de la red no se ejecuta con cada cambio.
`-Perfil lista`, `-Perfil inspector`, `-Perfil plano` y `-Perfil escena` permiten repetir las pruebas
de aislamiento. Los tiempos de esas pruebas se solapan y no son sumables.

**Cambios.** La lista conserva su colección observable y las filas existentes. Una edición de
propiedades o rutas no vuelve a cargar la lista. Los campos de distribución reciben directamente
el valor definitivo. La vista 3D agrupa cambios hasta el siguiente render de WPF y conserva la malla
fija cuando los objetos de la escena son iguales. Un movimiento o un tramo de pasillo nuevo sí cambia
la malla. Se conservan la selección, el historial y las comprobaciones al editar.

**Resultados en Release**, Windows con AMD Ryzen 5 5500U y .NET 10. Tres procesos por vista y versión.

| Vista | Mediana antes | Mediana después | Rango después |
| --- | ---: | ---: | ---: |
| 2D con ventana | 5,56 s | 3,28 s | 3,27–3,66 s |
| 3D con ventana | 8,40 s | 4,65 s | 4,08–6,79 s |
| Sin ventana | 0,064 s | 0,056 s | 0,053–0,081 s |

En este equipo no se reprodujeron los 177 s informados inicialmente. Los tres armados en 2D quedaron
por debajo de 5 s. En 3D, dos de los tres cumplieron ese objetivo. Otra pasada para comprobar la
selección de la lista WPF tardó 4,08 s en 2D y 5,58 s en 3D. El perfil 3D llama a `Connect` por código,
ya que el botón «Conectar» está deshabilitado en esa vista.

## Incremento 30: vista 3D

- Especificación: docs/superpowers/specs/2026-12-04-plant-3d-view-design.md; plan:
  docs/superpowers/plans/2026-12-04-plant-3d-view.md. Elegido por el usuario: el 3D que trae WPF, sin
  paquetes, y modelos gratuitos CC0 de Kenney donde encajen.
- Application: `PlantScene` (`Fixtures`, `Contents`, `Bounds`, `Volume`, `Height`) con `SceneObject`,
  `SceneKind`, `MachineLight`, `SceneBounds` y `SceneHeadings` (hacia dónde miran carros y operarios).
  Sin tipos de WPF; probada sin ventanas.
- Desktop/Rendering: `ObjReader` (OBJ y MTL: polígonos, índices negativos, color y textura, V invertida,
  errores con número de línea), `ModelCatalog` (archivo por tipo de elemento, giro, tramo repetido,
  caché y respaldo con el motivo en `Problems`), `ScenePalette` y `SceneModelBuilder` (una malla por
  material con el elemento de cada caja, instancias de modelo con su propia pieza para el clic, suelo
  con cuadrícula). `Controls/PlantView3D` (cámara orbital, clic que selecciona, tarjeta con el estado
  del plano: `GraphSurface.Status` pasa a ser estático). `MainViewModel.Is3D`, `ToggleViewCommand`,
  «Conectar» desactivado en 3D. Capturas `--capture-3d` y `--capture-3d-large`.
- Modelos: Factory Kit 3.0 de Kenney (CC0; el antiguo «Conveyor Kit»), descargado con permiso del
  usuario (kenney_factory-kit_3.0.zip, 4,3 MB). Van en src/Simulador.Desktop/Models, copiados junto a la
  aplicación: hopper-square (entrada), machine-window (máquina), box-large (salida),
  conveyor-long-sides (cinta, repetido), Textures/colormap.png y CREDITOS.txt. Las texturas usan
  coordenadas absolutas (si no, WPF estira la paleta a cada malla) y se muestran sin suavizar.
- Medido con `--capture-3d-large` (20 líneas, 120 elementos, 1.900 piezas y balizas a los 600 s, con
  modelos): escena fija 11 ms, contenido de un refresco 23 ms, todo de nuevo 34 ms, un cuadro dibujado
  por software 176 ms (en pantalla dibuja la tarjeta gráfica). Los tiempos quedan en
  artifacts/desktop-3d-large.txt y un acercamiento en artifacts/desktop-3d-large-close.png.
- Ajustado al mirar las capturas: las piezas de las colas iban en columnas de cuatro capas; ahora van a
  0,45 m (18 por capa en una cola, dos capas para 32).
- Comprobado en la captura (línea con almacén a los 150 s): la máquina procesando con baliza verde y una
  pieza encima, el almacén con piezas listas y pálidas por bahía desde abajo, los carros con su carga y
  la cola con sus piezas, en las mismas posiciones que el plano.
- Cierre: 953 pruebas aprobadas (288 motor, 208 aplicación, 245 persistencia, 212 escritorio), sin
  advertencias.

## Incremento 29: lógica visual con bloques

- Especificación: docs/superpowers/specs/2026-12-04-visual-logic-blocks-design.md; plan:
  docs/superpowers/plans/2026-12-04-visual-logic-blocks.md.
- Model: `LogicBlocks.cs` (`AssignDefinition` con `AttributeChange` y `ChangeOperation`, `WaitDefinition`
  con `WaitRule`, `ResourceDefinition`, `AcquireDefinition`, `ReleaseDefinition`, `SynchronizeDefinition`)
  y sus seis nodos; `AttributeNames` incluye lo que fijan los Asignar; `NetworkDefinition.HoldsParts`.
- Engine: `LogicStates.cs` (`PassState` para Asignar y Soltar, `LineState` para Esperar y Tomar,
  `ResourceState`, `SynchronizeState`, interfaz `IWaitingLine` para dibujar lo que espera). El traslado
  pregunta `MayRelease` después de elegir el destino; un sí compromete (crédito del grupo o unidades
  prestadas). `FlowEntity.Held` (copia al escribir) se devuelve al salir o consumirse; `Retype` cuenta la
  pieza como consumida y creada y conserva atributos y recursos. `NodeSnapshot.IsWaitingCondition`.
- Persistencia v5 (escribe siempre v5, lee v1–v5). Application: `NodeKinds` (utilización, contenido,
  salidas y nombre por tipo, usado por resultados, series, CSV, escenarios y el escritorio), nombres y
  valores iniciales de los bloques, `PlantGeometry` (1,5 × 1,5 m; recurso 3 × 1,5 m), mensajes de
  validación en español y copiar/pegar que lleva el recurso cuando se copia junto.
- Desktop: grupo «Lógica» en la paleta, `InspectorViewModel.Logic.cs` (partial, con `ChangeViewModel`),
  símbolos y colores (índigo #4A55A2 para los bloques, carmesí #A33B4C para el recurso), líneas
  discontinuas del recurso a sus bloques, piezas en espera en todos los bloques que las guardan (el
  símbolo sube sobre ellas) y estados en la planta y en Analizar. `GraphSurface.Kind`/`RoleName`
  quedan reemplazados por `NodeKinds`. Capturas `--capture-logic` y `--capture-logic-build`.
- Corregido de paso: un «Aplicar» correcto después de un error dejaba el mensaje rojo; ahora dice
  «Propiedades aplicadas.».
- Comprobado a mano: dos tarjetas, llegadas cada 1 s de 0 a 9 y máquina de 3 s → las piezas tienen
  tarjeta en [0, 3], [1, 6] y luego ocho tramos de 6 s hasta [24, 30]: 56 unidad·s / (2 × 40 s) = 0,7 de
  utilización, como dan el motor, el experimento y la tabla. En la captura (tres tarjetas, llegadas
  exponenciales de 4 s, máquina de 6 s) a los 150 s: 3 de 3 en uso, 10 piezas esperando unidades,
  24 salidas.
- Cierre: 916 pruebas aprobadas (288 motor, 191 aplicación, 245 persistencia, 192 escritorio), sin
  advertencias.

## Incremento 28: series, exportación y escenarios

- Especificación: docs/superpowers/specs/2026-12-04-analysis-series-export-scenarios-design.md; plan:
  docs/superpowers/plans/2026-12-04-analysis-series-export-scenarios.md.
- Application: `RunSeries` (200 intervalos, `SeriesKind`, `SeriesMeasure`), grabada por `SeriesRecorder`
  (`MoveTo` en vez de `RunUntil`, límites k·H/200); `ProjectRunner` suma las réplicas terminadas en
  orden (`SeriesSum`) y deja `ExperimentResult.Series`; `RunSession.Series` sigue a la réplica 1 al
  correr, al dar pasos, al llegar al calentamiento y al terminar. Las pruebas de sesión que comparan el
  experimento en JSON comprueban también que la serie de la sesión es la de una corrida seguida.
  Nuevo `Application.Analysis`: `ResultsCsv` (elementos, tipos, réplicas, series, escenarios; cultura,
  comillas, BOM) y `ScenarioComparison` (pareada o Welch, «clara»).
- Desktop: pestañas «Series» (`SeriesChart`: línea, calentamiento sombreado, lectura con ratón o
  flechas) y «Escenarios» (`ScenariosViewModel`, Δ ± IC bajo cada cifra, base y medida de elemento a
  elegir, hasta 10, borrados con el proyecto); «Guardar como escenario» y «Exportar…» (diálogo nuevo
  en `IWindowDialogs.Export`, con implementación por defecto para no tocar los dobles de prueba).
  `BindingProxy` lleva el contexto al encabezado de la columna del elemento. Capturas
  `--capture-series` y `--capture-scenarios` (la línea de réplicas: 10 réplicas, calentamiento 2.000 s;
  escenarios con máquina de 8, 7 y 9 s).
- Corregido de paso: con réplicas idénticas (modelo determinista) el semiancho era ruido de redondeo y
  la tabla mostraba «40,000000000000 % ± 0,000000000000 %»; ahora un semiancho menor que 1e-12 de la
  media se muestra como 0.
- Comprobado a mano: llegadas a 0, 10, 20 y 30 s con máquina de 4 s → utilización 1 en [0; 0,2), 0 en
  [4; 4,2) y 18.000 salidas por hora en ese intervalo; en CSV español la fila de la máquina es
  `maquina;Máquina;4;;0,4;;40;;0;;0;;0;`. La misma línea con máquina de 1 s y 3 réplicas: utilización
  40 % → 10 %, Δ −30 % ± 0 pareada y clara; las salidas no cambian (4) y no es clara.
- Cierre: 883 pruebas aprobadas (270 motor, 186 aplicación, 240 persistencia, 187 escritorio), sin
  advertencias.

## Incremento 27: atributos de producto

- Especificación: docs/superpowers/specs/2026-12-03-product-attributes-design.md; plan:
  docs/superpowers/plans/2026-12-03-product-attributes.md.
- Model: `NetworkDefinition.Types` (`EntityTypeDefinition` con nombre, color y prioridad),
  `SourceDefinition.Attributes` (`AttributeAssignment`), `RoutingRule.ByAttribute` con
  `RouteDefinition.Condition` (`AttributeCondition`, `Comparison`) y `ProcessorDefinition.TimeAttribute`;
  la validación exige que cada atributo usado lo fije alguna entrada y limita la planta a 32 nombres.
- Engine: `FlowEntity.Attributes` (arreglo compartido, null sin atributos), prioridad del tipo al crear
  y al derivar, generador propio `Attribute` por entrada, `RoutingState.ByAttribute` con mensaje en
  español si ninguna condición sirve, y tiempo × atributo (primera pieza del lote, más antigua del
  ensamblaje). `PlantMotion.Waiting`, `BeltMotion.Types` y `PlantMotion.Cargo` dan los tipos para
  dibujar; `CargoMotion` va aparte de `VehicleMotion` para no cambiar la igualdad de los vehículos (tres
  pruebas anteriores la comparan). Sin catálogo ni atributos, las 254 pruebas anteriores del motor pasan
  sin cambios.
- Persistencia v4: `types` en la raíz, `source.attributes`, `byAttribute`, `route.condition` y
  `processor.timeAttribute`; un v1–v3 con ellos se rechaza nombrando el campo. Application:
  `TypeCatalogText` (paleta de 8 colores con nombre) y `ConditionText`, con errores en español;
  `EditorDocument.SetTypes` (deshacible) y mensajes en español para atributos sin fijar o dos rutas
  sin condición. Corregido de paso: los cambios de elementos ya no pierden el catálogo de tipos.
- Desktop: «Tipos de producto» en la pestaña Proyecto; «Atributos» en la entrada (filas con tipo y
  distribución); «Según atributo» con «Condiciones, en orden»; «Multiplicar el tiempo por un atributo»
  con la lista de atributos de la planta; piezas pintadas con el color de su tipo en colas, cintas y
  vehículos (`PartColors`); «1 · Tornillo» en la tabla de tipos. Captura `--capture-attributes` (tres
  tipos de color con peso uniforme de 1 a 12 kg: las de más de 6 kg a la máquina, a 0,5 s por kg, y las
  demás a una cinta; parada a los 300 s con la cola seleccionada).
- Comprobado a mano: peso 5 y 2 s por kg → 10 s por pieza (dos piezas que llegan juntas salen a los 10 y
  20 s, media 15 s); ensamblaje de una pieza de 4 kg y otra de 9 kg → producto de 4 kg que tarda 2 s × 4; tipo con
  prioridad 0 en una cola por prioridad pasa a segundo lugar (permanencia 18,5 s en vez de 28,5 s).
- Cierre: 857 pruebas aprobadas (270 motor, 166 aplicación, 240 persistencia, 181 escritorio), sin
  advertencias.

## Incremento 26: horarios y tablas de llegadas

- Especificación: docs/superpowers/specs/2026-12-03-arrival-schedules-and-tables-design.md; plan:
  docs/superpowers/plans/2026-12-03-arrival-schedules-and-tables.md.
- Model: `SourceDefinition.Schedule` (un `ShiftDefinition` que no puede detenerse) y
  `SourceDefinition.Table` (`ArrivalTable`, `ArrivalRow`), que se excluyen. Engine: `WorkClock` (hora ↔
  tiempo dentro del horario, con búsqueda binaria); `SourceState` guarda varias piezas en una cola,
  programa por el reloj de trabajo con horario y crea las filas de la tabla juntas; NodeSnapshot
  `IsOffShift`/`OffShiftTime` también en entradas. Sin horario ni tabla, la entrada programa igual que
  antes (las 243 pruebas anteriores del motor sin cambios).
- Decisión de la hoja de ruta: el intervalo sigue contando desde la salida de la entrada.
- Persistencia v4: `source.schedule` y `source.table`. Application: `ArrivalTableText` («hora cantidad
  [tipo N]» con errores en español), `ShiftText.Parse` con el nombre del campo, y `OffShiftFraction`
  también para entradas en experimentos.
- Desktop: «Llegadas» (cada cierto tiempo / según una tabla) en el inspector de la entrada, «Solo dentro
  de un horario», tabla de varias líneas con «Repetir cada ciclo» y resúmenes; en la planta «por tabla»,
  «con horario», «N esperando» y gris claro fuera de horario; estado «Fuera de horario» en resultados.
  Captura `--capture-arrivals` (tabla diaria de 6:00 20, 10:00 15 tipo 2 y 14:00 20, cola de 5, máquina
  de 5 min, parada a las 6:10 con 13 piezas esperando en la entrada).
- Comprobado a mano: cada hora de 8:00 a 17:00 → llegadas a las 8, 9, …, 16 y 8:00 del día siguiente;
  [0, 50) de 100 s cada 30 s → 0, 30, 110, 140 y 220 s; 35 s de intervalo en [0, 10) de 100 s → 0, 305,
  700 y 1005 s; tabla de 10 s ×3 tipo 2 y 25 s ×1 → 10, 10, 10 y 25 s; repitiendo cada 100 s con
  máximo 7 → 10, 10, 60, 110, 110, 160 y 210 s.
- Corregido de paso: el estado de la entrada en la planta contaba como «creadas» las que ya habían
  salido; ahora cuenta las creadas, que incluyen las que esperan.
- Cierre: 768 pruebas aprobadas (254 motor, 131 aplicación, 216 persistencia, 167 escritorio), sin
  advertencias.

## Incremento 25: máquinas con varias piezas a la vez y turnos

- Especificación: docs/superpowers/specs/2026-12-03-parallel-machines-and-shifts-design.md; plan:
  docs/superpowers/plans/2026-12-03-parallel-machines-and-shifts.md.
- Model: `ProcessorDefinition.Capacity` (1 a 1000, excluye lote, ensamblar y separar) y
  `ProcessorDefinition.Shifts` (`ShiftDefinition(Cycle, Periods)` con `WorkPeriod` y `AtEnd`
  `ShiftEnd.Finish | Pause`). Engine: `ProcessorState` reescrito con puestos (`Station`), cola de
  terminadas por orden de fin, operarios prestados por puesto mediante `IOperatorClient` y
  `OperatorPoolState.Cancel`, eventos de turno con prioridad −2 y congelación con +1;
  NodeSnapshot `IsOffShift`, `OffShiftTime`; `WorkMotion.Place`. Con capacidad 1 y sin turnos, el
  orden de eventos y los resultados son los de antes (las 227 pruebas anteriores del motor sin cambios).
- Persistencia v4: `processor.capacity` (se omite si es 1) y `processor.shifts`. Application:
  `ShiftText` (horario «6:00-14:00; 14:30-22:00» con errores en español) y
  `NodeWindow/NodeSummary.OffShiftFraction` en experimentos.
- Desktop: «Piezas a la vez» y «Trabaja por turnos» (ciclo, horario, al terminar el turno, resumen)
  en el inspector; máquina gris claro fuera de turno, una barra por puesto y «N de M»; estado
  «Fuera de turno» y columna «Fuera de turno» en resultados. Captura `--capture-shifts` (4 puestos,
  100 s por pieza, llegadas exponenciales de media 30 s desde las 6:00, parada a las 14:10 en el
  descanso con tres piezas congeladas).
- Comprobado a mano: 3 puestos de 10 s con 5 piezas → salen a 10, 10, 10, 20 y 20 s y utilización
  50/3/100; turno [0, 50) de cada 100 s con 30 s por pieza → salidas a 30, 60 y 130 s terminando la
  pieza en curso, o a 30, 110 y 140 s si se detiene; avería a los 45 s reparada a los 65 s, fuera de
  turno → sale a 103 s si se detiene y a 68 s si termina.
- Al preparar la captura, la primera versión (30 s por pieza, llegadas cada 9 s) mostraba la máquina
  vacía en el descanso: no había llegado ninguna pieza en los 30 s anteriores a las 14:00, así que todo
  terminó a tiempo. Se cambió el caso para que el descanso encuentre trabajo a medias.
- Cierre: 724 pruebas aprobadas (243 motor, 117 aplicación, 204 persistencia, 160 escritorio), sin
  advertencias.

## Incremento 24: varias piezas por viaje y almacenes

- Especificación: docs/superpowers/specs/2026-12-03-multi-load-and-storage-design.md; plan:
  docs/superpowers/plans/2026-12-03-multi-load-and-storage.md.
- Model: `TransporterPoolDefinition.Capacity` (1 a 1000) y `StorageNodeDefinition` /
  `StorageDefinition(Bays, Levels, MinimumStay)` (`FlowNodeKind.Storage`). Engine: carga por vehículo
  en `TransporterPoolState` (un pedido del mismo origen se suma mientras carga, paradas por orden de
  carga agrupando destinos), `StorageState` (huecos, estancia mínima con generador propio
  `StreamPurpose.Stay`, salida por orden de quedar lista); NodeSnapshot `CarriedCount`, `ReadyCount`,
  `MeanStayTime`; `VehicleMotion.Load` en lugar de `Loaded`. Con capacidad 1 y sin almacenes, todo
  igual que antes.
- Persistencia v4: `transporters.capacity` (se omite si es 1) y `kind: "storage"`. Application:
  prefijo «almacen», 4 × 3 al crearlo, huella de bahías × 1,2 m.
- Desktop: «Almacén» en la biblioteca con su glifo y color, rejilla de bahías × niveles que se llena
  (más clara mientras cumple la estancia), inspector con bahías, niveles, estancia mínima y «Piezas
  por viaje», hasta tres piezas dentro del vehículo, «viajes · piezas» en resultados. Captura
  `--capture-storage`.
- Comprobado a mano: cinco piezas listas en el origen, capacidad 3, 10 m a 1 m/s con 1 s de carga y
  de descarga → entregas a 13, 14, 15, 38 y 39 s, 2 viajes, 5 piezas y 30 m recorridos; estancia
  mínima de 5 s con piezas que llegan a 0 y 1 s → salen a 5 y 6 s aunque la salida esté libre.
- Corregido de paso: en NETWORK.md el título «Transferencias, notificaciones y equidad» había quedado
  pegado al final de la sección de pasillos.
- Cierre: 671 pruebas aprobadas (227 motor, 99 aplicación, 195 persistencia, 150 escritorio), sin
  advertencias.

## Incremento 23: caminos y vuelta a la base

- Especificación: docs/superpowers/specs/2026-12-03-paths-and-home-design.md; plan:
  docs/superpowers/plans/2026-12-03-paths-and-home.md.
- Model: `WaypointNodeDefinition` (`FlowNodeKind.Waypoint`, rutas = tramos entre puntos de paso) y
  `ReturnHome` en transportadores y en operarios que caminan. Engine: `PlantPaths` (acceso por el
  punto de paso más cercano, Dijkstra por destino, entrada por el mejor extremo del tramo donde se
  está), `PlantRoute` (polilínea), `Traveller` (posición, viaje y su interrupción); transportadores y
  operarios viajan por la ruta y vuelven a la base; NodeSnapshot `ReturnTime`; comprobación de que
  cada grupo y sus elementos estén unidos por pasillos. Sin puntos de paso ni base, todo igual que
  antes (las pruebas anteriores no cambian).
- Persistencia v4: `kind: "waypoint"`, `transporters.returnHome` y `operators.returnHome`.
  Application: prefijo «paso», huella 1 × 1 m, conectar solo entre puntos de paso y una vez por par,
  `PlantGeometry.Unjoined` avisa al validar.
- Desktop: «Punto de paso» en la biblioteca, pasillos grises de 1 m con su largo, inspector con tramos
  y casillas «Vuelven a la base», resultados sin puntos de paso. Captura `--capture-paths`.
- Comprobado a mano: entrada (0,0) → p1 (0,5) → p2 (10,5) → p3 (20,5) → salida (20,0) = 30 m en
  lugar de 28,3 por el desvío; regreso interrumpido a 5 m de casa → 5 m hasta el origen; vehículo
  detenido en (15,2) sobre el tramo a–b vuelve por b (7 m) y no por el punto c, más cercano en recta.
- Corregido de paso: un operario que llegó antes que sus compañeros y cuya máquina se avería ya no
  suma como caminando el tiempo que esperó allí.
- Cierre: 651 pruebas aprobadas (218 motor, 98 aplicación, 188 persistencia, 147 escritorio), sin
  advertencias.

## Incremento 22: operarios que caminan

- Especificación: docs/superpowers/specs/2026-12-03-walking-operators-design.md; plan:
  docs/superpowers/plans/2026-12-03-walking-operators.md.
- Model: `OperatorPoolDefinition.WalkSpeed` opcional. Engine: OperatorPoolState con operarios
  identificados (posición, salida y llegada), elige los libres más cercanos, la máquina empieza al
  llegar el último, `Release(máquina)`, retirada con avería a mitad de camino; NodeSnapshot
  `IsOperatorComing` y `WalkTime`; `PlantMotion.Operators`. Sin velocidad, todo igual que antes.
- Persistencia v4: `operators.walkSpeed` opcional. Application: `PlantGeometry.UsesDistances` decide
  si se pasan posiciones al motor y si mover descarta la corrida.
- Desktop: «Caminan hasta la máquina» y velocidad en el inspector; «operario en camino»; metros
  caminados en el grupo; operarios dibujados junto a la máquina. Captura `--capture-walking`.
- Comprobado a mano: 10 m a 1 m/s → la pieza sale a 14 y la siguiente, con el operario ya allí,
  tarda 4; dos operarios a 6 m y 16,4 m → empieza al llegar el segundo; avería a los 3 s con el
  operario a 6 m → queda libre allí, vuelve a pedir a los 13 y llega a los 15.
- Cierre: 629 pruebas aprobadas (210 motor, 95 aplicación, 180 persistencia, 144 escritorio), sin
  advertencias.

## Incremento 21: observación 2D

- Especificación: docs/superpowers/specs/2026-12-03-plant-observation-design.md; plan:
  docs/superpowers/plans/2026-12-03-plant-observation.md.
- Engine: `NetworkRun.GetMotion()` → PlantMotion (BeltMotion, VehicleMotion, WorkMotion); posiciones
  en forma cerrada de las piezas en la cinta, vehículos interpolados entre centros y avance del
  trabajo de cada máquina (congelado en avería). Application: RunSession.Speed, Publishes,
  RunAsync(pausa, pararEn) y Picture (instantánea y movimiento del mismo instante).
- Desktop: lista Velocidad y campo Parar en; la planta usa PlantSnapshot/PlantMotion (cada cuadro)
  y las tablas se refrescan como mucho cada 200 ms; piezas en cintas y colas, vehículos y barra de
  trabajo. Captura `--capture-motion`.
- Comprobado: mover el reloj cada 1/7 s durante 3000 s da la misma corrida; cinta 10 m a 1 m/s →
  piezas en 5,5/4,5/3,5 y, bloqueada, 10 y 9; máquina de 10 s con avería a los 4 s queda en 40 %
  durante la reparación; carro a 1 m/s en (5, 0) a los 5 s y cargado en (10, 0) a los 22 s; a
  20 000× y con paradas en 100 y 700,25 s el resultado es el mismo JSON que ProjectRunner.
- Cierre: 614 pruebas aprobadas (205 motor, 94 aplicación, 175 persistencia, 140 escritorio), sin
  advertencias.

## Incremento 20: control de corrida

- Especificación: docs/superpowers/specs/2026-12-03-run-control-design.md; plan:
  docs/superpowers/plans/2026-12-03-run-control.md.
- Engine: `Simulation.Advance(horizonte, máximo)` y `NextEventTime`; `NetworkRun.Advance`,
  `NextEventTime` y `EventCount`. Application: RunSession (Ready, Paused, Running, Finished,
  Faulted) con RunAsync(pausa), StepAsync y FinishAsync; ProjectRunner acepta la réplica 1 ya corrida.
- Desktop: Ejecutar/Continuar (F5), Pausar (F6), Paso (F10), Reiniciar (Ctrl+Mayús+F5), barra de
  avance y reloj; refresco cada 200 ms. Pausar reemplaza a Detener. Editar descarta la corrida;
  mover la conserva salvo con transportadores (antes, con transportadores, mover dejaba resultados
  que ya no correspondían). Captura `--capture-paused`.
- Comprobado: corrida por pasos, con pausa y por tramos da el mismo JSON de instantánea y
  experimento que ProjectRunner (con y sin calentamiento, 1 y 4 réplicas); un paso al horizonte
  termina exactamente en él; un modelo que falla informa el mismo error.
- Cierre: 600 pruebas aprobadas (201 motor, 89 aplicación, 175 persistencia, 135 escritorio), sin
  advertencias.

## Incremento 19: transportadores (Nivel 2, tercera pieza)

- Especificación: docs/superpowers/specs/2026-12-03-transporters-design.md; plan:
  docs/superpowers/plans/2026-12-03-transporters.md.
- Model: TransporterPoolNodeDefinition, TransporterPoolDefinition(Count, Speed, LoadTime,
  UnloadTime), `RoutingDefinition.TransporterId`, PlantPoint. Engine: TransporterPoolState (pedidos
  FIFO, vehículo libre más cercano, viaje vacío, carga, viaje cargado, entrega y descarga) y reservas
  en NodeState que cuentan para la capacidad de colas, cintas y máquinas (por tipo en ensamblaje).
- Persistencia v4: nodo `transporters` y `routing.transporter`; rechazados en v1–v3. Application:
  PlantGeometry.CompleteLayout/Points y posiciones al motor. Desktop: biblioteca, inspector, casilla
  «Usar transportador», carro en la planta, conexiones discontinuas con su distancia, estados
  «esperando transporte» y columna de viajes; captura `--capture-transporters`.
- Comprobado a mano: 10 m vacío + 2 s carga + 10 m cargado + 1 s descarga a 1 m/s = 23 s; con un
  vehículo, la media de la línea de prueba es 35 s porque vuelve vacío entre viajes. En la captura
  (dos carros, cola a 20,9 m de la máquina) solo uno trabaja: la máquina tiene capacidad 1 y su sitio
  ya está reservado para la pieza en camino, así que la cola queda bloqueada por el destino.
- Cierre: 584 pruebas aprobadas (198 motor, 81 aplicación, 175 persistencia, 130 escritorio), sin
  advertencias.

## Incremento 18: interfaz por modos y planta en metros

- Especificación: docs/superpowers/specs/2026-12-02-plant-in-metres-ui-design.md; plan:
  docs/superpowers/plans/2026-12-02-plant-in-metres-ui.md. Dirección elegida entre tres prototipos
  (.impeccable/mocks/decision/).
- Application: PlantGeometry (huellas, conversión de posiciones antiguas, hueco entre huellas,
  ajuste a 0,5 m y posiciones por defecto cada 10 m). Persistencia: las posiciones v4 son centros en
  metros; v2–v3 se convierten al abrir con centro = (x + 76, y + 42) / 20.
- Desktop: GraphSurface dibuja en pantalla a partir de metros (24 px/m · zoom) con reglas,
  cuadrícula adaptable, huellas reales, rodillos y piezas en la cinta, conexiones de borde a borde,
  cotas del seleccionado y barra de escala; arrastre con ajuste, coordenadas del cursor y modo solo
  lectura. MainViewModel gana Mode (Construir/Ejecutar/Analizar), posición X/Y editable, lista «En
  la planta», texto de guardado y ajuste a la cuadrícula. MainWindow se reorganiza por modos.
- Capturas nuevas: `--capture-build` (cinta seleccionada con sus cotas) y `--capture-analyze`;
  `--capture-types` y `--capture-replications` muestran ahora Analizar.
- Comprobado en la app: la línea de referencia queda con 10 m entre elementos; la cinta de 8 m
  muestra «8,0 m» y huecos de 4,5 m y 4,8 m hasta la cola y la máquina; Ejecutar deja la planta a
  todo lo ancho con la franja (164 salidas, 30 en sistema) y Analizar las tablas.
- Cierre: 550 pruebas aprobadas (189 motor, 76 aplicación, 163 persistencia, 122 escritorio), sin
  advertencias. El motor no cambia.

## Incremento 17: cintas transportadoras (Nivel 2, segunda pieza)

- Especificación: docs/superpowers/specs/2026-12-02-conveyors-design.md; plan:
  docs/superpowers/plans/2026-12-02-conveyors.md.
- Model: ConveyorNodeDefinition y ConveyorDefinition(Length, Speed, Spacing) con Capacity
  (⌊L/s⌋ + 1) y TravelTime. Engine: ConveyorState calcula en forma cerrada cuándo llega el frente al
  final y cuándo hay sitio al principio, y programa ambos instantes; NodeSnapshot gana `IsFull`.
- Comprobado a mano: 10 m a 1 m/s → 10 s y espera 0; tres piezas juntas salen a 10, 11 y 12; 9 m a
  3 m/s con 2 m → una pieza cada 2/3 s; cinta de 4 m bloqueada se llena con 5 piezas, la fuente
  queda bloqueada y, al salir el frente en 104, la siguiente entra en 105; espacio = largo → 2 piezas.
  Corrida de 20 000 s con dos cintas, averías y azar: contenido ≤ capacidad, WIP = suma de
  contenidos y salidas ≤ v/s · tiempo. En la app (llegadas exponenciales cada 5 s, cinta de 8 m a
  0,5 m/s, máquina de 6 s): la cinta se llena (9 de 9) y la máquina trabaja el 98,4 %.
- Formato v4 (aún sin publicar): `kind: "conveyor"` con `conveyor {length, speed, spacing}`.
  Editor: botón «Cinta», inspector con largo, velocidad, espacio y «Recorrido 10 s · caben 11
  piezas»; la planta muestra «Llena/Bloqueada/Moviendo/Vacía · n de N» y los resultados el mismo
  estado. Captura: `--capture-conveyor <png>`.
- Rendimiento L1 (línea sin cintas, 15 corridas): 4,21 M ev/s frente a 3,07 M de la medición del
  incremento 16. La cinta no toca el camino caliente de la línea (solo se añade `IsFull` a la
  instantánea), así que la diferencia es variación de la máquina, no una mejora; no hay regresión.
- Cierre: 532 pruebas aprobadas (189 motor, 69 aplicación, 160 persistencia, 114 escritorio), sin advertencias.

## Incremento 16: operarios (Nivel 2, primera pieza)

- Especificación: docs/superpowers/specs/2026-12-02-operators-design.md.
- Model: nuevo elemento OperatorPoolNodeDefinition (FlowNodeKind.Operators, sin rutas) y
  ProcessorDefinition.Operators = OperatorUse(PoolId, Count, Mode) con modos Processing, Setup y
  SetupAndProcessing. Engine: OperatorPoolState atiende en orden de llegada estricto; la máquina
  pide los operarios antes del tramo que los necesita y espera en el estado nuevo «esperando
  operario» (OperatorWaitTime, IsWaitingOperator). Una avería al trabajar conserva los operarios;
  una avería mientras espera retira la petición y la repite al repararse.
- Comprobado a mano: dos máquinas y un operario → la segunda espera 3 s y el grupo trabaja el 70 %;
  solo para preparar → 30 %; orden estricto (una petición de 2 bloquea a las de 1) → espera de 12 s;
  avería esperando y avería trabajando como dice la especificación. Corrida larga con azar, averías
  y preparación: los estados de cada máquina suman el tiempo y nunca hay más ocupados que operarios.
  En la app (M/D/1 al 80 % con un operario compartido): utilización 38,7 % de la máquina, 194
  salidas, permanencia 10,1 s.
- Formato v4 (aún sin publicar): nodo `kind: "operators"` con `operators.count` y
  `processor.operators {poolId, count, mode}`. Editor: botón «Operarios» en la paleta, línea
  discontinua del grupo a cada máquina, «Ocupados n de N», sección «Necesita operario» en el
  inspector; pegar reasigna el grupo y borrarlo quita el uso de las máquinas en el mismo cambio.
  Captura: `--capture-operators <png>`.
- Rendimiento L1 (línea, 15 corridas intercaladas): 3,07 M ev/s frente a 3,40 M de HEAD (−10 %),
  que incluye los incrementos 14–16; sin operarios el camino caliente solo añade una comprobación
  de nulo, así que la diferencia viene sobre todo de ensamblar y separar y del ruido de la máquina.
- Cierre: 505 pruebas aprobadas (181 motor, 66 aplicación, 151 persistencia, 107 escritorio), sin advertencias.

## Incremento 15: réplicas y calentamiento (Nivel 1, sexta pieza)

- Especificación: docs/superpowers/specs/2026-12-02-replications-warmup-design.md.
- Application: RunSettings.WarmUp y Replications; ProjectRunner ejecuta las réplicas en paralelo
  (semilla Seed + k − 1) y devuelve ExperimentResult con la ventana medida de cada una
  (WindowStatistics por diferencia de instantáneas) y el resumen con Estimate y StudentT. El motor
  no cambia, así que su rendimiento tampoco: no se repitió la medición L1.
- Comprobado a mano: línea de referencia medida de 12 a 40 s → 3 salidas, permanencia 4 s,
  utilización y WIP medio 10/28 (una pieza a medio proceso al empezar). Réplica k igual a una corrida
  suelta con su semilla; resultados idénticos entre ejecuciones. M/M/1 al 50 % con 20 réplicas y en
  la app M/M/1 al 80 % con 10 réplicas: los intervalos contienen permanencia, WIP y utilización
  teóricas (38,6 ± 5,9 s frente a 40; 3,86 ± 0,61 frente a 4; 79,1 % ± 2,2 % frente a 80 %).
- Formato v4 (aún sin publicar) incorpora `run.warmUp` y `run.replications`. Editor: «Calentamiento
  (s)» y «Réplicas» en Proyecto; tarjetas y tablas en «media ± semiancho», pestaña «Réplicas».
  Las columnas de conteo de las tablas pasan a texto. Captura: `--capture-replications <png>`.
- Cierre: 471 pruebas aprobadas (172 motor, 61 aplicación, 139 persistencia, 99 escritorio), sin advertencias.

## Incremento 14: ensamblar y separar (Nivel 1, quinta pieza)

- Especificación: docs/superpowers/specs/2026-12-02-assembly-split-design.md.
- Model: PartCount, AssemblyDefinition(outputType, parts), SplitDefinition(count, outputType);
  lote, ensamblaje y separación se excluyen. Engine: `NodeState.Accepts(entity)` deja que el
  ensamblador rechace piezas que la receta ya tiene; `NetworkRun` separa Ids, entradas
  (`CreatedCount`), generadas y consumidas; las máquinas que ensamblan o cambian el tipo eligen la
  ruta al entregar. Se corrigió además la codificación de RoutingState.cs (Windows-1252 → UTF-8),
  que mostraba mal las tildes del mensaje «llegó … demás tipos».
- Comprobado a mano: sillas de 1 asiento + 4 patas → salidas en 5 y 12, permanencia 6,5, 10
  consumidas y 2 generadas; con tiempo por tipo y preparación → 10,5; separación en 3 con bloqueo
  de 8 s aguas abajo. Corrida de 20 000 s con ensamblaje, separación, averías y rutas: creadas +
  generadas − completadas − consumidas = WIP = suma de contenidos = suma por tipo, y los estados de
  ambas máquinas suman el tiempo. En la app: receta 1:3 con llegadas cada 10 s y proceso 4 → 6
  productos, 2 piezas juntándose y permanencia 24 s.
- Formato v4 (aún sin publicar) incorpora `processor.assembly` y `processor.split`. Editor:
  «Ensambla piezas» (receta tipo:cantidad y tipo resultante), «Separa piezas» (piezas que salen y
  tipo resultante opcional), estado «Juntando piezas» y columna «Consumidas» en Tipos. Captura:
  `--capture-assembly <png>`.
- Rendimiento L1 intercalado con el último commit (15 corridas cada uno, equipo con más ruido que en
  el incremento 13): medianas 3,13·10⁶ frente a 3,27·10⁶ eventos/s (≈4 %, frente al ≈3 % anterior).
- Cierre: 435 pruebas aprobadas (172 motor, 52 aplicación, 128 persistencia, 83 escritorio), sin advertencias.

## Incremento 13: máquinas por lotes (Nivel 1, cuarta pieza)

- Especificación: docs/superpowers/specs/2026-12-02-batch-machines-design.md.
- Model: BatchDefinition(Size, MaxWait). Engine: la máquina guarda sus entidades en un búfer lineal;
  fases juntar → preparar → procesar → entregar; plazo de espera con descarte de plazos obsoletos;
  IsCollecting/CollectingTime/BatchCount. Un lote de uno reproduce exactamente el comportamiento
  anterior: todas las pruebas previas pasaron sin cambios.
- Comprobado a mano: lotes de 3 con proceso 5 → salidas en 7 y 12 y permanencia media 7; plazo
  máximo desde la primera entidad; entrega retenida y bloqueo de 10 s; plazo vencido durante una
  avería → arranque al repararse. En la app, lotes de 3 cada 30 s con proceso 12 → permanencia 22 s.
- Formato v4 (aún sin publicar) incorpora `processor.batch`. Editor: «Procesa por lotes», «Piezas por
  lote», «Espera máxima (s)» y estado «Juntando lote». Captura: `--capture-batch <png>`.
- Rendimiento L1 intercalado con el último commit: medianas 3,46·10⁶ frente a 3,57·10⁶ eventos/s (≈3 %,
  igual que antes de los lotes).
- Cierre: 388 pruebas aprobadas (162 motor, 52 aplicación, 109 persistencia, 65 escritorio), sin advertencias.

## Incremento 12: tiempos de preparación (Nivel 1, tercera pieza)

- Especificación: docs/superpowers/specs/2026-12-02-setup-times-design.md.
- Model: SetupDefinition(Time, Mode) con SetupMode OnTypeChange (predeterminado) o Always.
- Engine: fase de preparación antes del proceso con flujo propio; la avería la interrumpe y reanuda;
  SetupTime/SetupCount/IsSettingUp; cinco estados excluyentes que suman el reloj.
- Comprobado a mano: cambios de tipo en 5 y 10 (no en 20, mismo tipo) → 2 preparaciones y 6 s;
  avería durante la preparación → salida en 11; las llegadas no cambian al activar la preparación.
  En la app, 100 entidades al 50 % entre dos tipos dieron 51 cambios y permanencia 4 + 0,765 s.
- Formato v4 (aún sin publicar) incorpora `processor.setup`. Editor: «Tiene preparación», «Cuándo se
  prepara», estado «Preparando» y columna «Preparación · tiempo». Captura: `--capture-setup <png>`.
- Rendimiento: tras añadir averías y preparación, L1 intercalada con el último commit (que no tiene
  distribuciones, tipos, averías ni preparación) quedaba ~10 % más lenta. Se recortó el camino caliente
  de la máquina (solo el tipo en vez de la entidad, una lectura del reloj, comprobación de preparación
  solo si existe): 15 corridas por lado, medianas 3,43·10⁶ frente a 3,55·10⁶ eventos/s (≈3 %).
- Cierre: 367 pruebas aprobadas (155 motor, 52 aplicación, 101 persistencia, 59 escritorio), sin advertencias.

## Incremento 11: averías de máquinas (Nivel 1, segunda pieza)

- Especificación: docs/superpowers/specs/2026-12-02-breakdowns-design.md. Sin tiempos de preparación.
- Model: BreakdownDefinition(TimeBetweenFailures, RepairTime) en ProcessorDefinition.Breakdowns.
- Engine: avería por reloj, interrupción y reanudación del trabajo restante; eventos de fin obsoletos
  descartados por estado y hora; estados excluyentes y DownTime/FailureCount/IsDown.
- Comprobado con tiempos constantes calculados a mano (caídas [4,7) y [11,14) → salida en 16), entrega
  retenida hasta la reparación, suma de estados = reloj, disponibilidad ≈ 90 % con MTBF 90/MTTR 10 en
  2·10⁶ s, y llegadas idénticas con y sin averías. El horizonte de RunUntil es exclusivo.
- Formato v4 (aún sin publicar) incorpora `processor.breakdowns`. Editor: casilla «Tiene averías»,
  columna «Averías · tiempo» y estado «En avería». Captura: `--capture-breakdowns <png>`.
- Cierre: 352 pruebas aprobadas (149 motor, 52 aplicación, 94 persistencia, 57 escritorio), sin advertencias.

## Incremento 10: tipos de entidad (Nivel 1, primera pieza)

- Especificación: docs/superpowers/specs/2026-12-02-entity-types-design.md.
- Model: TypeShare/TypeTime; SourceDefinition.Types y ProcessorDefinition.TimesByType como listas
  opcionales con igualdad por valor (lista vacía = no configurado); RouteDefinition.Type y regla ByType.
- Engine: FlowEntity.Type; sorteo de tipos con flujo propio; destino por tipo fijado al entrar al nodo;
  tiempos por tipo; acumuladores por tipo con caché del último usado (sin objetos por evento).
- Persistencia v4 con campos opcionales; v1–v3 siguen leyéndose y rechazan campos de tipo.
- Editor: campo «Tipos de entidad», regla «Según tipo» con columna Tipo, «Tiempos por tipo» en la
  máquina y pestaña «Tipos» en resultados. Captura: `Simulador.Desktop.exe --capture-types <png>`.
- Comprobado: proporciones 3:1 convergen (≈0,75 con 4 000 y 40 000 entidades); sumas por tipo igualan
  los totales; un modelo sin tipos da estadísticas idénticas a antes.
- Cierre: 334 pruebas aprobadas (141 motor, 52 aplicación, 87 persistencia, 54 escritorio), sin advertencias.
- Rendimiento: línea L1 intercalada contra el último commit en la misma sesión, medianas ≈3,4·10⁶ eventos/s en ambos.

## Incremento 9: distribuciones de llegadas y de proceso

- Especificación: docs/superpowers/specs/2026-12-02-distributions-design.md.
- Model: Distribution (constante, uniforme, exponencial, triangular, normal truncada, empírica) con
  validación propia. SourceDefinition.ArrivalInterval y ProcessorDefinition.ProcessingTime son
  Distribution; la conversión implícita desde double mantiene el código y las pruebas existentes.
- Engine: DistributionSampler y flujos Arrival/Service por nodo. Camino directo para constantes.
- Archivo v3 con objetos de distribución; v1/v2 se siguen leyendo como constantes.
- Editor: selector de distribución en Entrada y Máquina con parámetros sugeridos y errores en español.
- RED: las pruebas de muestreo, red estocástica, formato y editor se escribieron antes del código y
  fallaron por compilación (tipos inexistentes). Un fallo propio de prueba (helper que sustituía null)
  se corrigió en la prueba.
- Validación estadística: M/M/1 (λ = 0,8, μ = 1) durante 500.000 s con tres semillas:
  utilización 0,799/0,800/0,799 (teoría 0,8); W 4,973/5,001/5,020 (teoría 5); Lq 3,170/3,207/3,219
  (teoría 3,2). La prueba usa ±10 % en W y Lq por la autocorrelación de una corrida con ρ = 0,8.
- Rendimiento con tiempos constantes (línea L1 y BL1), 8 corridas intercaladas contra HEAD en la
  misma máquina: mediana 4,47 M frente a 4,66 M eventos/s (−4 %) y 3,66 M frente a 3,91 M (−6 %).
  La dispersión entre corridas fue mayor (3,5–4,8 M). Mismas asignaciones (504 bytes en fase medida)
  y sin recolecciones. La máquina rindió menos que en la medición de referencia del 27-11 (6,8 M),
  también con HEAD, por eso no se regeneraron los JSON de docs/benchmarks.
- Verify.ps1: 287 pruebas aprobadas (119 Engine, 52 Application, 75 Persistence, 41 Desktop).

## Incremento 8: flujos aleatorios reproducibles

- Especificación: docs/superpowers/specs/2026-12-02-random-streams-design.md. Paso previo a las
  distribuciones; sin cambios de interfaz, formato JSON ni API pública.
- RandomStream (xoshiro256**, sembrado con SplitMix64) sustituye a System.Random en el reparto por
  pesos. StreamSeed deriva la semilla por semilla maestra, Id del nodo (FNV-1a 64 sobre UTF-8) y
  propósito. Antes era `seed * 397 ^ índice`: reordenar nodos cambiaba resultados de nodos intactos.
- RED: RandomStreamTests usa vectores calculados con una implementación independiente de los
  algoritmos de referencia (coinciden con los publicados: SplitMix64(0) = 0xE220A8397B1DCDAF y
  xoshiro256** {1,2,3,4} = 11520, 0, ...). La prueba de red nueva falló con las semillas por índice
  ("Strings differ") antes de conectar el generador; después pasa.
- Cambio de resultados: los modelos con reparto por pesos eligen otros destinos que antes con la
  misma semilla. Ninguna prueba ni medición de referencia dependía de valores de System.Random;
  ningún benchmark ni el proyecto de ejemplo usa reparto por pesos, por eso no se regeneraron.
- Verify.ps1 con SDK 10.0.404: 206 pruebas aprobadas (85 Engine, 52 Application, 46 Persistence,
  23 Desktop), build Release sin advertencias.

## Incremento 7, tercera entrega: limpieza de arquitectura

- Motivo: revisión de arquitectura antes de añadir distribuciones. Las capas y dependencias eran
  correctas; se corrigieron cuatro puntos para que no crezcan con las siguientes entregas.
- Raíz de composición: App.xaml.cs crea ProjectService(JsonProjectStore) y lo pasa a MainWindow y
  MainViewModel. Desktop ya no instancia infraestructura en el ViewModel. CompositionTests verifica
  que abrir usa el IProjectStore inyectado y que los servicios son obligatorios.
- ProjectService deja de exponer CreateRun (devolvía un NetworkRun mutable). Pruebas de persistencia
  y el ejemplo usan ProjectRunner. Dos pruebas nuevas de ProjectRunner cubren el límite de eventos
  simultáneos (estado Faulted con diagnóstico) y que cada ejecución parte de una corrida nueva.
- ProductionLineRun/Snapshot/Definition salen de Engine/Model y pasan a tests/Shared, enlazados en
  Simulador.Engine.Tests y Simulador.Benchmarks. SourceDefinition, QueueDefinition y
  ProcessorDefinition se movieron sin cambios a Model/NodeSettings.cs. El ejemplo de consola usa NetworkRun.
- ResultsViewModel extrae del MainViewModel la presentación de resultados (métricas, filas, textos);
  XAML enlaza Results.*. ResultsViewModelTests cubre estado vacío, filas, estadísticas inválidas y Clear.
- Verificación: 199 pruebas aprobadas (78 Engine, 46 Persistence, 52 Application, 23 Desktop), build
  Release sin advertencias. El SDK 10.0.404 de global.json no estaba instalado en el equipo, así que
  se verificó en una copia temporal con SDK 11 y DOTNET_ROLL_FORWARD=Major, sin cambiar global.json.
  Captura --capture-result revisada: métricas, tabla y contadores del plano iguales a la referencia.
  Ejemplo de consola (línea y persistencia) con los mismos resultados. Benchmarks no re-medidos.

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
