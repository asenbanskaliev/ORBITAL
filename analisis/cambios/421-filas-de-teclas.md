# Fragmentos del item 421 (filas de teclas en la retraduccion del panel)

`text
archivo: TODO.md
donde: item 421 (linea 554)
antes: - [ ] 421. **El panel de ajustes miente sobre las etiquetas de tecla** (deuda declarada por el 417): `SettingsPanel.cs:469-470` afirma que los nombres de tecla no salen de la tabla —**ya no es cierto**— y las filas de teclas **no se reescriben al cambiar de idioma con el panel abierto**. Corregir el comentario y hacer que las filas entren en la retraducción, con prueba de escena que cambie idioma con el panel abierto. ARCHIVOS: `game/Scripts/SettingsPanel.cs`, `SelfTest.Screens.cs`. PRUEBAS: 1.
despues: - [x] 421. **El panel de ajustes miente sobre las etiquetas de tecla** (deuda declarada por el 417): el comentario de `SettingsPanel.Retranslate` decia que los nombres de tecla no salian de la tabla; era falso desde el 417. Las 29 filas (nombre de accion de `keys.action.*` y etiqueta de tecla de `keys.key.*`) entraron en la misma retraduccion que el resto de los textos y se reescriben sobre los controles que ya estan, sin rearmar la lista, asi el scroll y el foco no se mueven. Prueba de escena: `--menu-test` cambia de idioma con el panel abierto y exige las filas en el idioma nuevo y ninguna en el anterior (`MENUTEST idioma... cambio=True filas_cambio=True`). El espanol visible no cambio: se conserva el literal de cada fila. ARCHIVOS: `game/Scripts/SettingsPanel.cs`, `SelfTest.Screens.cs`. PRUEBAS: `dotnet test` 879, `--menu-test` con `filas_cambio`.
comando: dotnet test; Godot --headless --path game -- --menu-test
`

`text
archivo: PRUEBAS.md
donde: fila de `--menu-test` en la tabla de banderas (linea 292)
antes: | `--menu-test` | `MENUTEST botones=<n> titulo="<título>" naves=<n>`, `MENUTEST naves_ejemplo=<id>=<piezas>/<valida> esperadas=<n> piezas_ok=<bool>,..., `MENUTEST ajustes volumen=<n>/<texto> calor=<n>/<texto> warp=<n>/<texto> silencio=<bool> bus=<bool> pantalla_completa=<bool> resolucion=<ancho>x<alto> aplicado="<modo real> <ancho>x<alto>" alto=<necesario>/<viewport> guardado=<bool> volumen_ok/calor_ok/warp_ok/silencio_ok/video_ok/alto_ok`, `MENUTEST dificultad primero=<nivel> despues=<nivel> guardado=<nivel> preset=<nivel> isp=<n> sistema=<n> marcada=<texto> ok`, `MENUTEST pantallas OK` |
despues: | `--menu-test` | `MENUTEST botones=<n> titulo="<título>" naves=<n>`, `MENUTEST naves_ejemplo=<id>=<piezas>/<valida> esperadas=<n> piezas_ok=<bool>,..., `MENUTEST ajustes volumen=<n>/<texto> calor=<n>/<texto> warp=<n>/<texto> silencio=<bool> bus=<bool> pantalla_completa=<bool> resolucion=<ancho>x<alto> aplicado="<modo real> <ancho>x<alto>" alto=<necesario>/<viewport> guardado=<bool> volumen_ok/calor_ok/warp_ok/silencio_ok/video_ok/alto_ok`, `MENUTEST idioma antes=<idioma> elegido=<idioma> aplicado=<idioma> texto_antes="<texto>" texto_despues="<texto>" cambio=<bool> filas_cambio=<bool> menu_cambio=<bool> guardado=<idioma>`, `MENUTEST dificultad primero=<nivel> despues=<nivel> guardado=<nivel> preset=<nivel> isp=<n> sistema=<n> marcada=<texto> ok`, `MENUTEST pantallas OK` |
comando: Godot --headless --path game -- --menu-test
`

La linea `MENUTEST idioma` ya la imprimia la escena desde el 417 y no estaba en la
tabla: se agrega ahora porque el 421 le suma la columna `filas_cambio`.
