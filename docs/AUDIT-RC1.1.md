# Auditoría funcional · 1.0.0-RC1.1

[Documentación](README.md) · [Inicio](../README.md)

13 de diciembre de 2026. Base local `cb5b20d`. Se utilizó el [modelo educativo de cinco circuitos](../samples/projects/auditoria-33.sim.json) con 44 instancias de las 33 entradas del catálogo.

## Dictamen

Se puede avanzar a RC1.2. Ningún caso revisado mostró pérdida de archivos, cierres inesperados ni resultados numéricos incorrectos. Se corrigieron dos hallazgos importantes y dos menores. El alcance de esta auditoría no acredita todas las combinaciones de parámetros ni constituye la aceptación de la versión estable.

## Hallazgos reproducidos

| ID | Gravedad | Comportamiento previo | Corrección y comprobación |
|---|---|---|---|
| F01 | Importante | El editor descartaba un cambio exclusivo de función de una máquina porque comparaba únicamente sus parámetros de proceso. | Se compara también el rol. La prueba cambia una máquina simple a inspección mediante la API de edición y recupera la anterior con Deshacer. |
| F02 | Importante | Construir consideraba alcanzable una salida conectada únicamente con peso cero aunque el motor enviaba las tres piezas a la otra salida. | El análisis omite esas rutas en las dos reglas que utilizan pesos. Se conservan la conexión y su número de puerto. |
| F03 | Menor | Una válvula cerrada aparecía como «No acepta la pieza» durante un bloqueo. | La fila identifica el cierre y el resumen de estancamiento señala la válvula. El aviso en Construir permite mantener el cierre intencional. El tanque conserva 6 L y al deshacer el cierre se obtienen 16 salidas en una corrida nueva. |
| F04 | Menor | La validación de pesos nulos mostraba un mensaje en inglés sin el nombre del objeto. | Se identifica el origen y se indica cómo corregir los pesos. También se aclararon los mensajes de destinos inválidos. |

## Cobertura

| Área | Prueba y resultado |
|---|---|
| Biblioteca e inspector | Se crean los 33 tipos con el editor en `FullPlantAuditTests`. En `ReleaseAuditTests`, cada una de las 44 instancias conserva su tipo y rutas tras aplicar minutos como unidad, deshacer y rehacer. |
| Edición individual | Se copia cada instancia por separado, se verifica que no arrastra conexiones externas y se deshace. Se elimina cada original y se verifica la retirada de sus conexiones y la recuperación de su posición. |
| Edición por grupo | Se pasa de 44 a 88 objetos. Tras retirar la planta original, la copia conserva sus rutas internas y consigue 22 terminaciones. Se comprueban dos pasos de deshacer y rehacer. |
| Recursos y producción | La planta completa reúne operario, transporte por pasillos, recurso, procesos en paralelo, lotes, etapas, clasificación, ensamble, separación, empaque, peatones y líquido. Se prueban tres semillas, cuatro viajes de transporte y cero pendientes en el modelo de referencia. |
| Archivos | Tras las ediciones se genera un autoguardado temporal, se recupera en otra instancia y se comparan todos los estados finales de los nodos con la corrida original. Sigue vigente el formato 33. |
| Vista 2D y 3D | En el segundo 12 se contrasta el texto de estado del plano con la ficha 3D de cada instancia. Las pruebas de escritorio cubren selección, movimiento, historial, menús, atajos y paneles. La paridad del texto no implica igualdad visual de todas las animaciones. |
| Resultados | La práctica de la primera línea se ejecuta dos veces con reinicio. Se verifican el conteo final, los promedios de cola y sistema, la permanencia, la espera y la utilización. |

### Cálculo de control

En 40 segundos llegan cuatro piezas en los instantes 0, 10, 20 y 30. Con un servicio de 12 segundos salen tres en 12, 24 y 36. La cuarta lleva cuatro segundos en proceso al terminar. Las tres completadas esperan 0, 2 y 4 segundos. La espera media es 2 s y la permanencia media es 14 s. La máquina trabaja los 40 s, con utilización de 100 %. La cola acumula 12 segundos de espera contando la cuarta pieza. Su contenido medio es 12/40 = 0,3. El sistema mantiene en promedio 1,3 piezas.

## Reproducción

```powershell
dotnet test tests/Simulador.Desktop.Tests -c Release --filter "FullyQualifiedName~ReleaseAudit|FullyQualifiedName~AuditBothViews"
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Verify.ps1
```

La verificación en Release aprobó 628 pruebas del motor, 554 de aplicación, 413 de persistencia y 490 de escritorio. Total de 2085 pruebas, sin omisiones, errores ni advertencias. Se incorporaron diez casos automatizados.

## Pendiente

La comparación matemática ampliada con FlexSim corresponde a RC1.2. Quedan para las etapas posteriores el rendimiento durante una clase, la distribución en un equipo distinto y la observación de estudiantes sin experiencia previa.
