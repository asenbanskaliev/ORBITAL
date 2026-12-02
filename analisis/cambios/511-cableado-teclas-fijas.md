# 511 - cableado de las teclas fijas y duplicados

El despacho de las teclas fijas se mide desde la escena ejecutando la tabla
contra un sumidero (`cableado=`), y la lista unica rechaza teclas repetidas y
lista vacia (`lista=`). Los dos campos nuevos salen en la linea de la familia
`faltan`, asi que la cuenta de lineas con prefijo `HUDTEST ` no cambia.

`text
archivo: PRUEBAS.md
donde: tabla «Qué emite `--hud-test`», fila `faltan` (línea 492)
antes: | `faltan` | 1 | `faltan=<teclas>`, con `ninguna` cuando no falta ninguna tecla y si no las teclas ausentes separadas por barras verticales |
despues: | `faltan` | 1 | `faltan=<teclas> fijas=<teclas> despacho=<roles> cableado=<roles> lista=<problemas> despacho_mapa=<bool> despacho_sistema=<bool> despacho_audio=<bool> viejo_libre=<bool> franja="<texto>"`, con `ninguna` en los cuatro primeros cuando no falta ninguna tecla, no hay ningún rol sin despacho, el manejador de cada rol llama al efecto que su nombre dice y la lista de teclas fijas no tiene problemas; si no, las teclas, los roles o los problemas separados por barras verticales |
comando: Godot --headless --path game -- --hud-test
`

`text
archivo: PRUEBAS.md
donde: sección «Qué vigila `--hud-test`», después de la viñeta «Franja de controles»
antes: falta la viñeta
despues: - Despacho de las teclas fijas: la franja no alcanza, porque probar las puertas de la vista y del silencio no dice qué manejador tiene cada rol de `KeyBindings.Fixed`. La escena ejecuta la tabla de despacho contra un sumidero que anota el efecto llamado y la tecla, y exige que cada rol llame al efecto que su nombre dice con su propia tecla (`cableado`), que ningún nombre de la lista quede sin despacho (`despacho`) y que la lista no tenga teclas repetidas ni esté vacía (`lista`). Una tabla en la que el rol del mapa llama al silencio se ve en `cableado` con los dos roles nombrados, aunque las tres puertas sigan en verde.
comando: Godot --headless --path game -- --hud-test
`
