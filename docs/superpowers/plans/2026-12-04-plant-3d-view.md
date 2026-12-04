# Vista 3D de la planta: plan

**Objetivo:** ver la planta en 3D con el mismo modelo, motor y estado que el plano 2D.

**Arquitectura:** `PlantScene` (Application) arma una lista de `SceneObject` en metros; Desktop la
convierte en `Model3DGroup` (`SceneModelBuilder`, con modelos OBJ de `ModelCatalog` cuando los hay) y
la muestra en `PlantView3D`, que alterna con `GraphSurface` por `MainViewModel.Is3D`.

**Especificación:** docs/superpowers/specs/2026-12-04-plant-3d-view-design.md

## Restricciones

- Sin paquetes externos; .NET 10 y WPF.
- Coordenadas: planta (x, y) en metros → mundo (x, altura, y), eje Y hacia arriba.
- Textos de la interfaz en español; 0 advertencias en Verify.ps1.

## Tareas

1. **Escena** (`src/Simulador.Application/PlantScene.cs`, `tests/Simulador.Application.Tests/PlantSceneTests.cs`):
   cuerpos por elemento con sus medidas, patas de cinta, montantes y estantes, pasillos con ángulo y sin
   repetir, piezas de colas, cintas, almacenes, máquinas y bloques, carros con carga, operarios,
   balizas y límites. Pruebas primero.
2. **OBJ** (`src/Simulador.Desktop/Rendering/ObjReader.cs`, `tests/Simulador.Desktop.Tests/ObjReaderTests.cs`):
   v, vt, vn, f (triángulos y polígonos, índices negativos), usemtl, mtllib; MTL con Kd y map_Kd; V
   invertida; errores con número de línea.
3. **Dibujo** (`Rendering/SceneModelBuilder.cs`, `Rendering/ModelCatalog.cs`, pruebas en
   `Plant3DTests.cs`): cajas por material en una malla, dueño por caja, modelos escalados a la huella,
   respaldo cuando falta el archivo.
4. **Vista** (`Controls/PlantView3D.cs`, `MainWindow.xaml`, `MainViewModel.Is3D`): cámara, selección,
   tarjeta, botón 2D/3D, «Conectar» desactivado en 3D, «Ajustar vista» en 3D. Capturas `--capture-3d`
   y `--capture-3d-large` (con tiempos).
5. **Modelos de Kenney** (con permiso para descargar): elegir archivos, tabla rol → archivo y
   orientación, créditos.
6. **Documentación y Verify.ps1**.
