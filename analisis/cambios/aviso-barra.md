# 573 — el aviso del editor imprime una barra en vez de un salto

Fragmentos para aplicar al cerrar la tanda. La unidad agrega una línea a
`--editor-test`, así que `PRUEBAS.md` queda vencido en dos lugares.

`text
archivo: PRUEBAS.md
donde: fila de `--editor-test` en la tabla de banderas (hoy línea 326), al final de la fila
antes: `EDITORTEST medidas_pantalla paleta_ancho=<n>/<viewport> paleta_alto=<n>/<viewport> paleta_margen=<px> status_ancho=<n>/<viewport> status_alto=<n>/<viewport> status_margen=<px> separacion=<px> primera="<pieza>" pieza_ancho=<n> pieza_alto=<n> barra_alto=<n> barra_visible=<bool> tapadas=<n> pieza_dentro=<bool> entra=<bool>`
despues: `EDITORTEST medidas_pantalla paleta_ancho=<n>/<viewport> paleta_alto=<n>/<viewport> paleta_margen=<px> status_ancho=<n>/<viewport> status_alto=<n>/<viewport> status_margen=<px> separacion=<px> primera="<pieza>" pieza_ancho=<n> pieza_alto=<n> barra_alto=<n> barra_visible=<bool> tapadas=<n> pieza_dentro=<bool> entra=<bool>`, `EDITORTEST aviso_texto aviso="<texto>" mostrado=<bool> salto=<bool> no_barra=<bool> ok=<bool>`
comando: dotnet build Ors.slnx -t:Rebuild; Godot --headless --quit-after 200000 --path game res://Scenes/Editor.tscn -- --editor-test
`

`text
archivo: PRUEBAS.md
donde: sección "Qué cuenta cada campo de `--editor-test`", después de la viñeta `ficha_deltav` (termina en `EDITORTEST FALLIDO: ficha de pieza: falta el delta-v propio o aparece una cifra donde no hay propelente`.)
antes: falta la viñeta
despues: - `aviso_texto`: el aviso que dispara la tecla `C` sobre una pieza pintada, tal como queda publicado en la barra de estado. `aviso` es el texto del aviso, `mostrado` que la barra empiece por ese texto, `salto` que lo separe de la ficha con un salto de línea de verdad y `no_barra` que el texto publicado no traiga ni una barra invertida ni un acento grave. Entra en el veredicto del autotest: con el separador escrito en otro lenguaje, `--editor-test` cierra con `EDITORTEST FALLIDO: aviso: la barra no pone el aviso en su propia linea con un salto de verdad`.
comando: dotnet build Ors.slnx -t:Rebuild; Godot --headless --quit-after 200000 --path game res://Scenes/Editor.tscn -- --editor-test
`

El texto de los avisos no cambió y las cifras de las suites tampoco: `dotnet test`
seguía en 1078 al escribirse este fragmento y la verificación de escena sigue en 27.

estado: consumido en PRUEBAS.md:326 y:432. Revisado en el ítem 575 (1/12/2026): las dos
puntas siguen aplicadas y la corrida de hoy las reproduce (`EDITORTEST medidas_pantalla...
entra=True`, `EDITORTEST aviso_texto aviso="Color de la pieza: #3A6EBE." mostrado=True
salto=True no_barra=True ok=True`). La cifra de `dotnet test` de este fragmento quedó
vencida por el 572: hoy el runner informa `Total: 1080`.
