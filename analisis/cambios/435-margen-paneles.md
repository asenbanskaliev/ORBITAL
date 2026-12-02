# Fragmentos del item 435 (margen del panel de ajustes y geometria de las pantallas)

`text
archivo: PRUEBAS.md
donde: fila de `--menu-test` en la tabla de banderas (linea 292), campo de la pantalla de ajustes
antes: aplicado="<modo real> <ancho>x<alto>" alto=<necesario>/<viewport> guardado=<bool> volumen_ok/calor_ok/warp_ok/silencio_ok/video_ok/alto_ok`
despues: aplicado="<modo real> <ancho>x<alto>" ancho=<ancho>/<viewport> alto=<alto>/<viewport> margen=<px> guardado=<bool> volumen_ok/calor_ok/warp_ok/silencio_ok/video_ok/alto_ok`
comando: Godot --headless --path game -- --menu-test
`

`alto` pasa a ser el alto minimo combinado de la columna y `margen` el menor
margen libre a los cuatro bordes del viewport. `alto_ok` ahora exige, ademas de
entrar, un margen de al menos 8 px: el item 435 quito el pixel unico que dejaba
la posicion fija en 12% del alto y centro la columna.

`text
archivo: PRUEBAS.md
donde: fila de `--menu-test` en la tabla de banderas (linea 292), entradas nuevas antes de `MENUTEST pantallas OK`
antes:, `MENUTEST pantallas OK` |
despues:, `MENUTEST geometria ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px> entra=<bool>`, `MENUTEST dificultad medida ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px> entra=<bool>`, `MENUTEST pantallas OK` |
comando: Godot --headless --path game -- --menu-test
`

`text
archivo: PRUEBAS.md
donde: tabla de banderas, entre las filas de `--menu-test` y `--autotest`
antes: falta la fila
despues: | `--pause-test` | `PAUSATEST inicio_cerrado/etiquetas/tabla_es/claves_filtradas/esc_abre/esc_cierra/esc_reabre/esc_cierra_dos/panel_unico/otra_tecla/abrir_dos/cerrar_dos/tabla_en`, `PAUSATEST medida ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px> entra=<bool>`, `PAUSATEST es=`, `PAUSATEST esperado_es=`, `PAUSATEST en=`, `PAUSATEST filtradas=`, y el cierre `PAUSATEST OK`/`PAUSATEST FALLIDO` |
comando: Godot --headless --path game -- --pause-test
`

`text
archivo: PRUEBAS.md
donde: fila de `--editor-test` en la tabla de banderas (linea 294), entrada nueva al final
antes: y `EDITORTEST ingles_editor barra="<linea de estado en ingles>"` |
despues:, `EDITORTEST ingles_editor barra="<linea de estado en ingles>"`, `EDITORTEST medidas_pantalla paleta_ancho=<n>/<viewport> paleta_alto=<n>/<viewport> paleta_margen=<px> status_ancho=<n>/<viewport> status_alto=<n>/<viewport> status_margen=<px> entra=<bool>` |
comando: Godot --headless --path game res://Scenes/Editor.tscn -- --editor-test
`

`text
archivo: PRUEBAS.md
donde: seccion "Que vigilan `--menu-test` y `--design-test`", despues del bloque de codigo con `MENUTEST OK`
antes: falta el parrafo de geometria
despues: La linea `MENUTEST geometria` mide el rectangulo que cubren el titulo, las dos columnas y el aviso contra el viewport real, y `MENUTEST dificultad medida` mide la columna del selector de dificultad. `entra=False` de cualquiera de las dos cierra el autotest como fallido. El tamano se lee de `GetVisibleRect` y no de 1280x720 escrito a mano: `--resolution` no cambia el lienzo en headless (la misma corrida con `--resolution 1920x1080` sigue informando `/1280` y `/720`), pero el dia que lo cambie la medicion sigue al lienzo nuevo sin tocar el codigo.
comando: Godot --headless --path game -- --menu-test
`

## Lo que no se midio

- `--resolution` sigue sin cambiar el viewport en headless: la mejora deja la
  medicion parametrizada por `GetVisibleRect`, que es lo maximo que se puede
  hacer sin tocar el motor ni inventar un tamano.
- La escena de carrera no tiene contenedor propio: su linea de fondos ya se mide
  dentro del HUD (`--hud-test`, `caso=carrera`), como decia el hallazgo R5.
- La barra de estado del editor informa el alto que su texto necesita (222 px con
  el texto de la corrida), no el `Size` de 120 px que declara: el label crece con
  el contenido y la medicion lo delata.
