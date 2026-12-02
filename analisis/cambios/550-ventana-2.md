# 550 — segunda pasada de C08 en ventana

Ítem 550, 01/12/2026, sobre `<repo>-worktrees\ors-ventana-c08-2`. Esta unidad
no cambió código: midió en ventana real las filas que la primera pasada (ítem 534)
dejó parciales o sin ejecutar y actualizó `analisis/C08-VENTANA-RESULTADO.md`.

## Qué cambió respecto de la primera pasada

| Fila | Antes (534) | Ahora (550) | Cómo se montó |
|---|---|---|---|
| V8 | parcial | **fallido** | `partida.json` con tres naves apoyadas en tres tramos secos (ángulos −3,05, 0,52 y 2,22) |
| V10 | parcial | **aprobado** | `desafios.json` con los tres desafíos cumplidos y descenso con paracaídas sobre el mar |
| V11 | parcial | **aprobado** | nave con `parachute_2x1` sembrada en el aire; Alt+clic real sobre la pieza |
| V15 | parcial | **aprobado** | dos tanques con `CustomColor` propio, uno en vuelo y uno amerizado en agua de 325 m |
| V16 | no ejecutado | **aprobado** | `sistema.json` con `Luna` y `Tierra` renombradas a 97 y 62 caracteres y nave de 83 |

## Datos sembrados y restaurados

Carpeta de usuario `%APPDATA%\Godot\app_userdata\Orbital Rocket Simulator\`.

- `ajustes.json` estaba en `Fullscreen true 1920x1080` (lo dejó `--menu-test`). Se
  pasó a `Fullscreen false 1280x720` y `UiLanguage 0` para medir. Restaurado byte
  a byte: SHA256 `1209D06B3CD60F79D28E43F02CDE490CB1FB8513EBBF374454690F2104184C91`,
  idéntico al original y a la copia `%TEMP%\opencode\c08-2\ajustes.original.json`.
- `partida.json`, `desafios.json`, `carrera.json` y `sistema.json` no existían; los
  cuatro los creó esta sesión (los tres primeros los escribió la unidad, el
  `carrera.json` lo escribió la escena al acreditar el premio) y se apartaron a
  `%TEMP%\opencode\c08-2\apartado-*.json`. La carpeta quedó con `ajustes.json`,
  `logs\` y `shader_cache\`. A las 11:20:55, con los procesos de esta unidad ya
  cerrados, apareció un `carrera.json` nuevo (`Funds 1398`, 194 bytes) escrito por
  la unidad `ors-datos-ingles`: corre headless sobre la **misma** carpeta de
  usuario, porque el nombre de proyecto Godot es el mismo para los dos worktrees.
  No se tocó porque no es de esta unidad.
- Procesos de Godot de esta unidad al cerrar: **0**. Quedaron dos procesos vivos de
  otra unidad (`--headless --path <repo>-worktrees\ors-datos-ingles\game
  --editor-test`, creados 11:14:41), que no se tocaron.

## Capturas

`%TEMP%\opencode\c08-2\shots\` (fuera del árbol, no se commitean):
`a-menu.png`, `s2400-paracaidas.png`, `s2400-descenso.png`, `s2400-amerizaje.png`,
`s2400-editor-fondos.png`, `b-mar-color.png`, `b-mar-bajo.png`, `c-destino-largo.png`,
`c-vuelo-largos.png`, `f-mapa-flota.png`.

## Fragmento para `C08-VERIFICACION-VISUAL.md`

Reemplaza al fragmento que dejó el ítem 534 para la misma viñeta.

`text
archivo: analisis/C08-VERIFICACION-VISUAL.md
donde: sección 5 "Recuento", última viñeta
antes: - **0 filas verificadas en ventana**: no existe todavía la corrida que produce la tabla de §3.4.
despues: - **16 filas respondidas en ventana** el 01/12/2026, en dos pasadas (ítems 534 y 550): 12 aprobadas (V1, V2, V5, V6, V7, V9, V10, V11, V12, V14, V15, V16) y 4 fallidas (V3, V4, V8, V13). Ninguna queda parcial ni sin ejecutar. El detalle está en `analisis/C08-VENTANA-RESULTADO.md`.
comando: godot --path game --quit-after 200000 (ventana, sin --headless)
`

## Defecto nuevo que esta pasada dejó con literal

**La velocidad de impacto cuenta la co-rotación del cuerpo.** `FlightSimulator.cs:773`
usa `impactSpeed = _rigidBody.Velocity.Magnitude`, que en la Tierra incluye los
46,03 m/s de la rotación (período 43200 s, radio 316472 m). Un descenso vertical de
10 m/s se juzga a 47 m/s:

`text
Descenso: 10 m/s   terminal 10 m/s   casi terminal
Velocidad 47 m/s  (vertical -10  horizontal 46)
IMPACTO A 47 m/s: la nave se destruyo
`

Sobre agua el multiplicador de impacto (3×) evitó la destrucción y el premio de
carrera se pudo cobrar, pero el golpe arrancó motor y tanque: la masa pasó de
`9,90 t` a `4,40 t`. Queda como defecto 13 del informe.
