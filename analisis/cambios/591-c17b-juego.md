# 591 · C17-b — fragmentos para `PRUEBAS.md`

Esta unidad aplica los seis fragmentos de `analisis/cambios/589-c17-p0.md` en
`game/` y agrega las lineas que los miden. Los documentos no se editan aca: el
padre aplica estos fragmentos en la pasada unica del cierre.

## 1. `--save-test` — el caso nuevo de la puerta

`text
archivo: PRUEBAS.md
donde: fila de `--save-test` en la tabla de banderas
antes:
`SAVETEST 9 sandbox guardado/cargado/otras_apagadas/v4/piezas/borrado/ok`, y el cierre `SAVETEST OK`/`SAVETEST FALLIDO` |
despues:
`SAVETEST 9 sandbox guardado/cargado/otras_apagadas/v4/piezas/borrado/ok`, `SAVETEST 10a respaldo guardados/individual/respaldo_tras_primero/respaldo_tras_segundo/hash_primero/hash_respaldo/hash_vivo/respaldo_es_el_anterior/vivo_distinto/ok`, `SAVETEST 10b formato sobre/naves/respaldo_individual/una_nave/respaldo_sobre/queda_temporal/borrado/ok`, y el cierre `SAVETEST OK`/`SAVETEST FALLIDO` |
comando: Godot --headless --path game -- --save-test
`

## 2. `--editor-test` — el respaldo de los tres archivos del progreso

`text
archivo: PRUEBAS.md
donde: fila de `--editor-test` en la tabla de banderas
antes:
`EDITORTEST tienda abierta/cerrada/compradas/archivo/releidas/saldo_inicial/gastado/saldo/descontado/registradas/piezas/estado/fondos`
despues:
`EDITORTEST tienda abierta/cerrada/compradas/archivo/releidas/saldo_inicial/gastado/saldo/descontado/registradas/piezas/estado/fondos/respaldos`
comando: Godot --headless --path game res://Scenes/Editor.tscn -- --editor-test
`

`text
archivo: PRUEBAS.md
donde: misma fila de `--editor-test`, entrada de desafios
antes:
`EDITORTEST desafios archivo/pasos/desafio/aviso`
despues:
`EDITORTEST desafios archivo/pasos/desafio/aviso/segundo/cumplido/respaldo_antes/respaldo/respaldo_es_el_anterior/hash_anterior/hash_vivo`
comando: Godot --headless --path game res://Scenes/Editor.tscn -- --editor-test
`

## Lo que la prueba mide

`--save-test` guarda dos veces con `F5` sobre el mismo archivo: el hash del
respaldo es el del primer guardado y el del archivo vivo es otro, y despues
ejerce las dos formas por la misma tabla (una nave, flota de dos, flota de una).
`--editor-test` guarda dos veces `desafios.json` con el escritor del editor y
comprueba el mismo encadenamiento de hashes; la tienda comprueba que la carrera,
las mejoras y los desafios dejan respaldo despues de las compras.

## Lo que no se pudo medir

`Main.SaveCareer` y `Main.SaveChallengeProgress` no se pueden llamar desde una
prueba de escena: son metodos privados de la escena y nada los expone como
`internal static` (a diferencia de `Main.LoadCareerProgress`). Quedan cubiertos
solo por lectura del codigo: los fragmentos 2 y 3 dejan su unica escritura en
`PlayerFile.Write` (`Main.cs:4327` y `Main.cs:4365`).
