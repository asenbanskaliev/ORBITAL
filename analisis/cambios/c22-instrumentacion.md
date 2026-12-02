archivo: PRUEBAS.md
donde: tabla «Cada autotest imprime una o más líneas…» (`PRUEBAS.md:380-407`), después de la fila de `--click-test`
antes: falta la fila
despues: | `--c22-test` | `C22TEST p5 listo=<bool> acelerador=<n>-><n>-><n> eje=<n>/<n> giro_a=<n> eje_a=<n> giro_d=<n> eje_d=<n> suelto=<bool> ok=<bool>`, `C22TEST p9 antes=<bool> pasos=<n> pasos_disco=<n> archivo=<bool> partida=<bool> aviso_guarda=<bool> ok=<bool>`, `C22TEST n8 amerizar modo=<modo> premio=<n> esperado=<n> saldo=<n> misiones=<n> impacto=<n> ok=<bool>`, `C22TEST n12 guardar=<bool> cargar=<bool> naves=<n> premio1=<n> saldo1=<n> premio2=<n> saldo2=<n> vuelve_a_cobrar=<bool> ok=<bool>`, y el cierre `C22TEST OK`/`C22TEST FALLIDO` |
despues: | `--c22-drop-test` | `C22TEST n13 cerrar premio=<n> saldo=<n> pasos_memoria=<n> desafios=<bool> partida=<bool> carrera=<bool> saldo_disco=<n> ok=<bool>`, y el cierre `C22TEST cierre OK`/`C22TEST cierre FALLIDO` |
despues: | `--c22-reopen-test` | `C22TEST n13 reabrir pasos=<n> desafios=<bool> saldo=<n> esperado=<n> misiones=<n> partida=<bool> perdido=<bool> conservado=<bool> ok=<bool>`, y el cierre `C22TEST reabrir OK`/`C22TEST reabrir FALLIDO` |
comando: `& $godot --headless --path <worktree>\game res://Scenes/Main.tscn --quit-after 200000 -- --c22-test` (ídem `--c22-drop-test` y `--c22-reopen-test`), con un `APPDATA` propio y borrado al terminar; `--c22-drop-test` y `--c22-reopen-test` comparten el mismo `APPDATA` porque el requisito es cerrar sin `F5` y reabrir

nota: las tres banderas todavía no están en la lista de `tools/verify.ps1`
(`$autotests` / `$escenasExplicitas`), así que la puerta no las ejecuta: la
superficie de la unidad que las agregó no incluía `tools/`. La cuenta de escenas
del resumen no cambia.
