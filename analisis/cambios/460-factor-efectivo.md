# Unidad 460 — el vuelo publica el factor efectivo del paracaídas

El producto «factor del cuerpo × multiplicador del paracaídas» tenía tres copias
(`Hud.Marks.cs:258-259`, `FlightSimulator.cs:552` y `SelfTest.Hud.cs:3307`) y la
prueba comparaba el HUD contra su propia copia. Ahora hay un solo dueño
(`FlightSimulator.EffectiveParachuteMultiplier`, `:279-280`), el paso de arrastre
lo usa (`:552`) y el HUD y la escena lo leen.

Fragmentos para aplicar en una sola pasada al cerrar la tanda. **El primero y el
segundo toman como `antes` el texto que agrega `analisis/cambios/446-hud-paracaidas.md`**:
si el 446 no entra, no hay fila ni viñeta que reemplazar y estos dos fragmentos se
descartan juntos con él.

`text
archivo: PRUEBAS.md
donde: «Qué emite `--hud-test`», tabla de familias, fila `dificultad_paracaidas` (la agrega el 446)
antes: | `dificultad_paracaidas` | 1 | `escena=x<n> hud=<n>/<n> vuelo=<n>/<n> linea="<texto>" ok=<bool>` |
despues: | `dificultad_paracaidas` | 1 | `escena=x<n> factor=<n>/<n> hud=<n>/<n> vuelo=<n>/<n> linea="<texto>" ok=<bool>` |
comando: Godot --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: «Qué vigila `--hud-test`», viñeta «Línea de descenso contra la dificultad» (la agrega el 446)
antes: - Línea de descenso contra la dificultad: el multiplicador de paracaídas que el vuelo aplica también tiene que llegar al HUD. Con la dificultad de la escena fijada en Difícil (preset x0,85, que el Normal x1 esconde) se mide el mismo descenso con el multiplicador derivado de los ajustes y con 1, y la terminal que imprime el HUD tiene que ser la que el vuelo usa en cada caso: se lee la celda `terminal` del texto medido y se contrasta contra `DragModel.TerminalVelocity` con el factor del cuerpo por el del ajuste, no contra una copia del formateo. Las dos cifras tienen que diferir, que es lo que delata un HUD que sólo mirara el cuerpo. El caso con multiplicador 1 reproduce la cifra de antes (`terminal 38 m/s`), así que el cambio no altera lo que se ve en Normal.
despues: - Línea de descenso contra la dificultad: el factor de paracaídas que el vuelo aplica también tiene que llegar al HUD. Ese producto —factor del cuerpo por el del ajuste— es una propiedad del vuelo (`FlightSimulator.EffectiveParachuteMultiplier`), el paso de arrastre la usa y la escena la lee en vez de rearmarla. Con la dificultad de la escena en Difícil (preset x0,85, que el Normal x1 esconde) se mide el mismo descenso con el multiplicador derivado de los ajustes y con 1, y la terminal que imprime el HUD tiene que ser la que el vuelo usa en cada caso: se lee la celda `terminal` del texto medido y se contrasta contra `DragModel.TerminalVelocity` con el factor que publica el vuelo. Con la Tierra, que declara el factor de fábrica 1,0, las dos cifras publicadas tienen que ser exactamente 0,85 y 1,0 (`factor=<n>/<n>`); la mitad del cuerpo del producto la mide `DifficultyParachuteTests` sobre el descenso real en Marte (1,8), que es donde el cuerpo deja de valer 1. Las dos cifras del HUD tienen que diferir, que es lo que delata un HUD que sólo mirara el cuerpo. El caso con multiplicador 1 reproduce la cifra de antes (`terminal 38 m/s`), así que el cambio no altera lo que se ve en Normal.
comando: Godot --headless --path game -- --hud-test
`

## Mediciones de esta unidad

- Antes, con la fórmula del vuelo mutada (el paso de arrastre dejaba de aplicar la
  dificultad, `FlightSimulator.cs:552` sin `* ParachuteMultiplier`):
  `HUDTEST dificultad_paracaidas escena=x0,85 hud=41/38 vuelo=40,6/37,6 linea="Descenso: 21 m/s   terminal 41 m/s   frenando" ok=True` y `HUDTEST OK`.
  La escena no delataba nada: las dos copias seguían de acuerdo.
- Después, con la misma mutación en la propiedad publicada:
  `HUDTEST dificultad_paracaidas escena=x0,85 factor=1,00/1,00 hud=38/38 vuelo=37,6/37,6 linea="Descenso: 21 m/s   terminal 38 m/s   frenando" ok=False` y `HUDTEST FALLIDO`, salida 1.
- Sin mutación, las cifras no se mueven: `hud=41/38 vuelo=40,6/37,6`, las mismas
  que midió el 446, con el token nuevo `factor=0,85/1,00`.
