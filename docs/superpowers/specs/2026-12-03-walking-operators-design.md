# Operarios que caminan

## Objetivo

Que la distancia entre máquinas cuente también para las personas: un operario asignado tiene que
llegar caminando a la máquina antes de preparar o procesar, como los «operators» de FlexSim. Así la
disposición de la planta afecta a la productividad del personal y se ve en la animación. El usuario
pidió hacer los puntos del roadmap en cadena, con mis decisiones marcadas como corregibles.

## Enfoques considerados

- **Velocidad al caminar opcional en el grupo de operarios (elegido).** Sin velocidad, todo sigue
  igual que hoy (los operarios aparecen al instante); con velocidad, cada operario tiene posición y
  camina en línea recta de centro a centro, como los transportadores. No rompe proyectos existentes.
- Convertir los operarios en transportadores: mezcla dos conceptos (atender máquinas y llevar piezas)
  y obliga a rehacer las peticiones de las máquinas.
- Caminos y pasillos: fuera de alcance hasta que existan también para los vehículos.

## Comportamiento

- Grupo de operarios: «Caminan» con velocidad en m/s (finita, > 0). Al inicio todos están en el centro
  del grupo.
- Las peticiones se atienden como hoy, en estricto orden de llegada. Cuando una cabe, se reservan los
  operarios libres más cercanos a la máquina (empate: el de menor número) y caminan hacia ella; la
  preparación o el proceso empieza cuando llega el último. Mientras tanto la máquina está «operario
  en camino» (cuenta como espera de operario).
- Al soltarlos, los operarios quedan en la máquina donde trabajaron.
- Si la máquina se avería mientras vienen, la petición se retira (como hoy): los que venían quedan
  libres donde estén en ese instante y la máquina vuelve a pedir tras la reparación.
- Resultados del grupo: utilización (asignado, incluido el camino), tiempo caminando y metros
  recorridos. La animación dibuja cada operario de un grupo que camina.

## Datos

- Model: `OperatorPoolDefinition(int Count, double? WalkSpeed = null)`.
- Engine: posiciones requeridas para grupos que caminan y las máquinas que los usan; NodeSnapshot
  `IsOperatorComing`, `WalkTime`, `Distance`; `PlantMotion.Operators` con
  `OperatorMotion(PoolId, Operator, Position, Walking)`.
- Persistencia v4: `operators: {count, walkSpeed}` con `walkSpeed` opcional (se omite sin caminar).

## Fuera de alcance

Operarios que llevan piezas (tareas de traslado), herramientas, prioridades entre peticiones,
volver a una base, caminos.

## Decisiones mías (corregibles)

- Velocidad sugerida al activar «Caminan»: 1 m/s.
- La utilización cuenta el camino como tiempo ocupado (el operario está asignado).
