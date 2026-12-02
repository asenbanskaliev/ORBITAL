# 449 — el arranque lee el mundo de una flota anterior al 439

`Main.WorldForStart` distingue el sobre de flota de la partida individual por la
lista `Vessels` de la raiz. Para un sobre pasa el texto por
`FleetSaveService.FromJson` —que migra al sobre el mundo que la flota vieja
guardaba por nave, item 447— y relee el sobre migrado con
`SaveGameService.ReadWorld`. La partida individual se sigue leyendo con las
mismas dos lineas de antes y la partida nueva sigue en fabrica (438).
`FLEETTEST 5c` cubre el sobre viejo, el sobre actual, un sobre rechazado por el
lector de flota, la partida individual y la partida nueva; `--fleet-test` gana
una linea (5c) y la suite del nucleo no cambia de tamano porque la prueba es de
escena.

`text
archivo: PRUEBAS.md
donde: tabla de banderas (linea 312) y tabla de rendimiento (linea 545), fila de `--fleet-test`
antes: | `--fleet-test` | `FLEETTEST 1 abandono empuje/giro/traccion/traslado/activa/lateral/giro_medido/combustible/caida/ok`, `FLEETTEST 2 relevo segunda/tercera/vuelta/orden/limpieza_sigue/valida/motivo/ok`, `FLEETTEST 3 a pie salida/fuera/empuje/giro/traccion/traslado/campos_limpios/combustible/giro_medido/deriva/apoyada/ok`, `FLEETTEST 4 carga empuje/giro/traccion/traslado/campos_limpios/anterior_limpia/lateral/giro_medido/combustible/caida/ok`, `FLEETTEST 5 mando empuje/giro/traccion/traslado/copia_sin_cambios/ok`, `FLEETTEST 6 mapa naves=<n>/<n> activa=<n> tenues=<n> separadas=<bool> ok=<bool>`, y el cierre `FLEETTEST OK`/`FLEETTEST FALLIDO` |
despues: | `--fleet-test` | `FLEETTEST 1 abandono empuje/giro/traccion/traslado/activa/lateral/giro_medido/combustible/caida/ok`, `FLEETTEST 2 relevo segunda/tercera/vuelta/orden/limpieza_sigue/valida/motivo/ok`, `FLEETTEST 3 a pie salida/fuera/empuje/giro/traccion/traslado/campos_limpios/combustible/giro_medido/deriva/apoyada/ok`, `FLEETTEST 4 carga empuje/giro/traccion/traslado/campos_limpios/anterior_limpia/lateral/giro_medido/combustible/caida/ok`, `FLEETTEST 5 mando empuje/giro/traccion/traslado/copia_sin_cambios/ok`, `FLEETTEST 5c arranque archivo/flota/sobre/version_futura/individual/nueva/archivo_borrado/ok`, `FLEETTEST 6 mapa naves=<n>/<n> activa=<n> tenues=<n> separadas=<bool> ok=<bool>`, y el cierre `FLEETTEST OK`/`FLEETTEST FALLIDO` |
comando: Godot --headless --path game -- --fleet-test
`

Pendiente: la fila vigente no lista `FLEETTEST 5b continuar` ni
`FLEETTEST 7 sistema`; este fragmento tampoco los agrega para no mezclar dos
unidades. El padre decide si se completa en la misma pasada.
