# Incremento 52. Intercambio con Excel

El inspector importa frecuencias desde la primera hoja de un libro .xlsx y exporta una distribución empírica. La entrada y salida usan ZIP y XML de .NET. El modelo, su formato JSON y las semillas mantienen la representación empírica existente.

La hoja acepta columnas identificadas por Valor e Intervalo y un Peso, Frecuencia o Probabilidad. Se admite el encabezado «inetrvalo» que trae el ejercicio del curso. La tabla puede comenzar debajo de un título y a la derecha de columnas vacías. Se prefiere frecuencia a probabilidad si existen ambas. Un libro exportado identifica la interpolación por el encabezado de valores para conservar todas las modalidades. Los valores y pesos vuelven como números de Excel.

Los intervalos contiguos se traducen a la modalidad continua hasta el valor siguiente. Un intervalo final con límite superior explícito añade su extremo con peso cero. Para una clase abierta final (≥20 en el ejercicio), el motor sitúa su masa en el umbral conocido. La interfaz comunica esa elección antes de aplicar. El error de una fila indica dónde corregirla y conserva la edición anterior.

Una API tabular de Infraestructura lee la primera hoja o una hoja por nombre y escribe una hoja de valores. Conserva texto, números, booleanos y posiciones vacías. Lee cadenas compartidas y valores calculados guardados por Excel. Las fórmulas nunca se ejecutan. El reemplazo de un libro se efectúa cuando termina la escritura. La bitácora de Ejecutar permite exportar los eventos registrados, con tiempo numérico en segundos.

El panel Tablas importa matrices numéricas completas de la primera hoja y exporta el borrador que se ve en el panel. La importación conserva el nombre escrito en el editor. Un borrador nuevo toma el nombre de la hoja si este sirve como identificador. Una hoja numérica mantiene sus filas y columnas, incluidos los índices que usa el modelo. Se ignoran únicamente los márgenes vacíos exteriores. El usuario revisa y pulsa Guardar tabla para aplicar la validación del catálogo y registrar la operación en el historial.

La aceptación incluye la lectura del archivo original del curso en esta máquina y una prueba portátil del mismo diseño de hoja. Los ensayos permanentes usan archivos temporales y datos sin rutas personales.
