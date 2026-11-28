# Incremento 6: editor mínimo 2D

## Inicio y caso de referencia

Windows con .NET 10. Desde la raíz: `./scripts/Run-Desktop.ps1`.
La publicación autónoma `artifacts/desktop-history/Simulador.Desktop.exe` no necesita instalar .NET.
El lanzador Abrir-Simulador.cmd apunta a esta versión con historial; la carpeta desktop anterior
se conserva para no interrumpir una sesión abierta. Guarda y cierra esa sesión antes de cambiar.

Al abrir aparece una entrada, cola ilimitada, máquina y salida. Ejecutar (F5) hasta 40 s produce
4 salidas, espera media 0 s, permanencia media 4 s y utilización de máquina 40 %.
Cambiar el proceso a 6 s produce permanencia 6 s y utilización 60 %.

## Construir una planta

1. Nuevo (Ctrl+N) crea una planta vacía, previa resolución de cambios sin guardar.
2. Haz clic en Entrada, Cola, Máquina o Salida, o arrastra desde la biblioteca al plano.
3. Arrastra nodos para posicionarlos. Arrastra el fondo para desplazar; rueda para zoom; Ajustar encuadra.
4. Conectar: pulsa el origen y después el destino. Escape termina el modo. No se admiten conexiones
   duplicadas, hacia entradas, desde salidas ni un nodo consigo mismo. La segunda salida cambia
   destino fijo a turnos. Otras reglas se eligen en propiedades.
5. Selecciona un elemento y edita sus propiedades; Aplicar confirma. También se aplican antes de
   cambiar selección, guardar o ejecutar. Un valor inválido conserva la selección para corregirlo.
6. En Proyecto configura nombre, horizonte en segundos y semilla; Aplicar configuración confirma
   esos campos como un paso. Los decimales aceptan punto o coma,
   sin separadores de miles. Pesos positivos, capacidades positivas o ilimitadas.
7. Guarda (Ctrl+S) o abre (Ctrl+O) un archivo `.sim.json`. Se conservan las posiciones del plano.
8. Ejecuta. Detener solicita cancelación entre eventos y muestra la instantánea parcial.

Eliminar retira los elementos seleccionados y sus conexiones; Deshacer permite restaurarlos.
El guardado exige un modelo válido: las entradas, colas y máquinas deben tener destinos;
no se guardan borradores incompletos. Los mensajes explican qué falta. No hay límite comercial
de 30 elementos; la capacidad práctica depende del modelo y del equipo.

## Selección y grupos

Ctrl+clic agrega o quita elementos de la selección. Mayús+arrastrar sobre el fondo selecciona los
elementos tocados por el rectángulo. Todo o Ctrl+A selecciona la planta completa. Un clic en un
elemento fuera del grupo cambia a selección individual; arrastrar un miembro del grupo mueve a
todos. El desplazamiento se limita como conjunto en los bordes del plano para mantener distancias.
Escape cancela el gesto antes de confirmar. Con varios nodos el inspector muestra instrucciones;
para editar propiedades selecciona uno solo. Seleccionar y copiar no generan pasos de historial.

Copiar/Ctrl+C guarda el grupo en el portapapeles interno de la aplicación. Pegar/Ctrl+V duplica
ese grupo con identificadores nuevos y un desplazamiento adicional de 32 unidades por pegado.
Se conservan parámetros, posiciones relativas, orden, reglas y pesos; solo se copian conexiones
entre miembros del grupo. Las conexiones con elementos externos se omiten y pueden requerir
reconexión o ajustar pesos antes de guardar/ejecutar. No se enlaza la copia con el grupo original.
El portapapeles conserva únicamente la última selección copiada y sirve al crear/abrir otra planta
en la misma ventana; no se comparte con otras ventanas ni con aplicaciones externas.

Pegar, mover o eliminar todo un grupo cuenta como un solo paso de deshacer/rehacer, conservando
el orden y las conexiones restauradas. Eliminar también retira las conexiones entrantes desde
elementos ajenos al grupo. Los valores inválidos del inspector impiden la acción y conservan la
selección y el portapapeles anteriores. Dentro de campos de texto Ctrl+A/C/V mantiene la selección,
copia y pegado nativos del texto. Las acciones de modelo se bloquean durante ejecución y E/S.

## Deshacer y rehacer

Usa los botones del plano, Ctrl+Z para deshacer y Ctrl+Y o Ctrl+Mayús+Z para rehacer. Dentro de un
campo de texto los atajos actúan sobre ese texto; los botones actúan sobre el modelo. Cambiar
selección o zoom no crea pasos. Un arrastre completo cuenta como un solo paso al soltar el ratón.

El historial conserva hasta 100 operaciones de agregar, eliminar, mover, conectar, editar propiedades
y configurar el proyecto. Los campos pendientes válidos se confirman antes de usar los botones;
Deshacer revierte el último grupo confirmado. Si algún campo es inválido, no se modifica el modelo
ni se descarta rehacer. Una edición nueva confirmada elimina la rama de rehacer. No hay historial
durante corridas/E/S; Nuevo y Abrir empiezan con historial vacío. El historial no se guarda en JSON.

Deshacer hasta la revisión guardada quita la marca de cambios pendientes, incluso tras reconstruir
el grafo. Restaurar historial limpia resultados y cancela el modo Conectar; la selección se conserva
si el nodo todavía existe. Rehacer no recupera resultados de una corrida anterior.

## Separación y memoria

EditorDocument (Application) conserva definiciones inmutables y posiciones. ProjectRunner crea
una corrida independiente dentro de un trabajador; la ventana solo recibe su instantánea final.
La edición queda bloqueada durante ejecución y E/S. No hay acceso concurrente al motor.
Cambiar parámetros borra resultados anteriores; mover una figura conserva los resultados.
Abrir un archivo fallido conserva el proyecto actual. Los cambios pendientes requieren guardar,
descartar o cancelar antes de reemplazar/cerrar.

GraphSurface es una superficie de dibujo WPF con descarte fuera del área visible y caché de texto
limitada al proyecto/instantánea actual. No crea controles por entidad ni conserva fotogramas.
Los resultados usan una tabla virtualizada. Sin temporizadores de refresco ni historial de ejecución.
EditorHistory conserva solo definiciones/posiciones afectadas por cada edición, sin copias completas
de la planta. El límite de 100 operaciones no es un máximo de bytes: borrar un nodo muy conectado
retiene temporalmente sus conexiones para poder recuperarlas. Se liberan referencias de pasos
descartados al superar el límite o crear otra rama. El marcador de guardado conserva un número
de revisión, sin mantener otro proyecto completo en memoria.
No se promete una cifra universal de RAM: se mide por escenario y se conserva el motor sin cambios.

## Límites del incremento

La vista muestra posiciones y estado final, sin animar entidades. No incluye pausa/paso en interfaz,
alineación automática, renombrar identificadores, recursos, transporte, 3D ni réplicas. El motor mantiene
sus APIs de ejecución por eventos. Los controles nativos tienen navegación de teclado; el plano
se opera con ratón y todavía necesita navegación y exposición accesible de nodos.

Persistencia v2 conserva `layout: [{nodeId,x,y}]` en orden de nodos. Las coordenadas visuales son
finitas y están entre 0 y 1.000.000; no representan metros. El lector admite v1, asignando posiciones
al abrir en el editor; guardar lo convierte a v2. No almacena corridas ni resultados.

## Medir la edición

`./scripts/Measure-Editor.ps1 -Repetitions 5` ejecuta G1 en cinco procesos nuevos Release.
La carga tiene 5.000 salidas y un grupo de 2.500: copiar, pegar, mover, eliminar, deshacer tres,
rehacer tres y deshacer tres. Comprueba restauración exacta y termina con tres entradas de rehacer.
La referencia en benchmarks/editor-group-baseline.json registra mediana 115,60 ms para las doce
mutaciones (incluye copiar y validaciones), 17.949.672 bytes asignados y una diferencia aproximada
de 876.464 bytes gestionados tras GC. Las asignaciones transitorias no son memoria retenida.
Es una primera referencia de edición sin WPF, sin rutas y sin simulación: no mide fluidez ni
memoria de gráficos o redes conectadas, y no demuestra una mejora frente a la versión anterior.
