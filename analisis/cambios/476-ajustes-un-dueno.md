# Unidad 476 — los ajustes son un solo objeto y la fila se mide por su comportamiento

Cierra los hallazgos 7 y 9 de `analisis/REVISION-466.md`.

## 7. El panel editaba una copia

`SettingsPanel._Ready` tomaba `GameFlow.Settings.Clamped` —una copia— y
`GameFlow.SaveSettings` guardaba `settings.Clamped` en el campo estatico, es
decir **reemplazaba la instancia global por otra nueva en cada guardado**. A
partir del primer guardado del panel habia dos objetos: el panel escribia el
suyo y el juego leia y escribia el nuevo. Cualquier cambio de otro dueno entre
medio —la tecla de silencio (`GameFlow.ToggleMute`), el selector de dificultad—
desaparecia con el guardado siguiente del panel, porque el panel volcaba su
copia entera.

Mecanismo: `GameFlow.Settings` es una sola instancia durante todo el arranque y
`SaveSettings` **copia los valores recortados encima** (`GameSettings.CopyFrom`)
en vez de reemplazarla. El panel pasa a editar `GameFlow.Settings` directo.
`CopyFrom` es la unica lista de campos de `GameSettings`: `Clamped` la usa para
armar su copia y despues solo aplica las validaciones, asi que un campo nuevo
viaja solo y `ajustes.json` no cambia de formato.

El panel **no necesita** trabajar sobre una copia: no tiene boton de cancelar y
cada control llama a `Apply` + `Persist` al moverse, asi que no existe un estado
sin confirmar que una copia fuera a proteger. Los valores estan en rango porque
las dos puertas —`GameSettingsStore.Load` y `SaveSettings`— pasan por `Clamped`.

## 9. La prueba del texto medía la fuente

`TextosConUnSoloDuenoTests.cs:112-116` leia `SettingsPanel.cs` y exigia la
llamada literal `Localization.Get("settings.parachute")`: un refactor inocente
se ponia rojo, y una fila con un literal en la etiqueta y esa llamada viva en
otro lado del archivo pasaba verde.

La prueba de fuente se reemplazo por una de comportamiento:
`MENUTEST ajustes_fila` monta el panel, lee **la etiqueta del control**, cambia
de idioma y la vuelve a leer. Las dos lecturas se comparan con la tabla activa
en ese momento y se exige que los dos textos de la tabla sean distintos. La
prueba del nucleo conserva sus comprobaciones de tabla (la clave existe, se
traduce, no lleva acentos) y nombra la linea de escena como la que mide la
pantalla.

## Fragmento para PRUEBAS.md

`text
archivo: PRUEBAS.md
donde: tabla de banderas, fila de `--menu-test` (linea 292), antes de `MENUTEST geometria`
antes: `MENUTEST geometria ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px> entra=<bool>`
despues: `MENUTEST ajustes_fila idioma_antes=<idioma> idioma_despues=<idioma> etiqueta_antes="<texto>" tabla_antes="<texto>" etiqueta_despues="<texto>" tabla_despues="<texto>" ok=<bool>`, `MENUTEST ajustes_dueno mismo_objeto=<bool> tecla=<bool> silencio=<bool> bus=<bool> paracaidas=<n>/<n> volumen=<n>/<n> sobrevive=<bool> guardado=<bool> ok=<bool>`, `MENUTEST geometria ancho=<n>/<viewport> alto=<n>/<viewport> margen=<px> entra=<bool>`
comando: Godot --headless --path game -- --menu-test
`

Nota para el padre: la fila 292 de este worktree todavia no lleva
`MENUTEST ajustes_abrir` de la unidad 464; los dos fragmentos se suman sin
conflicto (este agrega sus dos lineas antes de `MENUTEST geometria`).

La fila `Casos y suites` (`PRUEBAS.md:23` y `:539`) dice 977 y en este worktree
la suite mide 981. Esta unidad **no cambia el total**: el conteo de atributos
(930 `[Fact]` + 51 `[InlineData]` de 8 `[Theory]`) y `dotnet test` dan 981 antes
y despues. El 982 del encargo corresponde al arbol principal, con la unidad que
falta en este worktree.

## Mediciones de esta unidad

Rojo, prueba nueva con el panel sin tocar (`--menu-test`, codigo 1):

`text
MENUTEST ajustes_dueno mismo_objeto=False tecla=True silencio=False bus=False paracaidas=1,45 volumen=0,33 sobrevive=False guardado=False ok=False
`

Verde, con un solo objeto (`--menu-test`, codigo 0):

`text
MENUTEST ajustes_dueno mismo_objeto=True tecla=True silencio=True bus=True paracaidas=1,45 volumen=0,33 sobrevive=True guardado=True ok=True
`

La etiqueta, en los dos idiomas (`--menu-test`, codigo 0):

`text
MENUTEST ajustes_fila idioma_antes=Spanish idioma_despues=English etiqueta_antes="Dificultad de paracaidas" tabla_antes="Dificultad de paracaidas" etiqueta_despues="Parachute difficulty" tabla_despues="Parachute difficulty" ok=True
`

Mutacion de la prueba nueva de la etiqueta (fila con el texto literal y sin
registrar en `_texts`, `--menu-test`, codigo 1):

`text
MENUTEST ajustes_fila idioma_antes=English idioma_despues=Spanish etiqueta_antes="Dificultad de paracaidas" tabla_antes="Parachute difficulty" etiqueta_despues="Dificultad de paracaidas" tabla_despues="Dificultad de paracaidas" ok=False
`

Diferencial de lo existente: las lineas `MENUTEST ajustes`, `idioma`,
`ajustes_abrir`, `teclas`, `dificultad`, `silencio`, `semilla*` y `geometria`
salen identicas antes y despues del cambio; solo cambian `ajustes_dueno`
(rojo a verde) y el veredicto `MENUTEST pantallas`.
