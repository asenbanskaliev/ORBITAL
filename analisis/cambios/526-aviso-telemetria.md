# 526 — el aviso del HUD medido contra la telemetría (C08 R1)

Ítem 526, hallazgo R1 de `analisis/UI-433.md`. El aviso estaba en un `y` fijo
(`168`) y la telemetría crece con el vuelo, así que el cruce se deducía y no se
medía. Esta unidad lo mide en `--hud-test` con los dos rectángulos y, como se
cruzaban, apoya el aviso debajo del alto medido de la telemetría.

## La medición, antes y después

Estado elegido: el vuelo que hoy deja la telemetría más alta (`caso=piezas`,
`alto=321/720` desde `y=14`), con un aviso real visible. Se mide también el más
bajo de la corrida (`caso=luna`, `alto=159/720`), que es el borde por el otro
lado: si el aviso se cruzara incluso ahí, el defecto no dependería de un estado
raro.

`text
antes   HUDTEST aviso caso=piezas telemetria_fin=335 aviso_y=168 cruce=True separacion=-167 entra=True banda=False
antes   HUDTEST aviso caso=luna   telemetria_fin=173 aviso_y=168 cruce=True separacion=-5   entra=True banda=False margen_min=8 ok=False
despues HUDTEST aviso caso=piezas telemetria_fin=335 aviso_y=343 cruce=False separacion=8 entra=True banda=False
despues HUDTEST aviso caso=luna   telemetria_fin=173 aviso_y=181 cruce=False separacion=8 entra=True banda=False margen_min=8 ok=True
`

El veredicto del ítem es **se cruzaban**: los dos estados cruzaban con el código
de antes, incluido el más bajo (`173 > 168`, cinco píxeles de solape). El margen
mínimo que exige la escena es **8 px**: cada etiqueta del HUD dibuja contorno de
4 px (`Hud.CreateLabel`) y el contorno sobresale de la caja de texto, así que con
menos de 8 px entre dos cajas los contornos se tocan aunque las cajas no se
crucen.

Las dos cifras que el encargo pide conservar no se movieron (la corrección es del
aviso, no de la franja):

`text
HUDTEST ancho=915/1280 alto=123/720 lineas=6 con_eva=1 entra=True salida=True bloque_eva=True mas_alto=True
HUDTEST ancho peor=915/1280 tope=999 cuota=0,78 margen=84 libre=281 ok=True
`

## Fragmentos

> **Ya aplicado en `PRUEBAS.md`** el 01/12/2026 (ítem 541): las partes de este
> archivo que van a ese documento ya están ahí, una sola vez y con la cifra
> medida. No se aplican otra vez.

`text
archivo: PRUEBAS.md
donde: fila de `--hud-test` de la tabla de banderas, lista de familias
antes: `energia`, `piezas`, `booster`, `paracaidas`
despues: `energia`, `piezas`, `aviso`, `booster`, `paracaidas`
comando: Godot... --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: tabla «Qué emite `--hud-test`», después de la fila de `piezas`
antes: falta la fila
despues: | `aviso` | 2 | `caso=piezas telemetria_fin=<n> aviso_y=<n> cruce=<bool> separacion=<n> entra=<bool> banda=<bool>`; y `caso=luna telemetria_fin=<n> aviso_y=<n> cruce=<bool> separacion=<n> entra=<bool> banda=<bool> margen_min=<n> texto="<texto>" ok=<bool>` |
comando: Godot... --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: sección «Qué vigila `--hud-test`», después de la viñeta «Telemetría: mide ancho y alto…»
antes: falta la viñeta
despues: - Aviso y telemetría: el aviso se apoya debajo del alto medido de la telemetría (`Hud.PlaceMessage`) y la escena mide los dos rectángulos con la fuente del tema en los dos extremos del alto medido —el vuelo de piezas (`alto=321/720`) y el de la Luna (`alto=159/720`)—, con un aviso real visible. Exige cero intersección entre los dos rectángulos, una separación mínima de 8 px (los dos contornos de 4 px de `Hud.CreateLabel`), que el aviso entre en el viewport y que no se cruce con la franja de controles. Antes el aviso estaba en un `y` fijo (168) y caía dentro de la columna de texto en los dos casos: `telemetria_fin=335` contra `aviso_y=168`, y `telemetria_fin=173` contra `aviso_y=168`.
comando: Godot... --headless --path game -- --hud-test
`

`text
archivo: analisis/C08-VERIFICACION-VISUAL.md
donde: sección 0, fila de R1 del cuadro de vigencia
antes: | R1, el aviso del HUD se dibuja encima de la telemetría | **Abierto** | `Hud.cs:124` (y=168 fijo) contra `HUDTEST... alto=321/720` (`UI-433.md:34`) |
despues: | R1, el aviso del HUD se dibuja encima de la telemetría | **Cerrado**: el aviso se apoya debajo del alto medido de la telemetría y la escena mide los dos rectángulos | `Hud.PlaceMessage` (`Hud.cs:170`); `HUDTEST aviso caso=piezas telemetria_fin=335 aviso_y=343 cruce=False separacion=8 entra=True banda=False` |
comando: Godot... --headless --path game -- --hud-test
`

`text
archivo: analisis/C08-VERIFICACION-VISUAL.md
donde: sección 6, punto 3, primera línea
antes: 3. **Seis hallazgos de `UI-433.md` siguen abiertos** y la ventana los va a mostrar: R1, el
despues: 3. **Cinco hallazgos de `UI-433.md` siguen abiertos** y la ventana los va a mostrar: R3, el
comando: Godot... --headless --path game -- --hud-test
`

## Citas corridas (para el padre)

La unidad agrega miembros en `Hud.cs` antes de `CreateLabel`, así que **toda cita
de `Hud.cs` posterior a `:123` se corrió**. Las que hoy usa la documentación:

- `Hud.CreateLabel`: `Hud.cs:393` → `Hud.cs:447` (el bloque `:393-402` pasa a
  `:447-456`). La citan `analisis/C08-VERIFICACION-VISUAL.md:26` y `:206`, y
  `analisis/UI-433.md:99` y `:224`.
- El `y=168` del aviso ya no existe: `_message` se crea en `Hud.cs:128` y lo
  apoya `Hud.PlaceMessage` (`:170`). `analisis/UI-433.md:24` y `:124` citan ese
  `y` fijo como defecto vigente; el cuadro de la sección 0 de
  `analisis/C08-VERIFICACION-VISUAL.md` lo tomaba de ahí.
- El bloque de la franja de controles de `Hud.cs` no se movió en su contenido;
  `ControlsText` sigue en `Hud.cs:343`.

## Lo que no se tocó

- `docs/MANUAL.md:210-212` ya decía «los avisos temporales debajo» de la
  telemetría. No se toca: el manual describía la intención y el código es el que
  no la cumplía.
- `analisis/UI-433.md` no se edita: es la auditoría del 30/11 sobre otro checkout.
  El cuadro de vigencia de `C08-VERIFICACION-VISUAL.md` es el documento vivo.
- El ancho del aviso no entra en la cuota del 78 % ni en `measuredWidths`: este
  ítem mide el cruce vertical. Un aviso concatenado más ancho que la pantalla es
  R4, otra unidad.
