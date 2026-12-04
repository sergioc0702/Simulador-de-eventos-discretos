# Operarios (Nivel 2, primera pieza)

## Objetivo

Recursos compartidos: un grupo de operarios atiende varias máquinas y una máquina no puede trabajar
si no tiene los operarios que necesita. Con menos operarios que máquinas aparecen esperas y la
utilización de las máquinas baja aunque haya piezas.

## Modelo

- Nuevo elemento `OperatorPoolNodeDefinition(Id, OperatorPoolDefinition(Count))`, tipo
  `FlowNodeKind.Operators`. Es un elemento de la planta pero no recibe ni envía piezas: no tiene
  rutas y ninguna ruta puede apuntar a él. `Count` entero entre 1 y 10 000.
- `ProcessorDefinition.Operators = new OperatorUse(PoolId, Count = 1, Mode)`; `Mode`:
  `Processing` (por defecto, solo para procesar), `Setup` (solo para preparar) o
  `SetupAndProcessing` (los toma antes de preparar y los suelta al terminar de procesar).
  El grupo debe existir y `Count` no puede superar su tamaño.

## Comportamiento

- La máquina pide los operarios justo antes del tramo de trabajo que los necesita. Si no hay
  suficientes, espera en el estado nuevo «Esperando operario»; al concederse, empieza.
- El grupo atiende las peticiones en orden de llegada estricto: si la primera pide 2 y hay 1 libre,
  las demás esperan detrás (evita que una máquina que pide varios espere para siempre).
- Los operarios se sueltan al terminar el tramo (antes de entregar la pieza, aunque la máquina
  quede bloqueada después).
- Una avería durante el trabajo conserva los operarios asignados (atienden la máquina parada); una
  avería mientras espera operario retira la petición, que se repite al repararse.
- Estados excluyentes de la máquina: se añade «esperando operario» (`OperatorWaitTime`,
  `IsWaitingOperator`); siguen sumando el tiempo observado.
- Grupo: contenido = operarios ocupados; contenido medio = ocupados en promedio; utilización =
  ocupación media / tamaño; `WaitingRequests` = máquinas esperando ahora.

## Formato de proyecto (v4)

Nodo `{"id": "operarios", "kind": "operators", "operators": {"count": 2}}` sin `routing`, y
`processor.operators: {"poolId": "operarios", "count": 1, "mode": "processing"}` (`mode`:
`processing`, `setup` o `setupAndProcessing`). Las versiones 1–3 lo rechazan.

## Editor

Paleta: «Operarios» (grupo de personas). Inspector del grupo: cantidad. Inspector de la máquina:
casilla «Necesita operario», grupo (lista), cuántos y para qué. La planta dibuja una línea
discontinua del grupo a cada máquina que lo usa y muestra «Ocupados n de N». Resultados: estado
«Esperando operario» y la utilización del grupo.
