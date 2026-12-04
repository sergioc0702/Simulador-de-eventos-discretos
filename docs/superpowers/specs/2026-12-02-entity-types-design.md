# Tipos de entidad (Nivel 1, primera pieza)

## Objetivo

Que un mismo modelo mueva productos distintos: cada entidad lleva un tipo entero, la entrada
decide el tipo, las reglas de salida pueden enviar cada tipo a su destino, cada máquina puede
tardar distinto según el tipo y los resultados se informan por tipo. Es la base de averías por
producto, preparaciones (setup) y ensamblaje, que llegan en piezas posteriores.

## Modelo

- `FlowEntity.Type`: entero ≥ 1. Sin configuración, todas las entidades son tipo 1, de modo que
  los modelos existentes dan exactamente los mismos resultados.
- `SourceDefinition.Types`: lista opcional de `TypeShare(Type, Weight)`. Un solo elemento asigna
  siempre ese tipo; varios eligen al azar según el peso con un flujo propio
  (`StreamPurpose.EntityType = 4`), así que agregar tipos no altera llegadas ni servicios.
  Tipos únicos y ≥ 1; pesos finitos ≥ 0 con suma > 0.
- `RouteDefinition.Type`: tipo que acepta esa ruta. Solo se usa con la regla `ByType`
  («Según tipo»); en las demás reglas debe quedar vacío. Con `ByType` cada tipo aparece como
  máximo una vez y puede existir una ruta sin tipo que recibe «los demás tipos».
  El destino se fija al entrar al nodo, igual que la regla por pesos. Si llega un tipo sin ruta
  ni ruta «los demás», la corrida falla con un mensaje que nombra nodo y tipo.
- `ProcessorDefinition.TimesByType`: lista opcional de `TypeTime(Type, Time)`. Un tipo con
  tiempo propio lo usa; el resto usa `ProcessingTime`. Todos comparten el flujo de servicio.
- Las definiciones conservan igualdad por valor (listas comparadas elemento a elemento).

## Estadísticas

`NetworkSnapshot.Types` lista, por tipo y en orden ascendente: creadas, completadas, en sistema,
permanencia media y espera media en colas de las completadas. Se acumulan de forma incremental,
sin objetos por evento; un modelo de un solo tipo usa un acumulador en caché.

## Formato de proyecto: versión 4

- `source.types`: `[{"type":1,"weight":3}, ...]`, opcional.
- `routing.rule`: nuevo literal `"byType"`; `routes[i].type`: entero opcional.
- `processor.timesByType`: `[{"type":2,"time":{distribución}}]`, opcional.
- Se escriben siempre como versión 4. Las versiones 1–3 se siguen leyendo; si contienen alguno
  de los campos nuevos se rechazan como proyecto inválido.

## Editor

- Entrada: campo «Tipos de entidad» con `tipo:peso` separados por punto y coma (`1:3; 2:1`);
  vacío o `1` = todas tipo 1.
- Reglas de salida: opción «Según tipo» y columna «Tipo» en la tabla de conexiones
  (vacía = los demás tipos).
- Máquina: «Tiempos por tipo», una lista con un editor de distribución por tipo, botón para
  agregar el tipo escrito y para quitar cada uno.
- Resultados: pestañas «Elementos» y «Tipos».

## Fuera de alcance

Nombres de tipo, colores por tipo en la planta, atributos numéricos libres, prioridad por tipo y
decisiones con expresiones. Se agregan cuando un caso real los necesite.
