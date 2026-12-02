# 467 — la semilla prometida llega a la partida nueva y al sistema propio

Dos defectos del mismo aviso: `TakeTerrainSeed` se gastaba al Continuar
(`Main.cs:142` antes de esta unidad) y el sistema propio se construia desde el
archivo sin mirar el `WorldSettings`.

## Decision sobre el sistema propio

El archivo manda sobre la geometria y la semilla si llega al terreno.

Razon: el `sistema.json` declara radios, orbitas, atmosferas y relieve maximo,
asi que escalarlos con el preset de dificultad contradiria los numeros que
escribio el jugador y dejaria `MaxTerrainHeight` por debajo del terreno que
genera `SolarSystem.GetTerrain` (que deriva la altura del radio ya escalado). La
semilla no la declara el archivo —el relieve se genera, no se escribe—, asi que
es el ajuste del mundo que si lo alcanza. Por eso la pantalla de dificultad
avisa, cuando hay `sistema.json`, que manda el archivo y que la dificultad no
escala el mundo; el aviso de la semilla queda como estaba porque ahora es cierto.

## Mediciones

Rojo (misma escena, antes del arreglo; las dos lineas nuevas):

`text
MENUTEST semilla_continuar continuar=4242 conservada=False nueva=0 aplicada=False otra=0 gastada=True alturas_distintas=0/360 ok=False
MENUTEST semilla_sistema archivo=ok semilla=0 dificultad=Normal alturas_distintas=0/360 como_fabrica=360/360 radio=314970/314970 aviso=True ok=False
MENUTEST pantallas FALLIDO
MENUTEST FALLIDO
`

Verde (misma escena, misma corrida):

`text
MENUTEST semilla_continuar continuar=0 conservada=True nueva=4242 aplicada=True otra=0 gastada=True alturas_distintas=360/360 ok=True
MENUTEST semilla_sistema archivo=ok semilla=4242 dificultad=Normal alturas_distintas=360/360 como_fabrica=360/360 radio=314970/314970 aviso=True ok=True
MENUTEST pantallas OK
MENUTEST OK
`

El resto de las lineas de `--menu-test` quedaron byte a byte iguales. Las cifras
del nucleo no cambian: la prueba es de escena y `dotnet test` da 966 casos antes
y despues.

## Fragmento de documentacion

`text
archivo: PRUEBAS.md
donde: tabla de banderas, fila de `--menu-test` (linea 292), al final de la lista de lineas
antes: `MENUTEST pantallas OK` |
despues: `MENUTEST semilla_continuar continuar=<n> conservada=<bool> nueva=<n> aplicada=<bool> otra=<n> gastada=<bool> alturas_distintas=<n>/360 ok=<bool>`, `MENUTEST semilla_sistema archivo=<aviso|ok> semilla=<n> dificultad=<nivel> alturas_distintas=<n>/360 como_fabrica=<n>/360 radio=<m>/<m> aviso=<bool> ok=<bool>`, `MENUTEST pantallas OK` |
comando: Godot --headless --path game -- --menu-test
nota: la fila vigente tampoco lista `MENUTEST semilla campo=...` (item 440); se puede agregar en la misma pasada.
`
