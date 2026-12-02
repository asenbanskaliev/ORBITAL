# Item 426 — la barra y los avisos del editor en ingles

La barra de estado, el aviso de validez, los avisos del lanzamiento y del
diseno y el titulo de la paleta pasaron a la tabla (`editor.*`) y `--editor-test`
gana la familia `ingles_editor`. Estos son los fragmentos para el padre.

`text
archivo: PRUEBAS.md
donde: fila de `--editor-test` en la tabla de banderas (linea 294), al final de la fila
antes: `EDITORTEST vuelo estructura/sin_motor/sin_combustible/ambas/volable/lanzable/aviso_sin_motor` |
despues: `EDITORTEST vuelo estructura/sin_motor/sin_combustible/ambas/volable/lanzable/aviso_sin_motor`, `EDITORTEST ingles_editor medidas/restan_espanol/faltan_ingles/restaurado_espanol/ok` y `EDITORTEST ingles_editor barra="<linea de estado en ingles>"` |
comando: Godot --headless --path game res://Scenes/Editor.tscn -- --editor-test
`

`text
archivo: PRUEBAS.md
donde: viñeta de `ficha_deltav` en «Qué cuenta cada campo de `--editor-test`» (termina en la linea 395), se agrega la viñeta de `ingles_editor` justo despues
antes: (falta la viñeta)
despues: - `ingles_editor`: la barra y los avisos con el idioma en ingles (ítem 426). Se mide la misma pantalla en español, en inglés y otra vez en español: la tercera tiene que ser igual a la primera, que es el texto que el jugador ya leía. `medidas` cuenta los textos comparados (la barra, el título de la paleta, los tres avisos de lanzamiento —listo, motor líquido seco, sin motor ni combustible— y los tres del diseño —guardado, cargado y sin diseño—). `restan_espanol=ninguna` exige que ninguno de los literales castellanos del bloque (`PIEZAS`, `rotacion`, `simetria`, `desbloqueada`, `familia:`, `delta-v propio`, `sin carga`, `Fondos:`, `Mejoras:`, `ninguna comprada`, `Tutorial de construccion`, `piezas`, `masa`, `etapas`, `ESTRUCTURA`, `Listo para lanzar`, `No vuela`, `combustible`, `Clic izquierdo`, `Diseno guardado`, `Todavia no hay ningun diseno`,...) quede en el texto medido, y `faltan_ingles=ninguna` que esté el arranque en inglés de cada clave `editor.*`, leído de la tabla con el idioma ya en inglés y no de una lista escrita a mano. No entran los nombres de las piezas ni los pasos del tutorial: son datos del catálogo y del núcleo y se escriben igual en los dos idiomas. Tampoco los motivos del núcleo (`CareerRules`, `StructureReport`) ni el panel de la tienda de mejoras, que tienen su propio bloque. La barra medida se imprime en la segunda línea, con los saltos de línea escritos como ` / `.
comando: Godot --headless --path game res://Scenes/Editor.tscn -- --editor-test
`

`text
archivo: ESTADO.md
donde: viñeta «Editor» del mapa de suites (linea 54)
antes: - **Editor**: catálogo, paleta, diseños, tienda y tutorial — `--editor-test`.
despues: - **Editor**: catálogo, paleta, diseños, tienda, tutorial y la barra en los dos idiomas — `--editor-test`.
comando: Godot --headless --path game res://Scenes/Editor.tscn -- --editor-test
`
