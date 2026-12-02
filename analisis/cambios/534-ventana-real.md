# 534 — lo que la ventana real invalidó del documento de preparación

Item 534. La corrida con ventana del 01/12/2026 dejó la tabla V1–V16 en
`analisis/C08-VENTANA-RESULTADO.md`. Estos bloques son para
`analisis/C08-VERIFICACION-VISUAL.md`, que quedó vencido en cinco puntos: dos
hallazgos que ya están cerrados, un alcance que ya no es cierto, un hallazgo más
ancho de lo que dice y una cifra de cierre que ya no es cero.

`text
archivo: analisis/C08-VERIFICACION-VISUAL.md
donde: tabla de la sección 0, fila de R1
antes: | R1, el aviso del HUD se dibuja encima de la telemetría | **Abierto** | `Hud.cs:124` (y=168 fijo) contra `HUDTEST... alto=321/720` (`UI-433.md:34`) |
despues: | R1, el aviso del HUD se dibuja encima de la telemetría | **Cerrado en ventana**: con 9 líneas de telemetría el aviso cae en y=301, debajo de la última línea, sin tocarla (1280x720) | `analisis/C08-VENTANA-RESULTADO.md` V5, captura `v5-vuelo-ra.png` |
comando: godot --path game --quit-after 200000 (ventana, sin --headless)
`

`text
archivo: analisis/C08-VERIFICACION-VISUAL.md
donde: tabla de la sección 0, fila de R3
antes: | R3, el aviso del menú se dibuja encima de dos botones | **Abierto** | `Menu.cs:135` (0,42·720+190 = 492) contra la columna `Menu.cs:96-105` y el botón de 44 px (`Menu.cs:223`) |
despues: | R3, el aviso del menú se dibuja encima de dos botones | **Cerrado**: el aviso arranca 16 px debajo de la columna (`Menu.cs:146-158`); en ventana queda en y=549 y `Salir` termina en y=521 | `analisis/C08-VENTANA-RESULTADO.md` V1, captura `v1-menu-aviso.png` |
comando: godot --path game --quit-after 200000 (ventana, sin --headless)
`

`text
archivo: analisis/C08-VERIFICACION-VISUAL.md
donde: tabla de la sección 0, fila de R6
antes: | R6, literales de `Main` fuera de la tabla | **Abierto** | `Main.cs:3117`, `Main.cs:3440` |
despues: | R6, literales de `Main` fuera de la tabla | **Abierto y más ancho**: además de `Main.cs:3117` y `Main.cs:3440` (`Vista del sistema`, `Audio activado`/`Audio silenciado`), con la interfaz en inglés quedan en castellano `Tripulacion 1/1 a bordo`, `Desafio Alcanzar 10 km: Ascender a 5 km sobre el terreno.`, `Tutorial 2/4: Ascenso - Asciende por encima de los 1000 m de altura.`, el aviso `Despegue — listo.` y la línea de estado de la pausa `Altura 1505 m velocidad 0 m/s sin orbita` | `analisis/C08-VENTANA-RESULTADO.md` V13, capturas `v13-hud-en.png`, `v13-f2-en.png`, `v13-v-en.png`, `v13-pausa-en.png` |
comando: godot --path game --quit-after 200000 (ventana, sin --headless)
`

`text
archivo: analisis/C08-VERIFICACION-VISUAL.md
donde: tabla de la sección 2, fila V8, columna "Sólo visible en ventana"
antes: Que las marcas se vean, con su color y tamaño. No hay etiquetas de nombre: el renderer no llama `DrawString` en ningún punto (`WorldRenderer.cs`), y las etiquetas del mapa son una decisión de alcance de C04 (`COLA-UNIDADES.md:280`), no un defecto de C08
despues: Que las marcas se vean, con su color y tamaño. Las etiquetas de nombre **sí existen** (`WorldRenderer.DrawMapLabels`, item 530) y se ven en ventana: `Nave` sobre la marca y `Tierra` junto al disco. El corrimiento por solape evita otras etiquetas pero no el HUD: con `Tab`, `Luna` quedó en la esquina (0,0), cortada por el borde superior y encima de la telemetría. El disco del mapa llega hasta x≈430 y se mete bajo las tres últimas líneas de telemetría, que se leen sólo por el contorno negro
comando: godot --path game --quit-after 200000 (ventana, sin --headless)
`

`text
archivo: analisis/C08-VERIFICACION-VISUAL.md
donde: sección 5 "Recuento", última viñeta
antes: - **0 filas verificadas en ventana**: no existe todavía la corrida que produce la tabla de §3.4.
despues: - **16 filas respondidas en ventana** el 01/12/2026: 8 aprobadas (V1, V2, V5, V6, V7, V9, V12, V14), 3 fallidas (V3, V4, V13), 4 parciales (V8, V10, V11, V15) y 1 no ejecutada (V16). El detalle está en `analisis/C08-VENTANA-RESULTADO.md`.
comando: godot --path game --quit-after 200000 (ventana, sin --headless)
`

Nota para el padre: V12 se aprueba con una salvedad escrita: `M`, `P`, `T`, `coma`
y `R` cambian de estado sin emitir aviso, y las otras diez teclas del paso 8
(`F2`, `V`, `Tab`, `N`, `Q`, `F5`, `F9`, `F4`, `E`, `Esc`) sí produjeron su aviso
literal con el teclado real. Si el criterio exige aviso en las quince, V12 pasa a
parcial y el recuento queda 7 / 3 / 5 / 1.
