# Incremento 60 · Batería y recarga de AGV

El inspector permite activar batería en un grupo de transportadores. Cada AGV sale de la base, recoge una pieza, la entrega y regresa. Se garantiza autonomía para la vuelta y un margen configurable. Los metros de circulación consumen autonomía. Las esperas y las operaciones de carga y descarga de piezas no la consumen.

La base del grupo ofrece un número configurable de puestos. Un AGV se recarga si el pedido pendiente excede su autonomía restante. Los puestos atienden por orden de llegada a la cola y el tiempo de recarga es proporcional a lo descargado. El movimiento respeta la red de pasillos existente. Una tarea que supera la autonomía de una batería llena genera un diagnóstico.

La vista de ejecución muestra la batería media del grupo y los vehículos cargando o esperando puesto. El modo queda guardado en la versión 21.
