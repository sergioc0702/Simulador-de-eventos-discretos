# Incremento 54 · Bibliotecas propias de objetos

Una carpeta contiene un archivo `.simcelda` por selección reutilizable. Los archivos se pueden nombrar, compartir y volver a abrir desde la cinta Construir. La celda guarda objetos y posiciones relativas. Conserva las rutas entre miembros y los ajustes propios de cada objeto. El usuario vuelve a conectar las rutas que cruzaban el límite de la selección.

Las referencias a recursos, operarios, vehículos, elementos vigilados y etiquetas de otros objetos deben resolverse dentro de la celda. Al insertarla, las referencias usan los identificadores nuevos, incluso en expresiones y disparadores. Las celdas admiten entradas y salidas de flujo abiertas. Los parámetros globales, los experimentos y el catálogo de tipos pertenecen al proyecto. El archivo debe ser autónomo respecto a la lógica que usa.

Se eligió el archivo independiente porque permite usar una celda en otra planta o equipo. Incrustarla en cada proyecto exigiría abrir el proyecto de origen para recuperarla. Una inserción crea un único paso del historial y selecciona la copia. Guardarla como proyecto vuelve a usar el formato mínimo habitual.
