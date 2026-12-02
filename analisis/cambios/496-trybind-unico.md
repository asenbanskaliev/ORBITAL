# 496 — Una sola puerta para proponer una tecla

Estado: **hecho; suite 998/998, `--menu-test`, `--mixed-test` y `--pause-test` en
verde.** El padre aplica el fragmento de abajo en una sola pasada.

## La API que queda

Hay **una** puerta por capa y siempre recibe el motivo:

`text
nucleo   bool KeyBindings.TryBind(KeyAction action, string key,
                                  out KeyRefusal refusal, out KeyAction conflict)
juego    bool KeyMap.TryBind(KeyAction action, Key key, out KeyRefusal refusal)
`

Se retiraron las tres variantes que devolvian solo el booleano:

- `KeyBindings.TryBind(KeyAction, string, out KeyAction conflict)` (`KeyBindings.cs:255`)
- `KeyBindings.TryBind(KeyAction, string)` (`KeyBindings.cs:318`)
- `KeyMap.TryBind(KeyAction, Key)` (`KeyMap.cs:78`)

Razon en una linea: el 485 dejo una sola forma de **explicar** el rechazo y dos
formas de **provocarlo**; la segunda no se distinguia de la primera en el codigo
del llamador, y las dos que quedaban no tenian ningun lector en `game/Scripts/`
salvo los autotests. Con una sola firma, `out KeyRefusal` deja de ser un extra
opcional: no compila una llamada que descarte el motivo.

`conflict` se conserva porque es parte del contrato del rechazo (nombra la
accion que tiene la tecla) y lo leen las pruebas; **no** se movio a ninguna
variante nueva.

## El rojo: el compilador nombra a los llamadores

Retiradas las tres variantes y sin tocar a nadie mas, `dotnet build Ors.slnx`
señalo **cero lectores de produccion** y los cinco del autotest:

`text
game\Scripts\SelfTest.Flight.cs(2032,34): error CS7036: No se ha dado ningún argumento que corresponda al parámetro requerido "refusal" de "KeyMap.TryBind(KeyAction, Key, out KeyRefusal)"
game\Scripts\SelfTest.Flight.cs(2038,38): error CS7036:... parámetro requerido "refusal"...
game\Scripts\SelfTest.Flight.cs(2044,38): error CS7036:... parámetro requerido "refusal"...
game\Scripts\SelfTest.Pause.cs(144,33): error CS7036:... parámetro requerido "refusal"...
game\Scripts\SelfTest.Pause.cs(145,36): error CS7036:... parámetro requerido "refusal"...
KeyBindingsTests.cs(85,31): error CS7036:... parámetro requerido "refusal" de "KeyBindings.TryBind(KeyAction, string, out KeyRefusal, out KeyAction)"
KeyBindingsTests.cs(98,31): error CS7036:... parámetro requerido "conflict"...
KeyBindingsTests.cs(118,31): error CS7036:... parámetro requerido "conflict"...
KeyBindingsTests.cs(232,34): error CS7036:... parámetro requerido "refusal"...
KeyBindingsTests.cs(355,31): error CS7036:... parámetro requerido "refusal"...
KeyBindingsTests.cs(365,18): error CS7036:... parámetro requerido "refusal"...
KeyBindingsTests.cs(376,18): error CS7036:... parámetro requerido "refusal"...
KeyBindingsTests.cs(377,18): error CS7036:... parámetro requerido "refusal"...
KeyBindingsTests.cs(729,22): error CS7036:... parámetro requerido "refusal"...
KeyBindingsTests.cs(768,30): error CS7036:... parámetro requerido "refusal"...
KeyBindingsTests.cs(783,31): error CS7036:... parámetro requerido "conflict"...
KeyBindingsTests.cs(797,31): error CS7036:... parámetro requerido "conflict"...
KeyBindingsTests.cs(808,18): error CS7036:... parámetro requerido "refusal"...
KeyBindingsTests.cs(809,18): error CS7036:... parámetro requerido "refusal"...
`

`GameFlow.cs:113` y `SettingsPanel.cs:596` no aparecen: ya entraban por la puerta
con motivo. Eso es la prueba de que las variantes retiradas no eran API que otro
frente consumiera.

## El autotest entra por la puerta del jugador, y ahora exige el motivo

`SelfTest.Flight.cs` (MIXEDTEST 17) y `SelfTest.Pause.cs` llaman a
`KeyMap.TryBind(..., out KeyRefusal...)`, la misma sobrecarga que usa
`GameFlow.BindKey`. Ademas el autotest **exige el motivo concreto**:

- el alta valida tiene que devolver `KeyRefusal.None` (`motivo=None`);
- la tecla ocupada, `KeyRefusal.Taken` (`motivo_conflicto=Taken`);
- la reservada, `KeyRefusal.Reserved` (`motivo_reservada=Reserved`).

Antes bastaba `!TryBind(...)`: un rechazo con el motivo equivocado —el defecto
del 455, la reservada explicada como conflicto— daba `reservada=True` y
`ok=True`.

## Mutacion

`KeyRefusal.Reserved` cambiado por `KeyRefusal.Taken` en el rechazo de la
reservada, que es exactamente el error del 455:

`text
dotnet test --filter "FullyQualifiedName~Remapear_Rechaza":
Con error! - Con error:    16, Superado:     2, Omitido:     0, Total:    18
`

`text
--mixed-test:
MIXEDTEST 17 remapeo fabrica=True ata=True motivo=None fabrica_muda=True nueva_hace=True escala=1->2 conflicto=True motivo_conflicto=Taken conflicto_intacto=True reservada=False motivo_reservada=Taken reservada_intacto=True guardado=True restaurado=True ok=False
MIXEDTEST FALLIDO                        (exit=1)
`

Con la firma vieja esa misma mutacion imprimia `reservada=True... ok=True`:
el fallo quedaba mudo. Revertida la mutacion, todo vuelve a verde.

## Las lineas (cierre)

`text
dotnet test: Correctas! - Con error:     0, Superado:   998, Omitido:     0, Total:   998, Duración: 3 s - Ors.Core.Tests.dll (net8.0)
--mixed-test: MIXEDTEST 17 remapeo fabrica=True ata=True motivo=None fabrica_muda=True nueva_hace=True escala=1->2 conflicto=True motivo_conflicto=Taken conflicto_intacto=True reservada=True motivo_reservada=Reserved reservada_intacto=True guardado=True restaurado=True ok=True
--menu-test: MENUTEST teclas shift=True reservada="La tecla Shift esta reservada por el juego." p=True q=True conflicto="La tecla Q ya hace otra cosa." mapa_intacto=True atada=True guardada=True estado=True ok=True
--pause-test: PAUSATEST inicio_cerrado=True etiquetas=6 tabla_es=True claves_filtradas=0 esc_abre=True esc_cierra=True esc_reabre=True esc_cierra_dos=True panel_unico=True otra_tecla=True abrir_dos=True cerrar_dos=True tabla_en=True remapeo=True tecla_mapa=True
Test-Path game\.godot\mono\temp\bin\Debug\Ors.Game.dll: True
`

La linea de `--menu-test teclas` es **identica byte a byte** a la de la linea
base (capturada antes de tocar codigo): el motivo visible y el mapa de fabrica no
cambian. `PAUSATEST` conserva la misma forma y `remapeo=True`.

## Fragmento

`text
archivo: TODO.md
donde: item 496 (linea 628)
antes: - [ ] 496. **El 485 dejo dos variantes silenciosas de TryBind** (REVISION-488 #9): produccion usa la de cuatro parametros y las de tres las llaman pruebas y dos autotests (`SelfTest.Flight.cs:2032-2044`, `SelfTest.Pause.cs:144`). Una sola forma de proponer una tecla, con motivo; el autotest entra por la misma puerta que el jugador. ARCHIVOS: `src/Ors.Core/Settings/KeyBindings.cs`, `game/Scripts/SelfTest.Flight.cs`, `SelfTest.Pause.cs`, `tests/`. PRUEBAS: las que cubren el rechazo.
despues: - [x] 496. **Una sola puerta para proponer una tecla, con motivo** (REVISION-488 #9): quedan solo `KeyBindings.TryBind(action, key, out KeyRefusal, out KeyAction)` y `KeyMap.TryBind(action, key, out KeyRefusal)`; se retiraron las tres variantes que devolvian solo el booleano (`KeyBindings.cs:255`, `:318`, `KeyMap.cs:78`). Al retirarlas el compilador no nombro ningun lector de produccion (`GameFlow.cs:113` ya usaba la de motivo) y si los cinco del autotest, que ahora exige el motivo concreto: `motivo_conflicto=Taken` y `motivo_reservada=Reserved` en MIXEDTEST 17, y `KeyRefusal.None` en el remapeo de `--pause-test`. Mutacion: `Reserved` por `Taken` en el rechazo de la reservada da 16 pruebas con error y `MIXEDTEST 17... reservada=False motivo_reservada=Taken ok=False`; con la firma vieja esa mutacion imprimia `reservada=True ok=True`. El mapa de fabrica y el motivo visible no cambian (`--menu-test teclas` identica byte a byte). ARCHIVOS: `src/Ors.Core/Settings/KeyBindings.cs`, `game/Scripts/KeyMap.cs`, `game/Scripts/SelfTest.Flight.cs`, `game/Scripts/SelfTest.Pause.cs`, `tests/Ors.Core.Tests/KeyBindingsTests.cs`. PRUEBAS: `dotnet test` 998, `--menu-test`, `--mixed-test`, `--pause-test`.
comando: dotnet test; Godot --headless --path game -- --menu-test; Godot --headless --path game -- --mixed-test; Godot --headless --path game -- --pause-test
`
