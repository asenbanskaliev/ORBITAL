# Item 506 — el despacho de las teclas fijas se recorre

`text
archivo: PRUEBAS.md
donde: viñeta «Franja de controles» de «Qué vigila `--hud-test`» (línea 455)
antes: y exige que ambos entren, que el bloque de EVA aparezca solo con el tripulante afuera y que no falte ninguna tecla.
despues: y exige que ambos entren, que el bloque de EVA aparezca solo con el tripulante afuera y que no falte ninguna tecla de las que enumera `KeyBindings.Fixed.All` —la lista derivada de las constantes, que también alimenta `KeyBindings.Reserved`— ni que ninguna quede sin despacho: `Main.FixedNamesWithoutDispatch` tiene que devolver vacío, e imprime en `despacho=` el nombre del rol que falte.
comando: Godot --headless --path game --quit-after 200000 -- --hud-test
`

No hay otra fila que corregir: la salida de `--hud-test` con las seis teclas de
fábrica es idéntica byte a byte a la de antes del cambio, y `MIXEDTEST 17`
también.
