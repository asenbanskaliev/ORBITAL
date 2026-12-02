archivo: PRUEBAS.md
donde: bloque «Total contado con el runner el 29/11/2026», línea del total
antes: Total: 848 casos en 109 suites
despues: Total: 856 casos en 110 suites
comando: dotnet test --list-tests

archivo: PRUEBAS.md
donde: párrafo que explica la suma de la tabla, línea «la suma de la tabla se regenera»
antes: la suma de la tabla se regenera con el comando de abajo y el runner informa 848. La
despues: la suma de la tabla se regenera con el comando de abajo y el runner informa 856. La
comando: dotnet test --list-tests

archivo: PRUEBAS.md
donde: párrafo «El conteo sale de», línea «la columna `Casos` de la tabla se regenera para cerrar en 848»
antes: comando) y la columna `Casos` de la tabla se regenera para cerrar en 848 (el
despues: comando) y la columna `Casos` de la tabla se regenera para cerrar en 856 (el
comando: dotnet test --list-tests

archivo: PRUEBAS.md
donde: tabla «Suites existentes», entre `GameSettingsTests` y `GravityRingTests` (falta la fila)
antes: falta la fila
despues: | `VideoSettingsTests` | 8 | Pantalla completa y resolución: los valores de fábrica son la ventana 1280x720 sin pantalla completa, la lista de resoluciones ofrecidas es la escrita y la base es la del viewport, una resolución soportada se conserva, una ajena a la lista se recorta en la base al recortar y al leer un archivo, y el guardado conserva pantalla completa y resolución con ida y vuelta por JSON. |
comando: dotnet test --list-tests --filter "FullyQualifiedName~VideoSettingsTests"

archivo: PRUEBAS.md
donde: tabla «Autotest | Líneas», fila de `--menu-test`
antes: | `--menu-test` | `MENUTEST botones=<n> titulo="<título>" naves=<n>`, `MENUTEST naves_ejemplo=<id>=<piezas>/<valida> esperadas=<n> piezas_ok=<bool>,..., `MENUTEST ajustes volumen=<n>/<texto> calor=<n>/<texto> warp=<n>/<texto> silencio=<bool> bus=<bool> guardado=<bool> volumen_ok/calor_ok/warp_ok/silencio_ok`, `MENUTEST dificultad primero=<nivel> despues=<nivel> guardado=<nivel> preset=<nivel> isp=<n> sistema=<n> marcada=<texto> ok`, `MENUTEST pantallas OK` |
despues: | `--menu-test` | `MENUTEST botones=<n> titulo="<título>" naves=<n>`, `MENUTEST naves_ejemplo=<id>=<piezas>/<valida> esperadas=<n> piezas_ok=<bool>,..., `MENUTEST ajustes volumen=<n>/<texto> calor=<n>/<texto> warp=<n>/<texto> silencio=<bool> bus=<bool> pantalla_completa=<bool> resolucion=<ancho>x<alto> aplicado="<modo real> <ancho>x<alto>" alto=<necesario>/<viewport> guardado=<bool> volumen_ok/calor_ok/warp_ok/silencio_ok/video_ok/alto_ok`, `MENUTEST dificultad primero=<nivel> despues=<nivel> guardado=<nivel> preset=<nivel> isp=<n> sistema=<n> marcada=<texto> ok`, `MENUTEST pantallas OK` |
comando: Godot... --headless --path game -- --menu-test

archivo: PRUEBAS.md
donde: tabla «Fuentes de verdad», fila «Casos y suites»
antes: | Casos y suites | 848 casos en 109 suites | `dotnet test --list-tests`, agrupando por la clase del nombre completo (el comando de «Suites existentes»); la tabla se regenera, no se edita a mano |
despues: | Casos y suites | 856 casos en 110 suites | `dotnet test --list-tests`, agrupando por la clase del nombre completo (el comando de «Suites existentes»); la tabla se regenera, no se edita a mano |
comando: dotnet test --list-tests
