# Incremento 58 · Huecos y preparación de pedidos

Cada pieza recibe el primer hueco libre por bahía y nivel al ingresar. Conserva esa dirección hasta que sale del almacén. Las plazas prometidas a vehículos siguen ocupando capacidad. El plano 2D y el 3D dibujan las posiciones publicadas.

En el modo de salida por pedido, una orden programada con nombre, hora, tipo opcional y cantidad solicita piezas que hayan cumplido su estancia mínima. El almacén toma primero las piezas compatibles que antes quedaron listas. Si falta stock, la orden queda abierta y asigna piezas nuevas conforme estén listas. Una orden de otro tipo puede avanzar si tiene stock. La pieza queda asignada a un solo pedido y sigue en su hueco hasta que se entrega al destino o al vehículo.

En Ejecutar, con el almacén seleccionado y la simulación detenida, Inventario y pedidos muestra los huecos ocupados y las cantidades pendientes, asignadas y retiradas. El formato 19 conserva el modo y los pedidos. El almacén sin ese modo conserva su salida automática.
