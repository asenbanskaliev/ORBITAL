# 558 — el margen del sandbox se exige, no se imprime

## Fragmentos

Ninguno. La línea `PAUSATEST 8 sandbox... margen=<px> entra=<bool> ok=<bool>`
(`PRUEBAS.md:322`) no cambia de forma: lo que cambia es qué significa
`entra=<bool>` y `ok=<bool>`, que ya se documentan como veredicto.

## Lo que cambió y por qué

Hallazgo #2 de `analisis/REVISION-553.md`. El caso del sandbox calculaba
`columnMargin` y lo publicaba en la línea, pero el veredicto solo llamaba a
`InsideScreen`; una columna pegada al borde seguía en `entra=True ok=True`. El
hub (`SelfTest.Hub.cs:225`) y los ajustes (`SelfTest.Screens.cs:382-384`) sí
exigen el piso de 8 px.

La condición del sandbox ahora es
`InsideScreen(columnRect, viewport) && columnMargin >= HubRequiredMargin`
(`SelfTest.Pause.cs:345`). No se escribe un `8` nuevo: `HubRequiredMargin`
(`SelfTest.Hub.cs:47`) ya es el piso compartido de las familias y, al ser
miembro de la misma clase parcial, se lee desde este archivo sin tocar
`SelfTest.Hub.cs`. La constante de los ajustes (`SelfTest.Screens.cs:375`) es
local a su caso y no se replica.

## Rojo

Con el margen forzado a 4 px (ventana de `columnRect.Size + 8`, columna a 4 px
de cada borde) y el veredicto anterior:

`text
PAUSATEST 8 sandbox... alto=379/720 margen=4 entra=True ok=True
PAUSATEST OK
SALIDA=0
`

El mismo caso forzado, con el piso:

`text
PAUSATEST 8 sandbox... alto=379/720 margen=4 entra=False ok=False
PAUSATEST FALLIDO
SALIDA=1
`

## Verde

Con el panel real y el piso:

`text
PAUSATEST 8 sandbox boton=True casillas=5 estado=True tabla_es=True aviso=True indicador="Combustible infinito, Sin gravedad" indicador_ok=True apagar=True otra_tecla=True esc_cierra=True tabla_en=True alto=379/720 margen=170 entra=True ok=True
PAUSATEST OK
SALIDA=0
`

## Mutación

Se quita `&& columnMargin >= HubRequiredMargin` con el caso forzado en su
lugar: vuelve a `margen=4 entra=True ok=True` y a `PAUSATEST OK`, salida 0. El
piso es la única causa del rojo. Restituido con `-t:Rebuild`.

## Cierre

`text
Correctas! - Con error: 0, Superado: 1065, Omitido: 0, Total: 1065, Duración: 1 s - Ors.Core.Tests.dll (net8.0)
HUBTEST medida ancho=1200/1280 alto=648/720 margen=24 entra=True
HUBTEST OK
MIXEDTEST OK
[verde] verificacion COMPLETA en verde: build, suite y 27 verificaciones de escena.
Test-Path game\.godot\mono\temp\bin\Debug\Ors.Game.dll -> True
`
