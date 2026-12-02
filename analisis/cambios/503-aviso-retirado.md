# 503 — El aviso de la fila movida se retira

Estado: **hecho; suite 1008/1008, `--menu-test` y `--mixed-test` en verde.** El
padre aplica los fragmentos de abajo en una sola pasada.

## El dueno del aviso

El aviso tiene **un solo dueno: la ultima carga**. `KeyMap._moved` lo escribe
`Load` y lo retira `ForgetMoved`, una sola puerta privada por la que pasan los
tres momentos en que el mapa deja de ser el que esa carga dejo:

| puerta | cuando | por que |
| --- | --- | --- |
| `TryBind` (alta) | el jugador reasigna a mano | el mapa ya no es el de la carga |
| `Reset` | el jugador vuelve una accion a fabrica | idem |
| `ResetAll` | el jugador vuelve todo a fabrica | idem |
| `Save` | el jugador guarda el mapa | el archivo pasa a declarar la tabla vigente: no queda ninguna fila que mover |

Razon en una linea: **el aviso describe la diferencia entre el archivo y el
mapa, y las dos salidas la borran — guardar hace `archivo:= mapa` y reasignar
reemplaza el mapa por otro**, asi que retirarlo en las dos es la misma regla y
no dos; dejarlo en una sola dejaba viva la mitad del defecto del hallazgo 2.

Un **rechazo no lo retira**: `TryBind` sale antes de tocar el mapa, y el mapa
sigue siendo el de la carga. Es la prueba de que la condicion es el mapa y no la
llamada.

En produccion no se pierde ningun aviso que corresponda: `GameFlow.SaveKeyBindings`
solo lo llaman `BindKey`, `ResetKey` y `ResetAllKeys`, o sea que guardar sin tocar
las teclas no existe. Mientras el mapa no se toque, cada apertura de Ajustes lo
sigue mostrando (`repetido=True`).

`SettingsPanel` no cambio de logica: sigue copiando `KeyMap.Moved` al abrirse y
cualquier otro estado lo reemplaza. Solo se corrigio el comentario, que ya no
puede decir que la pantalla decide cuando vale.

## La prueba de escena

`SelfTest.Screens.CheckKeyMovedNotice` (una sola prueba, la del item) mide los
dos extremos: el aviso que corresponde y su retiro.

| campo | que exige |
| --- | --- |
| `aviso` | carga con `{"Transfer":"Shift","Save":"G"}` y el panel dice `Al cargar las teclas se movio Guardar partida (F5).` |
| `repetido` | segunda apertura sin tocar nada: el aviso sigue |
| `rechazo` | `TryBind(Save, P)` rechazado por reservada deja `Moved.Count == 1` |
| `reasignada` | `TryBind(Save, F3)` aceptado: el panel ya no dice el aviso y dice `Los cambios se guardan solos.` |
| `recargada` | otra carga del mismo archivo vuelve a dejar el aviso (no se retiro de mas) |
| `guardado` | `KeyMap.Save` deja `Moved.Count == 0`, el archivo existe y el panel no repite el aviso |
| `limpio` | cargar un mapa sin filas movidas deja la linea de siempre, sin aviso |

## Rojo observado

Con la prueba nueva y `KeyMap` sin tocar todavia (`reasignada` y `guardado` son
los campos nuevos; los otros cinco ya daban `True`):

`text
MENUTEST teclas_aviso movidas=1 mapa=True aviso=True repetido=True rechazo=True reasignada=False recargada=True guardado=False limpio=True ok=False
MENUTEST pantallas FALLIDO
MENUTEST FALLIDO
exit=1
`

El defecto del hallazgo 2, tal cual: reasignar la accion movida y guardar el
mapa dejaban el aviso vivo.

Segunda mutacion, ya con el codigo nuevo: `ForgetMoved` quitado de `Save`
muerde el campo `guardado` y deja `reasignada` en verde; quitado de `TryBind`
muerde `reasignada` y deja `guardado` en verde. Cada puerta tiene su medida.

`text
# ForgetMoved quitado de Save
MENUTEST teclas_aviso movidas=1 mapa=True aviso=True repetido=True rechazo=True reasignada=True recargada=True guardado=False limpio=True ok=False
MENUTEST FALLIDO                        (exit=1)

# ForgetMoved quitado de TryBind (Save restaurado)
MENUTEST teclas_aviso movidas=1 mapa=True aviso=True repetido=True rechazo=True reasignada=False recargada=True guardado=True limpio=True ok=False
MENUTEST FALLIDO                        (exit=1)
`

Las dos mutaciones se revirtieron y la corrida final quedo en verde.

## Las lineas (cierre)

`text
dotnet test: Correctas! - Con error:     0, Superado:  1008, Omitido:     0, Total:  1008, Duración: 4 s - Ors.Core.Tests.dll (net8.0)
--menu-test: MENUTEST teclas_aviso movidas=1 mapa=True aviso=True repetido=True rechazo=True reasignada=True recargada=True guardado=True limpio=True ok=True
--menu-test: MENUTEST OK
--mixed-test: MIXEDTEST 17 remapeo fabrica=True ata=True motivo=None fabrica_muda=True nueva_hace=True escala=1->2 conflicto=True motivo_conflicto=Taken conflicto_intacto=True reservada=True motivo_reservada=Reserved reservada_intacto=True guardado=True restaurado=True ok=True
--mixed-test: MIXEDTEST OK
--pause-test: PAUSATEST inicio_cerrado=True etiquetas=6 tabla_es=True claves_filtradas=0 esc_abre=True esc_cierra=True esc_reabre=True esc_cierra_dos=True panel_unico=True otra_tecla=True abrir_dos=True cerrar_dos=True tabla_en=True remapeo=True tecla_mapa=True
Test-Path game\.godot\mono\temp\bin\Debug\Ors.Game.dll: True
`

`MENUTEST teclas` y `MIXEDTEST 17` quedaron **identicas byte a byte** a las de la
linea base: el aviso no cambia el mapa ni el rechazo. `--pause-test` se corrio
porque comparte `TryBind` y `Reset`, y tampoco cambio.

## Fragmentos

Se aplica **despues del fragmento del 492**, que es el que agrega el tramo
`MENUTEST teclas_aviso` a esa fila.

`text
archivo: PRUEBAS.md
donde: fila de `--menu-test` en la tabla de banderas (linea 292), tramo `MENUTEST teclas_aviso`
antes: `MENUTEST teclas_aviso movidas=<n> mapa=<bool> aviso=<bool> limpio=<bool> ok=<bool>`
despues: `MENUTEST teclas_aviso movidas=<n> mapa=<bool> aviso=<bool> repetido=<bool> rechazo=<bool> reasignada=<bool> recargada=<bool> guardado=<bool> limpio=<bool> ok=<bool>`
comando: Godot --headless --path game -- --menu-test
`

`text
archivo: TODO.md
donde: item 503 (linea 635)
antes: - [ ] 503. **El aviso de la fila movida nunca se retira** (REVISION-501 #2): `KeyMap._moved` solo se escribe en `Load` y se limpia en `ResetAll`, asi que reasignar a mano o guardar el mapa deja el aviso vivo y Ajustes repite «se movio Guardar partida (F5)» sobre un mapa que ya no es ese. Retirarlo cuando el mapa deja de ser el de la carga, con prueba de escena. ARCHIVOS: `game/Scripts/KeyMap.cs`, `SettingsPanel.cs`, `SelfTest.Screens.cs`. PRUEBAS: 1.
despues: - [x] 503. **El aviso de la fila movida se retira cuando el mapa deja de ser el de la carga** (REVISION-501 #2): el unico dueno del aviso es la ultima carga y una sola puerta privada, `KeyMap.ForgetMoved`, lo retira en los cuatro momentos en que el mapa deja de ser el que esa carga dejo —`TryBind` con alta, `Reset`, `ResetAll` y `Save` (guardar deja el archivo diciendo lo mismo que el mapa)—; un rechazo no lo retira porque no toca el mapa, y en produccion `SaveKeyBindings` solo lo llaman las tres puertas que ya tocan las teclas, asi que no se pierde un aviso que corresponda. Prueba de escena `CheckKeyMovedNotice` con los dos extremos (`repetido`, `rechazo`, `recargada` conservan; `reasignada`, `guardado` retiran). Rojo antes del cambio: `reasignada=False... guardado=False ok=False` (exit 1). `MENUTEST teclas` y `MIXEDTEST 17` identicas byte a byte. ARCHIVOS: `game/Scripts/KeyMap.cs`, `game/Scripts/SettingsPanel.cs`, `game/Scripts/SelfTest.Screens.cs`. PRUEBAS: `dotnet test` 1008, `--menu-test`, `--mixed-test`.
comando: dotnet test; Godot --headless --path game -- --menu-test; Godot --headless --path game -- --mixed-test
`
