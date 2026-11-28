# Hoja de ruta incremental

El usuario autorizó avanzar paso a paso hacia capacidades comparables a FlexSim, priorizando
resultados correctos, claridad, memoria/rendimiento medidos y mantenimiento. Cada entrega se
verifica antes de ampliar el alcance; estas etapas no significan que ya exista paridad funcional.

## Disponible

Calendario determinista, línea básica y redes, capacidades/bloqueo/rutas, estadísticas acumuladas,
persistencia v1/v2, editor 2D, deshacer/rehacer acotado, selección múltiple, copiar/pegar y acciones
de grupo. La vista actual muestra estado final, con ejecución independiente del hilo gráfico.

## Próximas entregas

1. Control de corrida: sesión de ejecución propia, pausa/continuar/reiniciar y avance por eventos;
   primero contrato y pruebas, después controles y actualización visual acotada.
2. Observación 2D: estados y contadores durante la ejecución, velocidad visual y animación limitada,
   manteniendo resultados independientes del refresco y modo rápido sin gráficos.
3. Variabilidad: distribuciones de llegadas/servicio, generadores reproducibles independientes,
   tablas y horarios de llegadas, validación de datos.
4. Productos con atributos: tipos, prioridades, destinos y decisiones según características.
5. Operaciones industriales: lotes, ensamblaje/separación, preparaciones, turnos y averías.
6. Recursos compartidos: solicitar/liberar operadores y herramientas; tareas y arbitraje.
7. Transporte/almacenamiento: recorridos, distancias, velocidades, bandas, vehículos y almacenes.
8. Lógica visual: decisiones, esperas, atributos, recursos y sincronización mediante bloques.
9. Análisis/experimentos: series acotadas, exportación, calentamiento, réplicas, intervalos de
   confianza, comparación de escenarios y posteriormente optimización.
10. Vista 3D sobre el mismo modelo y motor; importación de referencias espaciales según necesidad.

En paralelo, completar alineación/renombrado/borradores del editor, navegación accesible del plano,
pruebas de carga visual y mensajes de validación. Incorporar cada una cuando su contrato sea claro;
no introducir sistemas de plugins, microservicios ni estructuras complejas sin mediciones.
