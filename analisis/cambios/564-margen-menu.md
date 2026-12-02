# 564 — el margen del menú de pausa se exige, no se imprime

## Fragmentos

`text
archivo: PRUEBAS.md
donde: fila de `--pause-test` en la tabla de banderas
antes: `PAUSATEST medida ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px> entra=<bool>`
despues: `PAUSATEST medida ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px> entra=<bool> ok=<bool>`, `PAUSATEST forzado ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px> entra=<bool> ok=<bool>`
estado: consumido (ítem 571, 1/12/2026); ya estaba aplicado en `PRUEBAS.md:324` antes de esta pasada (las dos líneas llevan `ok=<bool>`), y se verificó contra la fila del documento
`

Sin cifra: no cambia ningún conteo de pruebas ni de escenas.

## Lo que cambió y por qué

El caso del menú (`SelfTest.Pause.cs:184-185` en la referencia) medía
`columnMargin` y lo publicaba, pero el veredicto solo llamaba a `InsideScreen`.
El `558` acababa de exigir el piso en el caso del sandbox
(`columnMargin >= HubRequiredMargin`); el menú quedó atrás y una columna pegada
al borde seguía en verde.

El criterio vive ahora en una sola función, `ColumnFits`
(`SelfTest.Pause.cs:259-261`), que exige `InsideScreen` **y**
`SmallestMargin(...) >= HubRequiredMargin`. La usan los dos casos de esta
familia —el menú y los trucos (`:396`)—. No se escribe un `8` nuevo:
`HubRequiredMargin` (`SelfTest.Hub.cs:51`) es el piso compartido y, al ser
miembro de la misma clase parcial, se lee desde este archivo sin tocar
`SelfTest.Hub.cs`.

El caso del menú suma además una **columna forzada a 4 px de cada borde**
(`EdgeColumn`, `SelfTest.Pause.cs:271-274`) y exige que `ColumnFits` la rechace
(`rejectedEdge`, `:204`). Motivo: el panel real de hoy deja 131 px, así que exigir el
piso y no exigirlo imprimen la misma línea; sin el caso forzado el piso del
menú no tiene prueba que lo sostenga.

## Rojo

Caso forzado agregado y veredicto anterior (`InsideScreen` solo), panel real:

`text
PAUSATEST medida ancho=280/1280 alto=387/720 margen=131 entra=True ok=True
PAUSATEST forzado ancho=1272/1280 alto=712/720 margen=4 entra=True ok=True
PAUSATEST OK
exit=0
`

## Verde

`text
PAUSATEST medida ancho=280/1280 alto=387/720 margen=131 entra=True ok=True
PAUSATEST forzado ancho=1272/1280 alto=712/720 margen=4 entra=False ok=True
PAUSATEST 8 sandbox boton=True casillas=5 estado=True tabla_es=True aviso=True indicador="Combustible infinito, Sin gravedad" indicador_ok=True apagar=True otra_tecla=True esc_cierra=True tabla_en=True alto=379/720 margen=170 entra=True ok=True
PAUSATEST OK
exit=0
`

`ok` es el veredicto del caso completo, igual que en la línea del sandbox. La
columna forzada **no** imprime `ok=False` a propósito: `tools/verify.ps1:150`
marca `FALLIDO` cualquier línea con `ok=False`
(`$patronMarcaFallo = '^\s*[A-Z][A-Z0-9]*TEST\s+(FALLO|FALLIDO)\b|\bok=False\b'`,
aplicado en `Get-EstadoCorrida`, `:560-568`), así que publicar `ok=False` en una
corrida verde deja la puerta en rojo. El rechazo se lee en `entra=False`, y la
demanda viaja en el veredicto del caso: con el piso quitado, `entra` vuelve a
`True` y `ok` cae a `False` (mutación, abajo).

## Mutación

Se quita `&& SmallestMargin(column, viewport) >= HubRequiredMargin` de
`ColumnFits` y se recompila con `-t:Rebuild`:

`text
PAUSATEST medida ancho=280/1280 alto=387/720 margen=131 entra=True ok=False
PAUSATEST forzado ancho=1272/1280 alto=712/720 margen=4 entra=True ok=False
PAUSATEST 8 sandbox boton=True... alto=379/720 margen=170 entra=True ok=True
PAUSATEST FALLIDO
exit=1
`

La columna forzada vuelve a `entra=True`: el piso es la única causa del rojo.
El sandbox sigue en verde con la misma mutación porque su columna real deja
170 px — otro motivo por el que el caso forzado del menú hace falta. Restituido
con `-t:Rebuild`.

## Cierre

`text
Correctas! - Con error: 0, Superado: 1065, Omitido: 0, Total: 1065, Duración: 2 s - Ors.Core.Tests.dll (net8.0)
PAUSATEST OK exit=0
MIXEDTEST OK exit=0
[verde] verificacion COMPLETA en verde: build, suite y 27 verificaciones de escena.
Test-Path game\.godot\mono\temp\bin\Debug\Ors.Game.dll -> True
`
