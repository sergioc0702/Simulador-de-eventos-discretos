# Registro del incremento 1

## Alcance acordado

Implementar únicamente calendario, contratos, pruebas y benchmark. Los incrementos 2–8 son
hoja de ruta; el usuario pidió avanzar paso a paso y evitar mezclar funciones antes de validarlas.

## Decisiones

- Repositorio nuevo en outputs/Simulador, rama feature/event-calendar; no había checkout que aislar.
- SDK 10.0.404 instalado localmente en work/dotnet; configuración global del sistema intacta.
- Mantener Model sin tipos ficticios y posponer Application/Infrastructure/Desktop.
- Cancelación cooperativa con excepción y conservación de eventos pendientes.
- Fallo de callback o límite temporal vuelve la corrida no reanudable.
- Double en segundos; menor prioridad numérica primero; horizonte exclusivo.
- xUnit solo para pruebas y benchmark pequeño sin dependencia externa de rendimiento.

## Evidencia de ejecución

- RED: 19 casos compilaron y fallaron con NotImplementedException del contrato aún vacío.
- GREEN: los mismos 19 casos pasaron con el calendario implementado.
- Primera compilación Release completa: cero advertencias y cero errores.
- Benchmark: cinco procesos Release, un millón de eventos por proceso, mediana 446,50 ms;
  10.000 pendientes al finalizar. Datos en docs/benchmarks/calendar-baseline.json.
- Revisión independiente: ningún hallazgo bloqueante. Revisor repitió las 19 pruebas.
- Se añadieron cuatro casos de cobertura sugeridos por la revisión: inserción dinámica por
  prioridad, cancelación por último callback, límite temporal entre llamadas mixtas y excepción
  de cancelación emitida desde un callback. Verificación final con Verify.ps1.

## Continuidad

Antes del próximo incremento, leer README y ARCHITECTURE, ejecutar Verify.ps1 y mantener los
contratos existentes o documentar explícitamente cualquier cambio. No comenzar el editor mientras
la línea generador/cola/máquina/salida no tenga resultados numéricos verificados.

## Incremento 2

- Se continúa en la rama existente sin crear otro checkout; el árbol inicial estaba limpio.
- Alcance: topología fija, FIFO ilimitada, una máquina, tiempos constantes y cantidad finita.
- Nuevas definiciones en Model y estado privado en Engine. No se cambió Simulation.
- RED: 14 pruebas nuevas fallaron con NotImplementedException de ProductionLineRun.
- GREEN: 37 pruebas en total aprobadas y compilación Release sin advertencias.
- Se verificó el ejemplo de consola: cuatro salidas, espera cero, permanencia 4 s y utilización 40 %.
- Se reprodujo un desbordamiento real en las medias al sumar duraciones muy grandes. Prueba RED
  confirmada y corrección con medias incrementales, sin historial ni sumas potencialmente infinitas.
- Se cubrieron errores al agendar una llegada posterior y al iniciar una entidad retirada de cola:
  ambos conservan entidades y vuelven la corrida no reanudable.
- Verificación final: 40 pruebas aprobadas, compilación sin advertencias y formato sin cambios.
- Revisión independiente cerrada sin bloqueos tras comprobar la corrección y los casos añadidos.
- L1 en cinco procesos: 1.000.000 entidades completadas y 2.000.000 eventos por proceso;
  tiempo mediano 296,30 ms, pico working set máximo 26.525.696 bytes, 232 bytes de asignaciones
  durante la fase medida (incluida instrumentación). Datos en production-line-baseline.json.
