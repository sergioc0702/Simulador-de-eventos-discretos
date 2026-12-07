# Incremento 57 · Sensores, estaciones y conexiones de cintas

Cada cinta admite puntos con nombre medidos desde la entrada. Un sensor registra una pieza cuando la alcanza. Una estación registra la llegada y mantiene esa pieza detenida el tiempo configurado. Las piezas de atrás acumulan respetando la separación y pueden seguir avanzando las que están delante de la estación. El avance se calcula entre eventos, incluida la liberación del inicio de la cinta.

Las salidas de una cinta se usan como desvío con la regla Según tipo. Para una unión, varios ramales conectan a una cinta y la cinta puede elegir entre ellos con las reglas existentes de Jalar. El recorrido de las cintas sin puntos mantiene su algoritmo. Un proyecto requiere formato 18 solo si tiene una cinta con puntos o con una regla de entrada Jalar.
