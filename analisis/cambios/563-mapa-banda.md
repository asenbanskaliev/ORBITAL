# 563 — familia `mapa_banda` en `--hud-test`

> **Ya aplicado en `PRUEBAS.md`** el 01/12/2026 (ítem 567): los cinco fragmentos de
> este archivo quedan consumidos. En la misma pasada se agregó la fila
> `ingles_vuelo` que faltaba desde antes (2 líneas y ninguna fila en la tabla), así que la tabla
> de familias cierra en 32 filas y 54 líneas, y se regeneró el total de la tabla de
> suites a los 1068 casos que hoy informa el runner (`LocalizationTests` 13→17 y
> `TextosConUnSoloDuenoTests` 3→4; las 127 suites no cambiaron).

La unidad agrega una familia de `--hud-test` (`mapa_banda`) y una viñeta en
`PRUEBAS.md`. Los recuentos de familias del documento **ya estaban
desactualizados por la familia `ingles_vuelo`** (2 líneas) antes de esta unidad:
el archivo declaraba 51 líneas en treinta familias y la fuente tenía 53 en
treinta y una. Los fragmentos de abajo llevan la cuenta medida hoy, no la que
decía el documento.

`text
archivo: PRUEBAS.md
donde: tabla de banderas, fila de `--hud-test`
antes:..., `mapa`, `mapa_ancla`, `mapa_solape`, `aviso`, `nombres`, y el cierre `HUDTEST OK`/`HUDTEST FALLIDO`.
despues:..., `mapa`, `mapa_ancla`, `mapa_solape`, `mapa_banda`, `aviso`, `nombres`, y el cierre `HUDTEST OK`/`HUDTEST FALLIDO`.
comando: pwsh -File tools/verify.ps1
estado: consumido; el `antes:` sin `mapa_banda` ni `ingles_vuelo` ya no existe en el documento y el `despues:` esta aplicado en la linea 336, con `ingles_vuelo` ademas entre `ingles_marcas` y `piloto`
`

`text
archivo: PRUEBAS.md
donde: «Qué emite `--hud-test`», primer párrafo (recuento de líneas y familias)
antes: Las 51 líneas de familia con prefijo `HUDTEST ` que declara el archivo se reparten en treinta familias, más la línea final `HUDTEST OK`/`HUDTEST FALLIDO`. Se comprueba con `Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\($"HUDTEST'`, que devuelve 51 líneas; repetido con `-Pattern 'GD.Print\($"HUDTEST (\w+)'` y agrupando la captura por primer token, devuelve treinta familias: `acople=6, ancho=3, anclaje=1, aviso=2, bitacora=1, bitacora_ancho=1, booster=1, carenado=1, dano=1, dificultad_paracaidas=1, energia=1, faltan=1, ingles=1, ingles_avisos=2, ingles_marcas=2, ingles_nucleo=2, ingles_telemetria=2, mapa=1, mapa_ancla=1, mapa_solape=1, nombres=1, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`.
despues: Las 54 líneas de familia con prefijo `HUDTEST ` que declara el archivo se reparten en treinta y dos familias, más la línea final `HUDTEST OK`/`HUDTEST FALLIDO`. Se comprueba con `Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\($"HUDTEST'`, que devuelve 54 líneas; repetido con `-Pattern 'GD.Print\($"HUDTEST (\w+)'` y agrupando la captura por primer token, devuelve treinta y dos familias: `acople=6, ancho=3, anclaje=1, aviso=2, bitacora=1, bitacora_ancho=1, booster=1, carenado=1, dano=1, dificultad_paracaidas=1, energia=1, faltan=1, ingles=1, ingles_avisos=2, ingles_marcas=2, ingles_nucleo=2, ingles_telemetria=2, ingles_vuelo=2, mapa=1, mapa_ancla=1, mapa_banda=1, mapa_solape=1, nombres=1, paracaidas=1, piezas=1, piloto=1, redaccion=2, renglones=1, ruedas=1, telemetria=9, texto=1, torre=1`.
comando: Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\($"HUDTEST'
estado: consumido; el `antes:` de 51 lineas en treinta familias ya no existe y el `despues:` esta aplicado en las lineas 517-523; medido hoy, la escena imprime 53 lineas de familia mas el cierre, 54 lineas `HUDTEST` en total y 32 familias, porque `acople FALLA` no sale en una corrida normal
`

`text
archivo: PRUEBAS.md
donde: «Qué emite `--hud-test`», párrafo de la familia `acople`
antes: así que la escena emite 50 líneas de familia más el cierre `HUDTEST OK`, y la tabla de abajo suma las 51 del archivo.
despues: así que la escena emite 53 líneas de familia más el cierre `HUDTEST OK`, y la tabla de abajo suma las 54 del archivo.
comando: Select-String -Path game/Scripts/SelfTest.Hud.cs -Pattern 'GD.Print\($"HUDTEST'
estado: consumido; el `antes:` de 50 y 51 ya no existe y el `despues:` esta aplicado en las lineas 524-528
`

`text
archivo: PRUEBAS.md
donde: «Qué emite `--hud-test`», tabla de familias, después de la fila `mapa_solape`
antes: falta la fila
despues: | `mapa_banda` | 1 | `cruce=<n>x<n> marca=<n>x<n> chico=<n>x<n> disco=<n> texto=<n> banda=<n>x<n> tinta=<n>/<n> aire=<n>/<n> tope=<n> ok=<bool>`, con el ancho y el alto del cruce del disco del cuerpo, el de la marca activa y el del caso de ventana chica contra el rectángulo de la telemetría, el borde izquierdo del disco, el borde derecho del texto, el tamaño de la banda reservada, la luminancia del tinte que queda sobre blanco contra su techo, el aire mínimo y máximo de la banda alrededor del texto y el tope declarado |
comando: Godot... --headless --path game -- --hud-test
estado: consumido; el `antes:` pedia una fila que faltaba y ya esta en la linea 545, despues de `mapa_solape`; la fila `ingles_vuelo` (linea 539) se agrego en la misma pasada porque tambien faltaba
`

`text
archivo: PRUEBAS.md
donde: «Qué vigila `--hud-test`», después de la viñeta «Etiquetas del mapa»
antes: falta la viñeta
despues: - Franja de la telemetría: el mapa se dibuja sobre todo el viewport y la telemetría escribe encima, así que con desafío y tutorial puestos el disco del cuerpo y la marca de la nave activa entraban en el rectángulo del texto y el blanco sólo se leía por el contorno (item 563). La escena arma un vuelo real apoyado en el borde oeste del disco, mide el cruce del disco y de la marca -proyectados con `WorldRenderer.MapDiscFor` y `WorldRenderer.MapPointFor`- contra el rectángulo medido de la telemetría, y lo repite a 1024x600 porque el cruce depende de la altura de la ventana. Después mide la banda que el HUD reserva (`Hud.MeasureTelemetryStrip`): tiene que cubrir el rectángulo del texto con un aire de 0 a 12 px por lado, entrar en el viewport y, sobre blanco puro -el color más claro que el mapa puede poner ahí-, quedar por debajo de 0,20 de luminancia. Los dos topes son literales de la escena para que las constantes del HUD no los muevan.
comando: Godot... --headless --path game -- --hud-test
estado: consumido; el `antes:` pedia una viñeta que faltaba y ya esta en la linea 508, despues de «Etiquetas del mapa»
`

Medición de hoy, para que la viñeta no quede sin cifras: `cruce=378x137`,
`marca=0x0`, `chico=360x161`, `disco=425`, `texto=802`, `banda=800x283`,
`tinta=0,00/0,20`, `aire=8/8`.
