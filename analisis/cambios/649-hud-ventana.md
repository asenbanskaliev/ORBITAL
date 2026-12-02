# Fragmentos de documento — ítem 649 (`--hud-test` con ventana en la puerta)

> **Cifra corregida por el ítem 650 (02/12/2026).** La cifra `nave_px` de este fragmento salió de la captura del viewport raíz, que devuelve un cuadro congelado con el menú de arranque: no era la nave. La familia captura ahora en un `SubViewport` propio y publica `nave_px=32` a 1280x720 (y a 1920x1080). Lo medido hoy está en `analisis/650-NAVE-PX.md`.

`tools/verify.ps1` corre **solo** `--hud-test` con ventana: serializada (espera a
que no quede ningún `Godot*` vivo y comprueba que no quede ninguno después),
con `APPDATA` propio en un scratch y con la huella de los archivos del jugador
comparada antes/después de esa corrida. Las otras 27 escenas siguen en
`--headless`. El veredicto sigue saliendo del texto (`HUDTEST OK` contra
`HUDTEST NO_MEDIDO`), porque el código de salida es 0 en los dos casos.

Las cifras de la puerta no cambian: siguen siendo **28** escenas y el número del
README no se toca por eso. Los documentos que quedan invalidados son los que
afirman que las 28 escenas corren sin ventana.

Medición de esta unidad (ventana 1280x720, dos corridas idénticas):

`text
HUDTEST franja_pixeles imagen=1280x720 caja=41 nave_px=94 banda=10,6 622x445 centro=640,360 tapada=False ok=True
HUDTEST OK
`

## 1. La sección «Verificación sin ventana» deja de ser cierta para una escena

`text
archivo: PRUEBAS.md
donde: sección «Verificación sin ventana (capa Godot)», líneas 290-292
antes: Las pruebas de `dotnet test` no tocan Godot. Para no dar por buena una capa que
nadie ejecutó, cada escena tiene un autotest que corre en modo headless y
devuelve código de salida:
despues: Las pruebas de `dotnet test` no tocan Godot. Para no dar por buena una capa que
nadie ejecutó, cada escena tiene un autotest que devuelve código de salida; 27 de
las 28 corren en modo headless y `--hud-test` corre con ventana, porque su familia
de píxeles necesita framebuffer para medir (ítem 649). La puerta la lanza sola,
serializada y con un `APPDATA` propio redirigido a un scratch: la escena escribe
`ajustes.json` del jugador y los archivos reales se hashean antes y después de esa
corrida, y una diferencia es rojo.
comando: pwsh -File tools/verify.ps1
`

## 2. El comando de `--hud-test` ya no es el mismo que el de las otras escenas

`text
archivo: PRUEBAS.md
donde: bloque de comandos, líneas 337-338
antes:
# HUD: franja de controles y telemetria entran en el viewport, y redaccion
Godot... --headless --path game -- --hud-test
despues:
# HUD: franja de controles y telemetria entran en el viewport, y redaccion
Godot... --path game --quit-after 200000 -- --hud-test     # sin --headless: mide píxeles
comando: pwsh -File tools/verify.ps1
`

## 3. `nave_px` depende del tamaño de la ventana

El fragmento del 615 propone `nave_px=97` en la fila de `franja_pixeles`, medido
con una ventana de 1920x1080. La puerta abre una ventana de 1280x720 y mide
`nave_px=94`; el literal no puede ir sin su tamaño. Se aplica **después** de
`615-familia-no-medida.md`.

`text
archivo: PRUEBAS.md
donde: fila `franja_pixeles` de la tabla de familias (línea 598), después del fragmento del 615
antes:... con ventana mide y publica `imagen=1920x1080 caja=41 nave_px=97 banda=10,6 622x445 centro=640,360 tapada=False ok=True` |
despues:... con ventana mide y publica `imagen=<n>x<n> caja=41 nave_px=<n> banda=10,6 622x445 centro=640,360 tapada=False ok=True`, y el número depende del tamaño de la ventana: `97` con 1920x1080 y `94` con la de 1280x720 que abre `tools/verify.ps1` (ítem 649) |
comando: pwsh -File tools/verify.ps1
`

## 4. El render ya no queda fuera de los autotests

`text
archivo: PRUEBAS.md
donde: sección «Lo que no se prueba con `dotnet test`», líneas 679-683
antes: La capa Godot (render, input, audio) requiere pruebas de escena o verificación
manual guiada. El proyecto de presentación ya existe (`game/`) y sus autotests
cubren el flujo sin ventana —la lista viva la imprime `pwsh tools/verify.ps1
-ListarEscenas`, una por línea—, pero no el render; el ratón lo cubre `--click-test`; `GdUnit4`
sigue sin incorporarse.
despues: La capa Godot (render, input, audio) requiere pruebas de escena o verificación
manual guiada. El proyecto de presentación ya existe (`game/`) y sus autotests
cubren el flujo —la lista viva la imprime `pwsh tools/verify.ps1 -ListarEscenas`, una
por línea—; 27 escenas corren sin ventana y `--hud-test` con ventana, la única que
mira el render: cuenta los píxeles de la nave sobre una captura del viewport (ítem
649). El ratón lo cubre `--click-test`; `GdUnit4` sigue sin incorporarse.
comando: pwsh -File tools/verify.ps1; Godot... --path game -- --hud-test
`

## 5. `ESTADO.md`: se retira el fragmento del 615 y se corrige la última viñeta

El fragmento 4 de `615-familia-no-medida.md` (`ESTADO.md`, viñeta de la línea 126)
deja de aplicar: proponía cambiar «28 verificaciones de escena» por «27 en verde y
una NO MEDIDA». Con el ítem 649 la puerta vuelve a cerrar en «verificacion
COMPLETA en verde: build, suite y 28 verificaciones de escena», así que **el texto
de la línea 126 se queda como está** y el fragmento del 615 se descarta.

`text
archivo: ESTADO.md
donde: viñeta de la línea 126
antes: esta página fue completa el 1/12/2026: `pwsh -File tools/verify.ps1` cerró en
«verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena».
despues: esta página fue completa el 2/12/2026: `pwsh -File tools/verify.ps1` cerró en
«verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena»; una de
las 28, `--hud-test`, se corre con ventana porque su familia de píxeles no mide sin
framebuffer (ítems 615 y 649).
comando: pwsh -File tools/verify.ps1
`

`text
archivo: ESTADO.md
donde: viñeta de la línea 129-130
antes: 28); el render con ventana, no.
despues: 28); el render solo lo mira `--hud-test`, que la puerta corre con ventana.
comando: pwsh -File tools/verify.ps1
`

## 6. `README.md`: las cifras y la comprobación que las cruza

`verify.ps1` cruza `(\d+)\s+verificaciones sin ventana` del README contra la
cantidad de escenas de su lista (28). El texto de abajo y ese patrón tienen que
cambiar **en la misma pasada**: si se cambia solo el README, el cruce no falla,
se salta en silencio.

`text
archivo: README.md
donde: lista de cifras, línea 134
antes: - 28 verificaciones sin ventana, una de ellas el presupuesto de rendimiento.
despues: - 28 verificaciones de escena, una de ellas el presupuesto de rendimiento: 27 sin ventana y `--hud-test`, que la puerta corre con ventana para medir los píxeles de la nave.
comando: pwsh -File tools/verify.ps1 -ListarEscenas  (28 banderas)
`

`text
archivo: tools/verify.ps1
donde: cruce del README con la lista de escenas (bloque «El README no lo regenera cerrar.ps1»)
antes: [regex]::Match($textoReadme, '(\d+)\s+verificaciones sin ventana')
despues: [regex]::Match($textoReadme, '(\d+)\s+verificaciones de escena')
comando: pwsh -File tools/verify.ps1
`

## Recuentos que NO cambian

- `pwsh -File tools/verify.ps1 -ListarEscenas` sigue listando **28** banderas: la
  escena se corre, no se agrega ni se quita.
- Las 58 líneas de familia y el cierre de `--hud-test` tampoco: la corrida con
  ventana imprime la misma familia con los valores medidos.
- `PRUEBAS.md:693` («29 únicas, 28 las corre la verificación») sigue igual.
- `analisis/615-HUD-VENTANA.md` queda como medición del 615: el ítem 649 no la
  invalida, la usa. Su sección final («Qué cambia en la puerta (recomendación, no
  implementado)») es la que este ítem implementa.
