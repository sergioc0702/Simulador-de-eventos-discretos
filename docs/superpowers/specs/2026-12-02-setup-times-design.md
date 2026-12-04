# Tiempos de preparación (Nivel 1, tercera pieza)

## Objetivo

Modelar el tiempo que una máquina pierde preparándose antes de procesar: al cambiar de tipo de
pieza (cambio de formato) o antes de cada pieza (carga, fijación).

## Modelo

`ProcessorDefinition.Setup`: opcional, `SetupDefinition(Time, Mode)`.

- `SetupMode.OnTypeChange` (predeterminado): se prepara cuando el tipo de la entidad difiere del de
  la última entidad que procesó. La primera entidad no se prepara: la máquina empieza lista.
- `SetupMode.Always`: se prepara antes de cada entidad.
- `Time` es una distribución con flujo propio (`StreamPurpose.Setup = 7`), de modo que activar la
  preparación no cambia llegadas, servicios ni averías. El tiempo de proceso se sortea al terminar
  la preparación, no antes.

## Comportamiento

- La entidad entra a la máquina y ocupa su capacidad durante la preparación.
- Una avería interrumpe también la preparación; al repararse continúa con lo que faltaba.
- Estados excluyentes: preparando, procesando, bloqueada, libre y en avería. Su suma es el tiempo
  observado. La utilización sigue siendo solo el tiempo de proceso.
- Nuevos campos de `NodeSnapshot`: `IsSettingUp`, `SetupTime`, `SetupCount`.

## Formato de proyecto

`processor.setup: {"mode": "typeChange" | "always", "time": {distribución}}`, opcional, en la
versión 4 (todavía sin publicar); las versiones 1–3 lo rechazan.

## Editor

Máquina: casilla «Tiene preparación», selector «Cuándo» (al cambiar de tipo / antes de cada
entidad) y editor de distribución. Planta y tabla muestran «Preparando»; la tabla agrega la columna
«Preparación · tiempo» con cantidad y porcentaje.
