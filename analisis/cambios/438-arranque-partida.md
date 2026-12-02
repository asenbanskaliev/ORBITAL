# 438 — arranque de partida nueva y de flota

Fragmento pendiente de aplicar por el padre al cerrar la tanda.

`text
archivo: PRUEBAS.md
donde: fila de `--save-test` en la tabla de banderas (linea 309)
antes: | `--save-test` | `SAVETEST 1 vigente..., `SAVETEST 2 roto..., `SAVETEST 3 vuelo..., `SAVETEST 4 tabla..., `SAVETEST 5 danado..., `SAVETEST 6 tutorial nuevo/guardado/releido/sin_bloque/ok`, y el cierre `SAVETEST OK`/`SAVETEST FALLIDO` |
despues: | `--save-test` | `SAVETEST 1 vigente..., `SAVETEST 2 roto..., `SAVETEST 3 vuelo..., `SAVETEST 4 tabla..., `SAVETEST 5 danado..., `SAVETEST 6 tutorial nuevo/guardado/releido/sin_bloque/ok`, `SAVETEST 7 arranque nueva=<dificultad>/<semilla> continuar=<dificultad>/<semilla> tutorial_nueva=<n> tutorial_continuar=<bool> ok=<bool>`, y el cierre `SAVETEST OK`/`SAVETEST FALLIDO` |
comando: Godot --headless --path game -- --save-test
`

`text
archivo: PRUEBAS.md
donde: fila de `--fleet-test` en la tabla de banderas (linea 312)
antes:... `FLEETTEST 5 mando empuje/giro/traccion/traslado/copia_sin_cambios/ok`, `FLEETTEST 6 mapa naves=<n>/<n> activa=<n> tenues=<n> separadas=<bool> ok=<bool>`, y el cierre `FLEETTEST OK`/`FLEETTEST FALLIDO` |
despues:... `FLEETTEST 5 mando empuje/giro/traccion/traslado/copia_sin_cambios/ok`, `FLEETTEST 5b continuar naves=<n> piezas=<n> individual=<n>/<n> archivo_borrado=<bool> ok=<bool>`, `FLEETTEST 6 mapa naves=<n>/<n> activa=<n> tenues=<n> separadas=<bool> ok=<bool>`, y el cierre `FLEETTEST OK`/`FLEETTEST FALLIDO` |
comando: Godot --headless --path game -- --fleet-test
`

`text
archivo: PRUEBAS.md
donde: fila de Rendimiento de la tabla de fuentes (linea 545), que repite la lista de `--fleet-test`
antes:... `FLEETTEST 5 mando empuje/giro/traccion/traslado/copia_sin_cambios/ok`, `FLEETTEST 6 mapa naves=<n>/<n> activa=<n> tenues=<n> separadas=<bool> ok=<bool>`, y el cierre `FLEETTEST OK`/`FLEETTEST FALLIDO` |
despues:... `FLEETTEST 5 mando empuje/giro/traccion/traslado/copia_sin_cambios/ok`, `FLEETTEST 5b continuar naves=<n> piezas=<n> individual=<n>/<n> archivo_borrado=<bool> ok=<bool>`, `FLEETTEST 6 mapa naves=<n>/<n> activa=<n> tenues=<n> separadas=<bool> ok=<bool>`, y el cierre `FLEETTEST OK`/`FLEETTEST FALLIDO` |
comando: Godot --headless --path game -- --fleet-test
`
