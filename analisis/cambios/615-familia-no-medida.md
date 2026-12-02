# Fragmentos de documento — ítem 615 (la familia de píxeles no mide en headless)

> **Cifra corregida por el ítem 650 (02/12/2026).** La cifra `nave_px` de este fragmento salió de la captura del viewport raíz, que devuelve un cuadro congelado con el menú de arranque: no era la nave. La familia captura ahora en un `SubViewport` propio y publica `nave_px=32` a 1280x720 (y a 1920x1080). Lo medido hoy está en `analisis/650-NAVE-PX.md`.

`PRUEBAS.md` y `ESTADO.md` quedan invalidados por esta unidad: `--hud-test`
estrena un tercer cierre (`HUDTEST NO_MEDIDO`), la familia `franja_pixeles`
publica `no_medido` cuando no hay framebuffer y la puerta deja de contar esa
corrida como verde completo. Los fragmentos van para la pasada única del padre;
no se editaron los documentos.

## 1. El cierre tiene tres estados, no dos

`text
archivo: PRUEBAS.md
donde: fila de `--hud-test` en la tabla de banderas (línea 376)
antes:... `franja_centro`, `franja_pixeles`, `aviso`, `nombres`, y el cierre `HUDTEST OK`/`HUDTEST FALLIDO`.
despues:... `franja_centro`, `franja_pixeles`, `aviso`, `nombres`, y el cierre `HUDTEST OK`/`HUDTEST NO_MEDIDO`/`HUDTEST FALLIDO`.
comando: Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'HUDTEST NO_MEDIDO'
`

`text
archivo: PRUEBAS.md
donde: línea 565, párrafo «Qué emite `--hud-test`»
antes: más la línea final `HUDTEST OK`/`HUDTEST FALLIDO` y una línea de fallo global,
despues: más la línea final `HUDTEST OK`/`HUDTEST NO_MEDIDO`/`HUDTEST FALLIDO` y una línea de fallo global,
comando: Godot --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: líneas 578-579, párrafo «Qué emite `--hud-test`»
antes: `franja_centro` en vez de dos—, y con el cierre `HUDTEST OK` la corrida imprime 59
líneas con prefijo `HUDTEST `. La tabla de abajo suma las 58 del archivo.
despues: `franja_centro` en vez de dos—, y con el cierre la corrida imprime 59 líneas con
prefijo `HUDTEST `. El cierre es `HUDTEST OK` cuando todo lo que la escena imprime se midió,
`HUDTEST NO_MEDIDO` cuando la corrida no tuvo framebuffer y `franja_pixeles` no pudo contar
píxeles (ítem 615), y `HUDTEST FALLIDO` cuando alguna regla falló. La tabla de abajo suma las
58 del archivo.
comando: Godot --headless --path game -- --hud-test; Godot --path game -- --hud-test
`

## 2. La familia `franja_pixeles` declara tres estados

`text
archivo: PRUEBAS.md
donde: fila `franja_pixeles` de la tabla de familias (línea 598)
antes: | `franja_pixeles` | 1 | `imagen=<n>x<n> caja=<n> nave_px=<n> banda=<n>,<n> <n>x<n> centro=<n>,<n> tapada=<bool>`, con `sin_ventana` en `imagen`, `banda=0,0 0x0` y `tapada=False` cuando la corrida no tiene framebuffer (`--headless`) |
despues: | `franja_pixeles` | 1 | `imagen=<n>x<n> caja=<n> nave_px=<n>\|no_medido banda=<n>,<n> <n>x<n> centro=<n>,<n> tapada=<bool>\|no_medido ok=<bool>\|no_medido`, con `sin_ventana` en `imagen` y `nave_px=no_medido tapada=no_medido ok=no_medido` cuando la corrida no tiene framebuffer (`--headless`) o la captura no se pudo leer (`sin_imagen`); con ventana mide y publica `imagen=1920x1080 caja=41 nave_px=97 banda=10,6 622x445 centro=640,360 tapada=False ok=True` |
comando: Godot --path game -- --hud-test (sin --headless para la familia de píxeles)
`

## 3. La viñeta del 612 que describía el salto

`text
archivo: PRUEBAS.md
donde: final de la viñeta «Píxeles de nave en el centro» (línea 554)
antes: En `--headless` la línea publica `imagen=sin_ventana` y no cuenta: no hay framebuffer que leer.
despues: En `--headless` la línea publica `imagen=sin_ventana caja=41 nave_px=no_medido banda=0,0 0x0 centro=640,360 tapada=no_medido ok=no_medido` y la escena cierra `HUDTEST NO_MEDIDO`: no hay framebuffer que leer, así que la regla no se ejerce y no se cuenta como verde (ítem 615).
comando: Godot --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: viñeta nueva después de «Píxeles de nave en el centro» (línea 554)
antes: falta la viñeta
despues:
- Familia que se salta a sí misma: la medición de píxeles vive dentro de `if (DisplayServer.GetName != "headless")` y el veredicto era `headless || shipPixels > 0`, así que en `--headless` -la forma en que `verify.ps1` corre las 28 escenas- publicaba `nave_px=0... tapada=False` sin contar un píxel y la puerta la sumaba como verde (ítem 615). Una regla que no se puede medir se registra como `NO_MEDIDO`: la familia publica `nave_px=no_medido tapada=no_medido ok=no_medido`, la escena cierra `HUDTEST NO_MEDIDO` y `verify.ps1` la informa `no_medido` en la tabla y en el cierre, sin contarla como verde. La geometría (`franja_centro`) sí mide sin ventana y sigue decidiendo; el criterio de píxeles, medido, sigue siendo obligatorio.
comando: Godot --headless --path game -- --hud-test; pwsh -File tools/verify.ps1
`

## 4. El cierre de la puerta con una escena no medida

`text
archivo: ESTADO.md
donde: viñeta de la línea 126
antes: esta página fue completa el 1/12/2026: `pwsh -File tools/verify.ps1` cerró en «verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena».
despues: esta página fue completa el 1/12/2026: `pwsh -File tools/verify.ps1` cerró en verde con 27 verificaciones de escena en verde y una NO MEDIDA, `--hud-test`: desde el ítem 615 la escena informa `HUDTEST NO_MEDIDO` en `--headless` porque `franja_pixeles` no tiene framebuffer, y la puerta lo nombra en vez de contar 28 verdes; el código de salida sigue siendo 0.
comando: pwsh -File tools/verify.ps1
`

## 5. Recuentos que NO cambian

- `Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'` sigue
  devolviendo 59: el cierre es una sola línea con tres ramas, no una línea nueva.
- Las 58 líneas de familia y las 35 familias tampoco cambian: `franja_pixeles`
  sigue siendo una línea y `franja_centro` dos.
- `pwsh -File tools/verify.ps1 -ListarEscenas` sigue listando 28 escenas, y
  `README.md` («28 verificaciones sin ventana») sigue coincidiendo.
