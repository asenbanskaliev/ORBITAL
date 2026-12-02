# 650 — `nave_px` no medía la nave

## Qué pedía la deuda

El `645` midió `nave_px=94` con ventana y lo atribuyó a que la banda del HUD,
un `CanvasLayer`, pisa las últimas columnas de la caja de conteo. El nombre
dice «píxeles de la nave» y el número incluía otra cosa.

## Medición antes (ventana de la puerta, 1280x720)

El ensamblado se compiló con `dotnet build Ors.slnx` sobre esta unidad
(`Ors.Game.dll` de `game/.godot/mono/temp/bin/Debug`, 02:34:54Z), `Get-Process
Godot*` vacío antes y después, `APPDATA` redirigido a
`%TEMP%\opencode\ors-nave-px-650`.

`text
HUDTEST franja_pixeles imagen=1280x720 caja=41 nave_px=94 banda=10,6 622x445 centro=640,360 tapada=False ok=True
HUDTEST franja_centro halo=4 ok=True
HUDTEST OK
`

`termino=True codigo=0`, `stderr` con 0 líneas.

## Dónde entraba lo que se contaba

La caja es de 41x41 centrada en el lienzo (`SelfTest.Hud.cs:3470`, `caja=41` con
`ShipBox = 20`): columnas 620..660 y filas 340..380. La banda medida mide
`10,6 622x445` (`:3479`), así que su borde derecho cae en 632 y **doce** de las
cuarenta y una columnas de la caja quedan debajo del panel: 492 px candidatos.
El `CountShipPixels` original contaba todo lo que pasaba el umbral del blanco
(`:5010`, `pixel.R >= 0.75 && G >= 0.75 && B >= 0.75`).

Lo que había ahí no era ni la nave ni la banda. Volcado de la caja con la
marca `#` por píxel claro (la banda, `.`):

`text
HUDTEST nave_map caja_x=620..660 caja_y=340..380 blancos_en_banda=0 blancos_fuera=94 min=632,353 max=660,366............   ##      #   ##      #   ##............ ##  ##    #  ##       #### #............      ##   ###         ##............      ##   ##          ##............  ######   ##          ##............ #    ##   ##          ##............##    ##   ##          ##............##    ##   ##          ##............ #   ###   ##          #### #............  ##   #   ##          ##  ##............                       ##
`

- `blancos_en_banda=0`: la banda no aportó **ni un** píxel claro. Es opaca y su
  texto está recortado antes de su borde; lo único que hacía era *restar* área.
- Los 94 están todos a la derecha del borde de la banda (`min=632`) y son
  glifos: la captura guardada con `SavePng` muestra el **menú principal**
  completo -título, «Partida rápida», «Cargar partida», «Carrera», «Ajustes»,
  «Naves de ejemplo»- con la banda del HUD encima.

La causa: la captura no era del cuadro vivo. `hud.GetViewport.GetTexture`
sobre el viewport raíz devuelve **el primer cuadro pintado y no se actualiza**:

| prueba | resultado |
| --- | --- |
| `RenderingServer.SetDefaultClearColor(Colors.Magenta)` en cada espera | la imagen no cambia; la esquina sigue en `(0.039, 0.059, 0.098)` |
| 20 `ProcessFrame` de espera y comparación muestreada cada 7 px | `difiere_muestras=0` |
| `RenderingServer.ForceDraw` antes de leer | sin efecto |
| píxel del centro `(640,360)` | `(0.102, 0.110, 0.125)`, fondo del botón del menú, no la nave |

El árbol en ese instante tiene sólo `Menu` con el `Hud` y el `WorldRenderer`
del test: el menú leído no está en la escena viva, es el cuadro congelado del
arranque. Por eso ocultar los hijos de la escena no cambió nada (94 → 94) y
excluir la banda tampoco (94 → 94): el contaminante nunca fue la banda.

## El cambio

La captura se hace sobre un `SubViewport` propio, del tamaño del lienzo, con
sólo el `WorldRenderer` del test dentro (`SelfTest.Hud.cs:3487-3494`). Esa
lectura sí es viva: cielo arriba `(0.047, 0.094, 0.196)`, suelo abajo
`(0.129, 0.122, 0.110)` y la nave en el centro `(0.902, 0.922, 0.949)`.

Se descartó recortar la caja o contar sólo donde la banda no llega porque el
origen del error no era la banda: con el cuadro congelado, cualquier recorte
seguía contando texto del menú. La banda, en cambio, se **resta** del conteo
(`:4986-4989` y `:5004`): es opaca y lo que cae debajo no se ve, así que si
llegara al centro la nave quedaría fuera y el número daría 0.

## Medición después (dos corridas idénticas)

`text
HUDTEST franja_pixeles imagen=1280x720 caja=41 nave_px=32 banda=10,6 622x445 centro=640,360 tapada=False ok=True
HUDTEST franja_centro halo=4 ok=True
HUDTEST OK
`

`text
HUDTEST franja_pixeles imagen=1280x720 caja=41 nave_px=32 banda=10,6 622x445 centro=640,360 tapada=False ok=True
HUDTEST franja_centro halo=4 ok=True
HUDTEST OK
`

Las dos con `termino=True codigo=0`, `stderr` 0 líneas y ningún `Godot*` vivo
entre una y otra.

## El criterio sigue mordiendo

- `nave_px=32 > 0`, y el número tiene sentido con lo que dibuja el renderizador:
  a esa altura la cápsula mide menos de un píxel y lo que se pinta es el punto
  de la nave, `VesselDotPixels = 3.0` (`WorldRenderer.cs:138`) → área π·3² ≈ 28
  px, rasterizada en 32. El marcador de centro de masa es un disco de radio 2
  (`:544`) dibujado **antes** del punto y con el mismo color (`:552`), así que
  no suma. El tope que citaba el `645` para los «discos» era ~41 px.
- Mutación (banda cubriendo la caja entera, `new Rect2(0, 0, 1280, 720)`):

  `text
  HUDTEST franja_pixeles imagen=1280x720 caja=41 nave_px=0 banda=10,6 622x445 centro=640,360 tapada=True ok=False
  HUDTEST franja_centro halo=4 ok=False
  HUDTEST FALLIDO
  `

  `codigo=1`. La regla `nave_px > 0` se queda como estaba: no se tocó el umbral.

## El número ya no depende de la ventana

`--resolution 1920x1080`:

`text
HUDTEST franja_pixeles imagen=1280x720 caja=41 nave_px=32 banda=10,6 622x445 centro=640,360 tapada=False ok=True
HUDTEST OK
`

La captura es el lienzo del juego (1280x720), no la ventana: `32` en las dos
resoluciones. El `97` que citaba `C18QUATER-VALIDACION.md` era el mismo cuadro
congelado, con el menú distribuido para 1920x1080.

## Key Learnings

- `nave_px=94` eran glifos del menú de arranque: la lectura del viewport raíz
  devuelve el primer cuadro pintado y no se actualiza (ni con magenta, ni con
  20 cuadros, ni con `ForceDraw`); un `SubViewport` propio sí es vivo.
- La banda de telemetría no aportaba ni un píxel claro a la caja
  (`blancos_en_banda=0`): era opaca y sólo restaba área. La atribución del 645
  era plausible y falsa.
- Con el conteo corregido el número es 32 (punto de radio 3) y ya no cambia con
  el tamaño de la ventana, porque se mide sobre el lienzo y no sobre la ventana.
