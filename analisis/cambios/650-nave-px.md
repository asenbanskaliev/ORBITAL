# Fragmentos del 650 — `nave_px`

Informe de la unidad: `analisis/650-NAVE-PX.md`.

## 1. `PRUEBAS.md`, familia `Píxeles de nave en el centro`

`text
archivo: PRUEBAS.md
donde: lista de familias del HUD, fila `Píxeles de nave en el centro` (línea 575)
antes: Dibuja un `WorldRenderer` propio con el vuelo de la banda y cuenta los píxeles del blanco de la nave en una caja de 41x41 centrada: la corrida en ventana de hoy mide `nave_px=94 banda=10,6 622x445 centro=640,360 tapada=False` a 1280x720, y la misma corrida con el recorte de ancho revertido mide `nave_px=0 banda=10,6 800x445 centro=640,360 tapada=True`.
despues: Dibuja un `WorldRenderer` propio con el vuelo de la banda dentro de un `SubViewport` propio -la captura del viewport raíz devuelve el primer cuadro pintado y no se actualiza (ítem 650)- y cuenta los píxeles del blanco de la nave en una caja de 41x41 centrada, restándole el rectángulo de la banda: la corrida en ventana de hoy mide `nave_px=32 banda=10,6 622x445 centro=640,360 tapada=False` a 1280x720, y con la banda cubriendo la caja entera mide `nave_px=0 banda=10,6 622x445 centro=640,360 tapada=True ok=False`. La captura es el lienzo del juego, así que el número no depende del tamaño de la ventana: a 1920x1080 publica el mismo `nave_px=32` con `imagen=1280x720`.
comando: Godot_v4.7.2-stable_mono_win64_console.exe --path game --quit-after 200000 -- --hud-test   (con ventana, sin --headless)
`

## 2. `PRUEBAS.md`, tabla de la familia `franja_pixeles`

`text
archivo: PRUEBAS.md
donde: tabla de familias y su línea, fila `franja_pixeles` (línea 624)
antes: Con ventana mide y publica `imagen=1280x720 caja=41 nave_px=94 banda=10,6 622x445 centro=640,360 tapada=False ok=True`, y el número depende del tamaño de la ventana: `97` con 1920x1080 y `94` con la de 1280x720 que abre `tools/verify.ps1` (ítem 649).
despues: Con ventana mide y publica `imagen=1280x720 caja=41 nave_px=32 banda=10,6 622x445 centro=640,360 tapada=False ok=True`; la captura es el lienzo del juego y no la ventana, así que el número no depende del tamaño: a 1920x1080 publica el mismo `32` (ítem 650).
comando: Godot_v4.7.2-stable_mono_win64_console.exe --path game --quit-after 200000 -- --hud-test   (con ventana, sin --headless)
`

## 3. `ESTADO.md`

No cita `nave_px` con cifra (`ESTADO.md:56` y `:131` nombran la familia sin
número): no hay fragmento.

## 4. Citas que **no** se tocaron

Están fuera de la superficie de esta unidad y el encargo pide informarlas:

- `TODO.md:774` (texto del ítem 649): `nave_px=94`.
- `tools/verify.ps1:1186` (comentario de la escena con ventana): `nave_px=94 banda=10,6 622x445 centro=640,360 tapada=False ok=True`.

Las dos siguen citando el número viejo. La cifra medida hoy es `nave_px=32` a
1280x720 (y a 1920x1080, porque la captura es el lienzo).

## 5. Citas históricas anotadas

`analisis/615-HUD-VENTANA.md` se corrigió en su lugar (es el informe vivo de la
familia). Los fragmentos de otras unidades que citan la cifra llevan una nota
al principio, sin reescribir su texto:

- `analisis/cambios/612-franja-nave.md` (`nave_px=97`)
- `analisis/cambios/615-familia-no-medida.md` (`nave_px=97`)
- `analisis/cambios/649-hud-ventana.md` (`nave_px=94`)
- `analisis/cambios/655-cifras-vivas.md` (`nave_px=94`)
- `analisis/C18QUATER-VALIDACION.md` (`nave_px=97`, `nave_px=0`)
