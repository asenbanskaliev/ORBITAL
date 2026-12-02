# 615 — `franja_pixeles` medida con ventana

## Qué pedía la deuda

La familia `franja_pixeles` de `--hud-test` salía `[no-medido]` en cada corrida
de la puerta porque `tools/verify.ps1` lanza todas las escenas con `--headless`
(`verify.ps1:1465`), y eso impedía cerrar un verde completo (ítem 615).

## Qué necesita la familia para medir

La medición de píxeles vive dentro de `if (DisplayServer.GetName != "headless")`
(`SelfTest.Hud.cs:3465`): mide la banda, agrega un `WorldRenderer` propio,
espera tres `ProcessFrame` y lee `GetTexture.GetImage` (3483). Sin
framebuffer no entra y publica `nave_px=no_medido`, `tapada=no_medido`,
`ok=no_medido` y el cierre `HUDTEST NO_MEDIDO` (3505-3514, 3683). Con ventana
publica los tres valores medidos y cierra `HUDTEST OK`. `mapa_banda` y
`franja_centro` son solo geometría de fuente: no dependen de la ventana.

## Corridas con ventana (idénticas)

Comando del 645 (dos veces, separadas): `Godot_v4.7.2-stable_mono_win64_console.exe
--path <repo>-worktrees\ors-hud-ventana\game --quit-after 200000 -- --hud-test`
(sin `--headless`), `APPDATA` redirigido a un scratch. Aquella corrida publicaba
`nave_px=94`.

La medición de hoy (ítem 650), con el mismo comando sobre
`<repo>-worktrees\ors-nave-px\game` y `APPDATA` redirigido a
`%TEMP%\opencode\ors-nave-px-650`, en dos corridas separadas:

`text
HUDTEST franja_pixeles imagen=1280x720 caja=41 nave_px=32 banda=10,6 622x445 centro=640,360 tapada=False ok=True
HUDTEST mapa_banda cruce=378x137 marca=0x0 chico=360x161 disco=425 texto=802 banda=800x283 tinta=0,00/0,20 aire=8/8 tope=12 ok=True
HUDTEST OK
`

El 650 midió que los 94 eran texto del menú de arranque leído de un cuadro
congelado, y la familia pasó a capturar en un `SubViewport` propio: el valor de
hoy es `nave_px=32`, también a 1920x1080. El detalle está en
`analisis/650-NAVE-PX.md` y lo que cambia se resume al final de este archivo.

`text
Godot Engine v4.7.2.stable.mono.official.ed1daf0bf - https://godotengine.org
OpenGL API 3.3.0 - Build 31.0.101.5186 - Compatibility - Using Device: Intel - Intel(R) Iris(R) Xe Graphics
`

`termino=True codigo=0` en las dos; `stderr` con 0 líneas; `Get-Process
Godot*` vacío antes y después de cada corrida.

## Corrida sin ventana (la premisa de la deuda)

Mismo binario con `--headless`:

`text
HUDTEST franja_pixeles imagen=sin_ventana caja=41 nave_px=no_medido banda=0,0 0x0 centro=640,360 tapada=no_medido ok=no_medido
HUDTEST mapa_banda cruce=378x137 marca=0x0 chico=360x161 disco=425 texto=802 banda=800x283 tinta=0,00/0,20 aire=8/8 tope=12 ok=True
HUDTEST NO_MEDIDO
`

Código de salida 0 y `stderr` vacío: el 0 no distingue medido de no medido; lo
distingue el texto, que es lo que la puerta mira (`verify.ps1:211`, `1057-1066`).

## Contraste de los números

- `nave_px=32` sobre una caja de 41×41 = 1681 px (1,9 %), igual en las dos
  corridas y también a 1920x1080, porque la captura es el lienzo del juego. El
  renderizador dibuja en `center = size * 0.5` (`WorldRenderer.cs:222`), así que
  el centro medido es el punto de la nave. A la altura de ese vuelo (arranca a
  1000 m y solo avanza 2 s: `SelfTest.Hud.cs:1203-1216`,
  `ArtificialGravity.SpinUpSeconds = 2.0`) la escala es ~0,33 px/unidad
  (`WorldRenderer.cs:227`) y la cápsula 2×2 mide 0,65 px, por debajo de
  `MinPartSidePixels = 1.0` (`:135,528`): la nave se pinta como punto de radio 3
  (`:138,552`), un disco de π·3² ≈ 28 px que rasteriza en 32. El marcador de
  centro de masa es un disco de radio 2 con el mismo color, dibujado antes
  (`:544`), así que no suma. La regla que la familia declara es
  `shipPixels > 0`, y se cumple. El 645 midió 94 porque la captura del viewport
  raíz devolvía un cuadro congelado con el menú de arranque; el 650 lo corrigió
  capturando en un `SubViewport` propio (`analisis/650-NAVE-PX.md`).
- `tapada=False` es coherente: borde derecho de la banda 10+622 = 632 px contra
  el halo en 640−4 = 636 (`SelfTest.Hud.cs:3407,3433`). El centro queda libre, y
  la banda se resta del conteo: sus 12 columnas sobre la caja no aportan píxeles
  (`blancos_en_banda=0`) porque el panel es opaco.
- `mapa_banda` es coherente con sus propias reglas: `aire=8/8` cumple
  `0 ≤ 8` y `8 ≤ tope=12` (`:3366-3367`), `tinta=0,00 ≤ 0,20` (`:3355`), y
  `cruce=378x137 ≠ 0` es lo que obliga a mirar la tinta. `banda=800` con
  `texto=802` y 8 px de aire por lado dan 784 px de texto, con el mismo margen
  izquierdo 10 que la franja de vuelo; `disco=425` es el borde del disco blanco y
  `marca=0x0` dice que el marcador de la nave no cae dentro de la banda. El
  literal es idéntico en ventana y en `--headless`: es geometría, no ventana.

## Archivos del jugador

La escena los toca. Lee `ajustes.json` (`GameFlow.cs:169`) y `teclas.json`, y
**escribe** `ajustes.json` más `ajustes.json.bak`: la comprobación de la tecla de
silencio llama `Main.ApplyMuteKey` (`Main.cs:3406`) → `GameFlow.ToggleMute` →
`SaveSettings` (`GameFlow.cs:179-184`), dos veces. Observado: la corrida creó
`ajustes.json` (260 B) y `ajustes.json.bak` (259 B) en el `APPDATA` del scratch.
Por eso las tres corridas usaron `APPDATA` redirigido a
`%LOCALAPPDATA%\Temp\opencode\ors-hud-ventana-615`; el
`%APPDATA%\Godot\app_userdata\Orbital Rocket Simulator` real no se resolvió. El
650 repitió la redirección con `%TEMP%\opencode\ors-nave-px-650`.
Nótese que la puerta actual ya hace esa escritura en cada corrida `--headless`.

## Veredicto

**MEDIDO.** Con ventana las dos corridas dan `nave_px=32`, `tapada=False`,
`mapa_banda ok=True` y `HUDTEST OK`, de forma estable, sin `ERROR:` ni fugas en
`stderr` y sin dejar procesos. El valor es positivo y es el punto de la nave: 32
px es el disco de radio 3 que pinta el renderizador (`analisis/650-NAVE-PX.md`).

## Qué cambia en la puerta (recomendación, no implementado)

`verify.ps1` no se tocó. Si se quiere un verde completo, la puerta puede correr
**solo** `--hud-test` con ventana y el resto como está: una corrida con ventana,
serializada (una escena por vez, contrato de handoff), con `APPDATA` propio para
no escribir los archivos del jugador y con su propio tope de tiempo; su veredicto
seguiría saliendo del texto (`HUDTEST OK` / `NO_MEDIDO`). Mientras la puerta
siga en `--headless`, el `[no-medido]` es correcto y no es un defecto de la
escena.

## Qué cambia con el ítem 650

La captura se hace ahora sobre un `SubViewport` propio con solo el renderizador
de la nave (`SelfTest.Hud.cs:3487-3494`), no sobre el viewport raíz: esa lectura
devuelve el primer cuadro pintado y no se actualiza -se probó con un color de
fondo magenta, con veinte cuadros de espera y con `RenderingServer.ForceDraw`-,
así que contaba el texto del menú de arranque. El conteo resta además el
rectángulo de la banda, que es opaca: si llegara al centro, el número daría 0 y
`tapada=True` (mutación medida: `nave_px=0... tapada=True ok=False`,
`HUDTEST FALLIDO`, código 1). El criterio `nave_px > 0` y el tamaño `caja=41` no
cambiaron. Detalle y mediciones en `analisis/650-NAVE-PX.md`.

## Key Learnings

- La familia de píxeles solo existe con framebuffer: el mismo binario da
  `nave_px=32 tapada=False... HUDTEST OK` con ventana y
  `nave_px=no_medido... HUDTEST NO_MEDIDO` con `--headless`, ambos con código 0.
- `--hud-test` escribe `ajustes.json` del jugador (toggle de silencio), también
  en `--headless`; para medirlo sin tocar sus datos hay que redirigir `APPDATA`.
- `nave_px` es el punto de la nave: a la altura del vuelo la nave es un disco de
  radio 3 (32 px medidos). El `94` del 645 era texto del menú de arranque leído
  de un cuadro congelado, no un área de la nave (ítem 650).
