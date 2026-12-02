# 544 — rotulo `Aplicado:` y barra de la paleta

Defectos V3 y V4 de `analisis/C08-VENTANA-RESULTADO.md`, medidos con ventana real.
Las dos lineas de escena cambiaron de forma; los documentos se actualizan aparte.

## Fragmentos para PRUEBAS.md

archivo: PRUEBAS.md
donde: fila de `--menu-test` en la tabla de banderas (hoy linea 321), despues de la entrada `MENUTEST ajustes...`
estado: consumido; el `antes:` sin `MENUTEST ajustes_video` ya no existe en el documento y el `despues:` esta aplicado en la linea 321
antes: volumen_ok/calor_ok/warp_ok/silencio_ok/video_ok/alto_ok`, `MENUTEST dificultad
despues: volumen_ok/calor_ok/warp_ok/silencio_ok/video_ok/alto_ok`, `MENUTEST ajustes_video rotulo="<Aplicado: modo ancho>x<alto>" real="<modo real> <ancho>x<alto>" coincide=<bool> refresco=<bool> ok=<bool>`, `MENUTEST dificultad
comando: Godot --headless --path game -- --menu-test

archivo: PRUEBAS.md
donde: fila de `--editor-test` en la tabla de banderas (hoy linea 324), entrada `EDITORTEST medidas_pantalla`
estado: consumido; el `antes:` sin `separacion` ya no existe en el documento y el `despues:` con `separacion=<px> primera="<pieza>"` esta aplicado en la linea 324
antes: EDITORTEST medidas_pantalla paleta_ancho=<n>/<viewport> paleta_alto=<n>/<viewport> paleta_margen=<px> status_ancho=<n>/<viewport> status_alto=<n>/<viewport> status_margen=<px> entra=<bool>
despues: EDITORTEST medidas_pantalla paleta_ancho=<n>/<viewport> paleta_alto=<n>/<viewport> paleta_margen=<px> status_ancho=<n>/<viewport> status_alto=<n>/<viewport> status_margen=<px> separacion=<px> primera="<pieza>" pieza_ancho=<n> pieza_alto=<n> barra_alto=<n> barra_visible=<bool> tapadas=<n> pieza_dentro=<bool> entra=<bool>
comando: Godot --headless --path game Scenes/Editor.tscn -- --editor-test

## Lo que miden

- `MENUTEST ajustes_video`: la linea `Aplicado:` contra `GameFlow.ActualVideo` en el
  momento de leerla (`coincide`) y despues de que la ventana avise un tamano nuevo
  (`refresco`). Rojo antes del arreglo con el literal del defecto,
  `rotulo="Aplicado: Windowed 1280x720" real="Minimized 0x0" coincide=True refresco=False`.
- `EDITORTEST medidas_pantalla`: suma la primera pieza de la paleta, el alto de la barra
  horizontal, cuantas piezas quedan tapadas por ella y el aire entre la paleta y la
  barra de estado. Rojo antes del arreglo, `barra_visible=True tapadas=1 pieza_dentro=False`.

Ninguna tolerancia existente se movio: `entra`, `margen >= 8`, los tres deslizadores, el
paracaidas, la pantalla completa, la resolucion guardada y las filas de teclas siguen
con la misma regla y en verde.
