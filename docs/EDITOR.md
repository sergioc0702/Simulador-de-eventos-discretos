# Incremento 6: editor mínimo 2D

## Inicio y caso de referencia

Windows con .NET 10. Desde la raíz: `./scripts/Run-Desktop.ps1`.
La publicación autónoma `artifacts/desktop/Simulador.Desktop.exe` no necesita instalar .NET.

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
6. En Proyecto configura nombre, horizonte en segundos y semilla. Los decimales aceptan punto o coma,
   sin separadores de miles. Pesos positivos, capacidades positivas o ilimitadas.
7. Guarda (Ctrl+S) o abre (Ctrl+O) un archivo `.sim.json`. Se conservan las posiciones del plano.
8. Ejecuta. Detener solicita cancelación entre eventos y muestra la instantánea parcial.

Eliminar retira el nodo seleccionado y sus conexiones. Esta versión todavía no tiene deshacer.
El guardado exige un modelo válido: las entradas, colas y máquinas deben tener destinos;
no se guardan borradores incompletos. Los mensajes explican qué falta. No hay límite comercial
de 30 elementos; la capacidad práctica depende del modelo y del equipo.

## Separación y memoria

EditorDocument (Application) conserva definiciones inmutables y posiciones. ProjectRunner crea
una corrida independiente dentro de un trabajador; la ventana solo recibe su instantánea final.
La edición queda bloqueada durante ejecución y E/S. No hay acceso concurrente al motor.
Cambiar parámetros borra resultados anteriores; mover una figura conserva los resultados.
Abrir un archivo fallido conserva el proyecto actual. Los cambios pendientes requieren guardar,
descartar o cancelar antes de reemplazar/cerrar.

GraphSurface es una superficie de dibujo WPF con descarte fuera del área visible y caché de texto
limitada al proyecto/instantánea actual. No crea controles por entidad ni conserva fotogramas.
Los resultados usan una tabla virtualizada. Sin temporizadores de refresco ni historial nuevo.
No se promete una cifra universal de RAM: se mide por escenario y se conserva el motor sin cambios.

## Límites del incremento

La vista muestra posiciones y estado final, sin animar entidades. No incluye pausa/paso en interfaz,
copiar, deshacer, renombrar identificadores, recursos, transporte, 3D ni réplicas. El motor mantiene
sus APIs de ejecución por eventos. Los controles nativos tienen navegación de teclado; el plano
se opera con ratón y todavía necesita navegación y exposición accesible de nodos.

Persistencia v2 conserva `layout: [{nodeId,x,y}]` en orden de nodos. Las coordenadas visuales son
finitas y están entre 0 y 1.000.000; no representan metros. El lector admite v1, asignando posiciones
al abrir en el editor; guardar lo convierte a v2. No almacena corridas ni resultados.
