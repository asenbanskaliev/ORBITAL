# Fragmentos de documento — ítem 612 (la franja del HUD tapa la nave)

> **Cifra corregida por el ítem 650 (02/12/2026).** La cifra `nave_px` de este fragmento salió de la captura del viewport raíz, que devuelve un cuadro congelado con el menú de arranque: no era la nave. La familia captura ahora en un `SubViewport` propio y publica `nave_px=32` a 1280x720 (y a 1920x1080). Lo medido hoy está en `analisis/650-NAVE-PX.md`.

> **Aplicado por el ítem 613 el 01/12/2026.** Estos fragmentos ya están en
> `PRUEBAS.md` y en `ESTADO.md`; no volver a aplicarlos. Al medir, la cifra del
> archivo resultó **58 líneas de familia en 35 familias** (no 59): el `59` de este
> documento cuenta la línea de fallo global `HUDTEST FALLIDO: excepcion`, que no es
> familia, y la corrida imprime 59 líneas con prefijo `HUDTEST ` porque emite esas
> 58 más el cierre `HUDTEST OK`. Ver `PRUEBAS.md`, «Qué emite `--hud-test`».

`PRUEBAS.md` queda invalidado por esta unidad: `--hud-test` estrena dos familias
(`franja_centro`, `franja_pixeles`) y los recuentos escritos a mano cambian.
Los fragmentos van para la pasada única del padre; no se editó el documento.

## 1. Familia nueva en la tabla de banderas

`text
archivo: PRUEBAS.md
donde: fila de `--hud-test` en la tabla de banderas (línea 376)
antes:... `mapa`, `mapa_ancla`, `mapa_solape`, `mapa_banda`, `aviso`, `nombres`, y el cierre `HUDTEST OK`/`HUDTEST FALLIDO`.
despues:... `mapa`, `mapa_ancla`, `mapa_solape`, `mapa_banda`, `franja_centro`, `franja_pixeles`, `aviso`, `nombres`, y el cierre `HUDTEST OK`/`HUDTEST FALLIDO`.
comando: Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST (\w+)'
`

## 2. Recuento de líneas y familias de `--hud-test`

Cinco reemplazos puntuales en el párrafo «Qué emite `--hud-test`» (líneas 561-572).

`text
archivo: PRUEBAS.md
donde: línea 561
antes: Las 55 líneas de familia
despues: Las 59 líneas de familia
comando: Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'
`

`text
archivo: PRUEBAS.md
donde: línea 562
antes: se reparten en treinta y tres familias,
despues: se reparten en treinta y cinco familias,
comando: Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST (\w+)'
`

`text
archivo: PRUEBAS.md
donde: línea 565
antes: que devuelve 55 líneas; repetido con
despues: que devuelve 59 líneas; repetido con
comando: Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'
`

`text
archivo: PRUEBAS.md
donde: línea 567 (lista de familias del archivo)
antes:... energia=1, faltan=1, ingles=1,...
despues:... energia=1, faltan=1, franja_centro=2, franja_pixeles=1, ingles=1,...
comando: Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST (\w+)'
`

`text
archivo: PRUEBAS.md
donde: líneas 571-572
antes: escena emite 54 líneas de familia más el cierre `HUDTEST OK`, y la tabla de abajo suma las 55 del archivo.
despues: escena emite 58 líneas de familia más el cierre `HUDTEST OK`, y la tabla de abajo suma las 59 del archivo.
comando: Godot --headless --path game -- --hud-test (cuenta de líneas con prefijo `HUDTEST `: 59, una de ellas el cierre)
`

Nota: la cifra publicada de 55 no era coherente con la propia explicación del
párrafo —6 impresiones de `acople` y 5 emitidas—, que da 56 de archivo. Hoy el
archivo tiene 56 líneas de familia que no son de esta unidad y 59 con las tres
nuevas.

## 3. Viñeta del defecto y de las dos familias

`text
archivo: PRUEBAS.md
donde: después de la viñeta «Franja de la telemetría» (línea 552)
antes: falta la viñeta
despues:
- Franja contra el centro de cámara: la nave se dibuja en el centro exacto del área de dibujo (`WorldRenderer.DrawFlight`: `center = size * 0.5`) y la banda de la telemetría es opaca, así que cuando la columna crece con las líneas del vuelo -descenso, órbita, destino, sistemas- baja hasta la fila del centro y, si su línea más larga pasa la columna del centro, la nave queda debajo (item 612). La escena mide la banda con la telemetría del vuelo rico -la nave de piezas, destino elegido, desafío, tutorial y fondos- en las dos ventanas que midió el informe del 610 (1582x853 y 1920x991), convertidas al lienzo en el que miden el HUD y el renderizador por el modo de estirado del proyecto (`canvas_items`: escala = el menor de los dos cocientes ventana/base). La regla es que el centro de cámara quede fuera de la banda, con un halo de 4 px, y que la banda siga cubriendo el rectángulo del texto. Medición de hoy: `banda=10,6 643x445 borde_x=653 centro=668,360 texto=627x429 fuera=True cubre=True` a 1582x853 y `banda=10,6 678x445 borde_x=688 centro=698,360 texto=662x429 fuera=True cubre=True` a 1920x991.
- Píxeles de nave en el centro: `--hud-test` es la única escena que corre después de `_Ready` para medir una captura del viewport (`StartHudSelfTest`), y solo con ventana. Dibuja un `WorldRenderer` propio con el vuelo de la banda y cuenta los píxeles del blanco de la nave en una caja de 41x41 centrada: la corrida en ventana de hoy mide `nave_px=97 banda=10,6 622x445 centro=640,360 tapada=False`, y la misma corrida con el recorte de ancho revertido mide `nave_px=0 banda=10,6 800x445 centro=640,360 tapada=True`. En `--headless` la línea publica `imagen=sin_ventana` y no cuenta: no hay framebuffer que leer.
comando: Godot --path game -- --hud-test (sin --headless)
`

## 4. Dos filas nuevas en la tabla de familias

`text
archivo: PRUEBAS.md
donde: tabla de familias de `--hud-test`, después de la fila `mapa_banda` (línea 589)
antes: falta la fila
despues:
| `franja_centro` | 2 | `ventana=<n>x<n> lienzo=<n>x<n> banda=<n>,<n> <n>x<n> borde_x=<n> borde_y=<n> centro=<n>,<n> texto=<n>x<n> fuera=<bool> cubre=<bool>`; y `halo=<n> ok=<bool>` con el veredicto de las dos ventanas |
| `franja_pixeles` | 1 | `imagen=<n>x<n> caja=<n> nave_px=<n> banda=<n>,<n> <n>x<n> centro=<n>,<n> tapada=<bool>`, con `sin_ventana` en `imagen`, `banda=0,0 0x0` y `tapada=False` cuando la corrida no tiene framebuffer (`--headless`) |
comando: Godot --path game -- --hud-test (sin --headless para la familia de píxeles)
`
