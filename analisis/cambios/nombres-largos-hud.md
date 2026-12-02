# Item 528 — nombres largos en el HUD (C08 R4)

`--hud-test` suma una familia (`nombres`) y una viñeta. `PRUEBAS.md` queda
invalidado en tres lugares.

Ojo: la cuenta de familias de `PRUEBAS.md` **ya estaba atrasada** antes de este
cambio: imprime 45 líneas y 25 familias, y `HUDTEST aviso` (2 líneas) ya salía
desde el hallazgo R1 de UI-433 sin figurar en la lista ni en la tabla. El
`despues` de abajo arregla las dos cosas de una vez.

> **Ya aplicado en `PRUEBAS.md`** el 01/12/2026 (ítem 541): las partes de este
> archivo que van a ese documento ya están ahí, una sola vez y con la cifra
> medida (51 líneas en 30 familias, que incluyen `bitacora_ancho` del 537). No se
> aplican otra vez.

`text
archivo: PRUEBAS.md
donde: fila de `--hud-test` en la tabla de banderas (linea 330)
antes: | `--hud-test` | Una familia por primer token después de `HUDTEST`: `ancho/alto/lineas`, `faltan`, `ingles`, `ingles_telemetria`, `ingles_nucleo`, `ingles_avisos`, `ingles_marcas`, `piloto`, `telemetria`, `ruedas`, `energia`, `piezas`, `booster`, `paracaidas`, `dificultad_paracaidas`, `torre`, `carenado`, `acople`, `anclaje`, `dano`, `texto`, `renglones`, `bitacora`, `redaccion`, `mapa`, y el cierre `HUDTEST OK`/`HUDTEST FALLIDO`. La cuenta de familias, las líneas de cada una y el comando que las mide, ver «Qué emite `--hud-test`» |
despues: | `--hud-test` | Una familia por primer token después de `HUDTEST`: `ancho/alto/lineas`, `faltan`, `ingles`, `ingles_telemetria`, `ingles_nucleo`, `ingles_avisos`, `ingles_marcas`, `piloto`, `telemetria`, `ruedas`, `energia`, `piezas`, `booster`, `paracaidas`, `dificultad_paracaidas`, `torre`, `carenado`, `acople`, `anclaje`, `dano`, `texto`, `renglones`, `bitacora`, `redaccion`, `mapa`, `aviso`, `nombres`, y el cierre `HUDTEST OK`/`HUDTEST FALLIDO`. La cuenta de familias, las líneas de cada una y el comando que las mide, ver «Qué emite `--hud-test`» |
comando: Select-String -Path game\Scripts\SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST (\w+)'
`

`text
archivo: PRUEBAS.md
donde: «Qué emite `--hud-test`», parrafo del conteo (lineas 502-511)
antes: Las 45 líneas con prefijo `HUDTEST ` se reparten en veinticinco familias, más la línea final `HUDTEST OK`/`HUDTEST FALLIDO`. Se comprueba con `Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'`, que devuelve 45 líneas; repetido con `-Pattern 'GD.Print\(\$"HUDTEST (\w+)'` y agrupando la captura por primer token, devuelve veinticinco familias: `acople=6, ancho=3, anclaje=1, bitacora=1, booster=1, carenado=1, dano=1, dificultad_paracaidas=1, energia=1, faltan=1, ingles=1, ingles_avisos=2, ingles_marcas=2, ingles_nucleo=2, ingles_telemetria=2, mapa=1, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`.
despues: Las 48 líneas con prefijo `HUDTEST ` se reparten en veintisiete familias, más la línea final `HUDTEST OK`/`HUDTEST FALLIDO`. Se comprueba con `Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST'`, que devuelve 48 líneas; repetido con `-Pattern 'GD.Print\(\$"HUDTEST (\w+)'` y agrupando la captura por primer token, devuelve veintisiete familias: `acople=6, ancho=3, anclaje=1, aviso=2, bitacora=1, booster=1, carenado=1, dano=1, dificultad_paracaidas=1, energia=1, faltan=1, ingles=1, ingles_avisos=2, ingles_marcas=2, ingles_nucleo=2, ingles_telemetria=2, mapa=1, nombres=1, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`.
comando: Select-String -Path game\Scripts\SelfTest.Hud.cs -Pattern 'GD.Print\(\$"HUDTEST (\w+)'
`

`text
archivo: PRUEBAS.md
donde: tabla «Qué emite `--hud-test`», entre las filas `mapa` y `piloto`
antes: falta la fila de `aviso` y la de `nombres`
despues: | `aviso` | 2 | `caso=piezas telemetria_fin=<n> aviso_y=<n> cruce=<bool> separacion=<n> entra=<bool> banda=<bool>`; y `caso=luna telemetria_fin=<n> aviso_y=<n> cruce=<bool> separacion=<n> entra=<bool> banda=<bool> margen_min=<n> texto="<texto>" ok=<bool>` |
| `nombres` | 1 | `largo_cuerpo=<n> largo_nave=<n> eva=<bool> ancho=<n>/<n> aviso_ancho=<n>/<n> conserva=<bool> recorte=<bool> ok=<bool>` |
comando: Godot... --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: viñetas «Qué vigila `--hud-test`», después de la viñeta «Bitácora de vuelo»
antes: falta la viñeta de nombres largos
despues: - Nombres largos: el renglón del destino, la línea de EVA y el aviso de acople insertan nombres que no escribe el juego —el `DisplayName` que trae el sistema solar del jugador (`SolarSystemLoader.cs:248`) y el nombre que el jugador le pone a la nave o al tripulante—, así que se mide un vuelo con el cuerpo, la nave y el tripulante nombrados con más de doscientos caracteres. El tope es el 78 % del ancho visible menos 8 px de contorno (`Hud.HudWidthShare` y `Hud.OutlineReserve`), aplicado en un solo lugar (`Hud.SetText`), que recorta cada renglón con puntos suspensivos; un renglón que ya entra se escribe igual. La prueba exige que el nombre siga a la vista (`conserva`), que el recorte esté marcado (`recorte`) y que las dos medidas —telemetría y aviso— entren bajo el tope global. Con nombres normales el ancho no cambia: el peor caso medido antes de este tope era 915 px y ninguna línea existente pasa de ahí.
comando: Godot... --headless --path game -- --hud-test
`
