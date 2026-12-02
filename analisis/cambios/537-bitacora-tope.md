# Item 537 — la bitacora pasa por el tope de ancho (REVISION-535 #1 y #10)

`--hud-test` suma una familia (`bitacora_ancho`) y una viñeta, y refuerza
`nombres recorte`. `PRUEBAS.md` queda invalidado en cuatro lugares. La cuenta de
familias **ya estaba atrasada** antes de este cambio; los `despues` de abajo dan
el estado final del arbol (51 impresiones, 30 familias), asi que **reemplazan**
los conteos y la fila de banderas que proponen 528 y 530: los tres escriben la
misma fila y aplicados en una pasada uno deja de encajar.

> **Ya aplicado en `PRUEBAS.md`** el 01/12/2026 (ítem 541): las partes de este
> archivo que van a ese documento ya están ahí, una sola vez y con la cifra
> medida. No se aplican otra vez.

`text
archivo: PRUEBAS.md
donde: fila de `--hud-test` en la tabla de banderas (hoy linea 336)
estado: consumido; el `antes:` de 45 lineas y 25 familias ya no existe en el documento y el `despues:` esta aplicado en la linea 336, con `bitacora_ancho`, `mapa_ancla`, `mapa_solape`, `aviso` y `nombres`
antes: | `--hud-test` | Una familia por primer token después de `HUDTEST`: `ancho/alto/lineas`, `faltan`, `ingles`, `ingles_telemetria`, `ingles_nucleo`, `ingles_avisos`, `ingles_marcas`, `piloto`, `telemetria`, `ruedas`, `energia`, `piezas`, `booster`, `paracaidas`, `dificultad_paracaidas`, `torre`, `carenado`, `acople`, `anclaje`, `dano`, `texto`, `renglones`, `bitacora`, `redaccion`, `mapa`, y el cierre `HUDTEST OK`/`HUDTEST FALLIDO`. La cuenta de familias, las líneas de cada una y el comando que las mide, ver «Qué emite `--hud-test`» |
despues: | `--hud-test` | Una familia por primer token después de `HUDTEST`: `ancho/alto/lineas`, `faltan`, `ingles`, `ingles_telemetria`, `ingles_nucleo`, `ingles_avisos`, `ingles_marcas`, `piloto`, `telemetria`, `ruedas`, `energia`, `piezas`, `booster`, `paracaidas`, `dificultad_paracaidas`, `torre`, `carenado`, `acople`, `anclaje`, `dano`, `texto`, `renglones`, `bitacora`, `bitacora_ancho`, `redaccion`, `mapa`, `mapa_ancla`, `mapa_solape`, `aviso`, `nombres`, y el cierre `HUDTEST OK`/`HUDTEST FALLIDO`. La cuenta de familias, las líneas de cada una y el comando que las mide, ver «Qué emite `--hud-test`» |
comando: Select-String -Path game\Scripts\SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST (\w+)'
`

`text
archivo: PRUEBAS.md
donde: «Qué emite `--hud-test`», parrafo del conteo (hoy lineas 510-526)
estado: consumido; el `antes:` de 45 lineas repartidas en veinticinco familias ya no existe en el documento y el `despues:` esta aplicado: la linea 515 dice 51 lineas y la 516, treinta familias
antes: Las 45 líneas con prefijo `HUDTEST ` se reparten en veinticinco familias, más la línea final `HUDTEST OK`/`HUDTEST FALLIDO`. Se comprueba con `Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'`, que devuelve 45 líneas; repetido con `-Pattern 'GD.Print\(\$"HUDTEST (\w+)'` y agrupando la captura por primer token, devuelve veinticinco familias: `acople=6, ancho=3, anclaje=1, bitacora=1, booster=1, carenado=1, dano=1, dificultad_paracaidas=1, energia=1, faltan=1, ingles=1, ingles_avisos=2, ingles_marcas=2, ingles_nucleo=2, ingles_telemetria=2, mapa=1, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`.
despues: Las 51 líneas con prefijo `HUDTEST ` se reparten en treinta familias, más la línea final `HUDTEST OK`/`HUDTEST FALLIDO`. Se comprueba con `Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'`, que devuelve 51 líneas; repetido con `-Pattern 'GD.Print\(\$"HUDTEST (\w+)'` y agrupando la captura por primer token, devuelve treinta familias: `acople=6, ancho=3, anclaje=1, aviso=2, bitacora=1, bitacora_ancho=1, booster=1, carenado=1, dano=1, dificultad_paracaidas=1, energia=1, faltan=1, ingles=1, ingles_avisos=2, ingles_marcas=2, ingles_nucleo=2, ingles_telemetria=2, mapa=1, mapa_ancla=1, mapa_solape=1, nombres=1, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`. En una corrida normal salen 50, porque `acople FALLA` sólo aparece sin puerto de atraque.
comando: Select-String -Path game\Scripts\SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST (\w+)'
`

`text
archivo: PRUEBAS.md
donde: tabla «Qué emite `--hud-test`», despues de la fila `bitacora` (hoy la fila `bitacora_ancho` esta en la linea 538)
estado: consumido; el `antes:` pedia una fila que falta y ya esta en el documento, entre `mapa` y `nombres`
antes: falta la fila de `bitacora_ancho`
despues: | `bitacora_ancho` | 1 | `ancho=<n>/<n> borde=<n> telemetria=<n> nombre=<bool> entra=<bool> cruce=<bool> ok=<bool>` |
comando: Godot... --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: viñetas «Qué vigila `--hud-test`», despues de la viñeta «Bitácora de vuelo» (hoy «Bitácora recortada» esta en la linea 508)
estado: consumido; el `antes:` pedia una viñeta que falta y ya esta en el documento, despues de «Etiquetas del mapa»
antes: falta la viñeta de la bitacora recortada
despues: - Bitácora recortada: el evento de acople inserta el nombre de la nave invitada y el panel se apoya contra el borde derecho, así que un nombre largo lo empujaba fuera de la pantalla y encima de la telemetría. El texto del panel entra por el mismo punto que recorta el resto del HUD (`Hud.SetText`), y su ancho es el menor entre el tope global del 78 % y el hueco que deja la telemetría medida (`Hud.LogMaxWidth`, `Hud.Log.cs`). Sobre el vuelo de nombres largos, con la telemetría en su peor ancho, el panel tiene que entrar en el viewport (`entra`) y no cruzarse con la telemetría (`cruce=False`); la línea publica el ancho, el borde izquierdo del panel y el borde derecho de la telemetría. Con un historial de nombres normales el ancho medido no cambia (305 px).
comando: Godot... --headless --path game -- --hud-test
`

La viñeta de «Nombres largos» (528) afirma que el tope se aplica «en un solo
lugar (`Hud.SetText`)». Ahora es cierto: hasta este cambio el panel de bitácora
escribía `_log.Text` por su cuenta y era la única etiqueta del HUD fuera del
tope.
