# 516 — el mapa orbital escribe los nombres

Item 516, fila P4 de
`game/Scripts` devolvia 0. El mapa dibujaba orbitas y no decia que cuerpo era
cual ni como se llamaba la nave. Esta unidad le pone texto al mapa orbital.

## Que se agrego

En `game/Scripts/WorldRenderer.cs`, seccion «Mapa orbital»:

- `MapLabel` (`:758`), `MapLabels` (`:764`) y `BuildMapLabels` (`:778`): la
  lista que el dibujo recorre y que la escena mide sin abrir ventana, igual que
  `SampleSurface` con la superficie.
- `DrawMapLabels` (`:886`), llamada al final de `DrawMap` (`:992`), para que los
  nombres queden encima de orbitas y discos.
- `MapScale` (`:918`): la cuenta de escala que estaba dentro de `DrawMap`,
  extraida para que el dibujo y las etiquetas usen los mismos numeros.

Tres etiquetas: el `DisplayName` del cuerpo central, el del destino elegido y
el `Vessel.Name` de la nave activa. No hay tabla nueva de nombres ni de
traduccion: los nombres de cuerpo son datos y el de la nave es el de la nave.

### La fuente

`WorldRenderer` es un `Node2D` y no tenia fuente: el HUD escribe con `Label` y
`AddThemeFontSizeOverride`, y ninguna clase de `game/Scripts` pide un `Font`.
La forma minima de obtener la misma fuente sin duplicar una tabla es
`ThemeDB.FallbackFont` (`:848`), que es la fuente por defecto del tema que
resuelve cualquier `Label`: `game/project.godot` no trae `gui/theme/custom`, asi
que no hay tema propio que copiar. El tamano (13) y los colores del texto y del
contorno son los que ya usa `Hud.CreateLabel` (`Hud.cs:126`, `:405-407`).

## El encaje

El ancla de cada etiqueta es el borde izquierdo y el centro vertical del texto.
El rectangulo se corre hacia adentro del viewport recibido, asi que un nombre
nunca se sale de la pantalla aunque su marca quede fuera del encuadre.

No se agrego ancho a `measuredWidths` de `--hud-test`: esas etiquetas viven en
el viewport del mundo, no en la columna del HUD, y meterlas en la cuota del
78 % habria medido el mapa contra una politica que no le corresponde. La linea
`HUDTEST ancho peor` queda igual: `915/1280`, antes y despues.

## La medicion

`--hud-test` gana la familia `mapa`. Arma un `WorldRenderer` real en modo mapa
—cuerpo central, destino y nave activa—, le pide las etiquetas con el viewport
del jugador y comprueba el recuento, los tres nombres y que ningun rectangulo se
salga, con `SelfTest.InsideScreen`, la misma comparacion que el resto del HUD.
Un segundo caso elige un destino cuyo ancla cae fuera del encuadre: ahi el
movimiento hacia adentro es lo unico que mantiene el texto en pantalla.

Rojo antes de implementar (`BuildMapLabels` devolvia la lista vacia):

`text
HUDTEST mapa etiquetas=0/3 fuera=0 cuerpo=False destino=False nave=False nombres="" ok=False
HUDTEST ancho peor=915/1280 tope=999 cuota=0,78 margen=84 libre=281 ok=True
HUDTEST FALLIDO
exit=1
`

Verde:

`text
HUDTEST mapa etiquetas=3/3 fuera=0 cuerpo=True destino=True nave=True nombres="Tierra | Luna | Nave mapa" borde=3 fuera_borde=0 borde_nombrado=True ok=True
HUDTEST ancho peor=915/1280 tope=999 cuota=0,78 margen=84 libre=281 ok=True
HUDTEST OK
exit=0
`

### Mutaciones

`text
WorldRenderer.cs:874  Mathf.Clamp(...) -> el ancla cruda (sin correr hacia adentro)
  HUDTEST mapa etiquetas=3/3 fuera=1 cuerpo=True destino=True nave=True nombres="Tierra | Luna | Nave mapa" borde=3 fuera_borde=1 borde_nombrado=True ok=False
  HUDTEST FALLIDO
  exit=1

WorldRenderer.cs:816  la etiqueta de la nave activa, borrada
  HUDTEST mapa etiquetas=2/3 fuera=0 cuerpo=True destino=True nave=False nombres="Tierra | Luna" borde=2 fuera_borde=0 borde_nombrado=True ok=False
  HUDTEST FALLIDO
  exit=1
`

Con la primera mutacion el destino de la partida medida —la Luna, a 10,58e6 m
del centro de la Tierra y 4439 px fuera del encuadre— deja el nombre fuera de la
pantalla: es el caso real que el movimiento hacia adentro resuelve.

## PRESERVE

`DrawMap` cambia de cuerpo solo en las tres lineas de las etiquetas y en la
extraccion de `MapScale`, que es la misma formula (`size.Y * 0.42 / maxRadius *
Zoom` con `maxRadius = max(apoapsis o 1,4 r, 1,3 R)`). Las escenas que dibujan
el mapa y la vista del sistema siguen en verde:

`text
FLEETTEST 6 mapa naves=3/3 activa=1 tenues=2 separadas=True ok=True
FLEETTEST OK
exit=0

SYSTEMTEST OK
exit=0
`

`--fleet-test` pinta el mapa de verdad: `_Draw` corrio, `DrawMapLabels` se
ejecuto y no registro ninguna linea `ERROR:`.

## Citas que este cambio mueve

| cita vieja | cita nueva |
|---|---|
| `WorldRenderer.cs:749` (`DrawMap`) | `WorldRenderer.cs:930` |
| `WorldRenderer.cs:818-849` (`ActiveMarkerRadius` y `DrawFleetMarkers`) | `WorldRenderer.cs:996-1027` |
| `WorldRenderer.cs:903` (`DrawMapVessels`) | `WorldRenderer.cs:1081` |
| `SelfTest.Hud.cs:2930` («Tope global del ancho») y todo lo posterior | +54 lineas (`:2984`) |

## Fragmentos para `PRUEBAS.md`

`text
archivo: PRUEBAS.md
donde: tabla de banderas, fila de `--hud-test`
antes: `renglones`, `bitacora`, y el cierre `HUDTEST OK`/`HUDTEST FALLIDO`
despues: `renglones`, `bitacora`, `mapa`, y el cierre `HUDTEST OK`/`HUDTEST FALLIDO`
comando: godot --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: seccion "Qué emite `--hud-test`", primer parrafo (cifras de lineas y familias)
antes: Las 37 líneas con prefijo
  `HUDTEST ` se reparten en veinte familias, más la línea final
  `HUDTEST OK`/`HUDTEST FALLIDO`. Se comprueba con
  `Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'`,
  que devuelve 37 líneas; repetido con `-Pattern 'GD.Print\(\$"HUDTEST (\w+)'` y
  agrupando la captura por primer token, devuelve veintiuna familias:
  `acople=6, ancho=3, anclaje=1, bitacora=1, booster=1, carenado=1, dano=1, energia=1, faltan=1, ingles=1, ingles_telemetria=2, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`.
despues: Las 45 líneas con prefijo
  `HUDTEST ` se reparten en veinticinco familias, más la línea final
  `HUDTEST OK`/`HUDTEST FALLIDO`. Se comprueba con
  `Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'`,
  que devuelve 45 líneas; repetido con `-Pattern 'GD.Print\(\$"HUDTEST (\w+)'` y
  agrupando la captura por primer token, devuelve veinticinco familias:
  `acople=6, ancho=3, anclaje=1, bitacora=1, booster=1, carenado=1, dano=1, dificultad_paracaidas=1, energia=1, faltan=1, ingles=1, ingles_avisos=2, ingles_marcas=2, ingles_nucleo=2, ingles_telemetria=2, mapa=1, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`.
comando: Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'
`

`text
archivo: PRUEBAS.md
donde: tabla de familias de `--hud-test`, fila nueva despues de `bitacora`
antes: falta la fila
despues: | `mapa` | 1 | `etiquetas=<n>/3 fuera=<n> cuerpo=<bool> destino=<bool> nave=<bool> nombres="<texto>" borde=<n> fuera_borde=<n> borde_nombrado=<bool> ok=<bool>`, con los nombres separados por barras verticales y en el orden en que los escribe el mapa: cuerpo central, destino y nave activa |
comando: godot --headless --path game -- --hud-test
`

Nota para la pasada de documentos: las cifras de `antes` de los dos primeros
fragmentos ya estaban vencidas antes de esta unidad. Medido con los comandos de
arriba sobre el codigo previo a este cambio: **44** lineas `HUDTEST` y **24**
familias (`dificultad_paracaidas`, `ingles_avisos`, `ingles_marcas` e
`ingles_nucleo` tampoco figuraban). Esta unidad solo suma `mapa=1`.
