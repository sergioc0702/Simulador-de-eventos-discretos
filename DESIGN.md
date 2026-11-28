# Diseño del editor de planta

## Dirección y contexto

Modo Operate. El editor sigue la estructura ya acordada: biblioteca izquierda, planta central,
inspector derecho y resultados inferiores. La primera superficie prueba construir y ejecutar la
línea de referencia. La decisión visual de implementación es papel técnico con leyenda clara:
cuadrícula únicamente en el plano, superficies neutras y controles nativos de Windows.

La exploración de sistemas consideró editor nativo, hojas de ruta, diagramas de colas, papel
técnico, cuaderno de laboratorio, mapas de redes y hojas de calidad. Se adopta el cuarto: conserva
la libertad espacial de la planta y deja los controles fuera del dibujo. Las alternativas de
líneas espectrales, códigos de catálogo y notación de movimiento no expresan mejor la tarea:
se conserva su disciplina de alineación, identidad visible y redundancia forma/texto, sin usar
sus motivos. Las variantes decorativas no cambian la estructura funcional aprobada.

## Sistema

- Segoe UI, 13–14 para controles, 18–22 para título, números legibles sin tipografía ornamental.
- Texto principal #172B3A; secundario #526575; superficies #FFFFFF / #F3F6F8; plano #F8FAFC.
- Selección #176B91; acción principal #126A58; error #A32932. El estado siempre incluye texto.
- Biblioteca y formularios compactos; separaciones claras entre edición, ejecución y resultados.
- Fuentes, colas, máquinas y salidas tienen geometría y etiquetas constantes. Los contadores
  representan datos reales; todavía no se dibuja un control por entidad ni se simula animación.

## Comportamiento

Agregar por clic o arrastre; seleccionar y mover; conectar origen y destino; aplicar propiedades.
Guardar/abrir conserva posiciones. Ejecutar usa un worker; la interfaz recibe el resultado final.
Detener conserva resultados parciales. Edición bloqueada durante ejecución/E/S y errores en línea.
Confirmación de cambios al abandonar un documento; diálogos nativos para elegir archivos.

## Límites de esta entrega

Primera versión funcional del editor; las animaciones, sesiones por pasos y edición avanzada son
el siguiente incremento. Los modelos deben estar conectados y ser válidos para guardar/ejecutar,
manteniendo el contrato de persistencia. Se carga inicialmente la referencia como ejemplo editable.
