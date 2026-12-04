# Vista 3D de la planta

## Objetivo

Punto 10 del orden acordado (punto 10 de la hoja de ruta): ver la misma planta en tres dimensiones,
con el mismo modelo y el mismo motor. La 3D es otra forma de mirar: no cambia el motor, el archivo ni
la edición. El usuario eligió el 3D que trae WPF (sin paquetes) por ser lo más fácil de implementar y de
mantener, y modelos gratuitos CC0 de Kenney donde encajen.

## Enfoques considerados

- **3D de WPF (`Viewport3D`) con una escena intermedia (elegido).** Application convierte proyecto +
  estado + movimiento en una lista de objetos (qué es, dónde está, cuánto mide); Desktop la dibuja.
  Sin dependencias; la escena se prueba sin ventanas y el dibujante se puede cambiar.
- HelixToolkit sobre DirectX 11: más rápido y con importadores, pero con dependencias sin mantenimiento.
- Dibujante propio (Direct3D u OpenGL): control total, demasiado trabajo para lo que se necesita.

## Comportamiento

- Botón **2D / 3D** en la barra de la planta, en Construir y en Ejecutar. En 3D se mira y se selecciona
  (un clic elige el elemento en el inspector); mover, conectar y agregar siguen en 2D («Conectar» se
  desactiva en 3D). Eliminar, copiar, pegar y deshacer actúan sobre la selección como siempre.
- Cámara: arrastrar con el botón izquierdo orbita, con el derecho o el central desplaza, la rueda
  acerca. Teclado: flechas orbitan, + y − acercan. «Ajustar vista» vuelve a la vista isométrica con
  toda la planta. La cámara no se guarda en el archivo.
- Suelo con cuadrícula de 1 m y líneas cada 5 m, como el plano. Luz ambiente y una luz direccional.
- Cada elemento a su huella real en metros:
  - Entrada 2 × 2 × 1 m; salida 2 × 2 × 0,6 m; máquina 2,5 × 2 × 1,2 m con una baliza de estado
    (verde trabajando, ámbar preparando, naranja bloqueada, rojo en avería, gris libre, gris claro
    fuera de turno) y las piezas en proceso encima.
  - Cola: plataforma de 0,15 m con las piezas que esperan (hasta 32) en filas y capas.
  - Cinta: banda a 0,8 m sobre patas cada 2 m como mucho, con las piezas en su posición.
  - Almacén: un montante por bahía y un estante por nivel (1 m por nivel); las piezas en sus huecos,
    más pálidas mientras cumplen su estancia mínima.
  - Operarios y transportadores: su base pintada en el suelo; operarios de 1,7 m (en su base si no
    caminan, donde están si caminan) y carros de 1,2 × 0,8 m con lo que llevan.
  - Puntos de paso y pasillos: marcas y bandas de 1 m pintadas en el suelo.
  - Bloques de lógica y recursos: fichas planas de su color con su símbolo, con las piezas que esperan.
- Los cuerpos altos son gris claro con una franja de su color de rol arriba; lo plano, del color de rol.
  Las piezas son cubos del color de su tipo.
- Modelos: si hay un modelo OBJ para el tipo de elemento, se usa escalado sin deformar a su huella; si no
  hay o no carga, la forma simple. La cinta repite su tramo a lo largo. Los modelos van con la
  aplicación, con un archivo de créditos.
- El elemento seleccionado se marca con un volumen azul translúcido, y una tarjeta en la esquina dice su
  nombre, tipo y estado.

## Datos

- Application: `PlantScene` (`Fixtures(project)`, `Contents(project, snapshot, motion)`, `Bounds`),
  `SceneObject` con `SceneKind`, centro en planta, altura de la base, medidas, ángulo, rol, tipo de pieza
  y estado de baliza (`MachineLight`). Sin tipos de WPF.
- Desktop: `ObjReader` (OBJ y MTL a datos), `ModelCatalog` (archivo por rol, caché, respaldo),
  `SceneModelBuilder` (escena a `Model3DGroup`; las cajas del mismo material en una sola malla, con el
  elemento de cada caja para la selección) y `PlantView3D` (cámara, selección, tarjeta).
- Medición: captura `--capture-3d-large` que arma una planta grande y escribe los tiempos.

## Fuera de alcance

Editar en 3D, modelos propios por elemento, glTF, sombras, texto en 3D, recorrido en primera persona,
grabar video y animación interpolada entre refrescos.

## Decisiones mías (corregibles)

- 3D de WPF sin paquetes, detrás de una escena intermedia probada sin ventanas.
- En 3D solo se mira y se selecciona; la edición queda en 2D.
- Medidas y alturas de arriba; cubos de 0,4 m para las piezas.
- Baliza de estado en las máquinas con esos colores.
- Modelos OBJ escalados sin deformar a la huella; respaldo a formas simples; la cámara no se guarda.
- Vehículos y operarios miran hacia donde se mueven (el dibujante recuerda la posición anterior).
