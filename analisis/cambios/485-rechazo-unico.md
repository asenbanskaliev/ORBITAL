# 485 — Una sola forma de explicar el rechazo de una tecla

Estado: **hecho; suite 987/987, `--menu-test` y `--mixed-test` en verde.** El
padre aplica el fragmento de abajo en una sola pasada.

## La decision

Se **retira** la sobrecarga `TryBind(KeyAction, string, out KeyAction, out string?)`.

Razon en una linea: **la frase visible es de la pantalla**, porque es la unica
que sabe la etiqueta de la tecla (`KeyMap.KeyLabel` lleva `Comma` a `Coma`, y
rearma el texto al cambiar de idioma); la sobrecarga armaba el mismo texto en el
nucleo con el nombre guardado (`"La tecla Comma ya hace otra cosa."`) y no tenia
lector de juego.

Lo que queda es una sola forma, la que ya usaba produccion: el nucleo clasifica
con `KeyRefusal` y publica la clave con `KeyBindings.ReasonKey`; la pantalla arma
la frase con esa clave y `KeyMap.KeyLabel` (`SettingsPanel.cs:588`,
`SettingsPanel.cs:620-624`). `KeyRefusal` y `ReasonKey` no cambian.

Al retirar la sobrecarga, `KeyBindings.cs` deja de usar `Ors.Core.Text`, asi que
tambien se fue el `using`.

## Prueba de superficie (el rojo es de compilacion)

Al retirar la sobrecarga sin tocar las pruebas, `dotnet build Ors.slnx` señala
primero un lector interno que yo no habia visto: la sobrecarga de tres
argumentos reenviaba por la retirada, con el conflicto en el lugar del motivo.

`text
src\Ors.Core\Settings\KeyBindings.cs(230,37): error CS1503: Argumento 3: no se puede convertir de 'out Ors.Core.Settings.KeyAction' a 'out Ors.Core.Settings.KeyRefusal'
`

Corregido el reenvio (`out _, out conflict`), el rojo queda solo en la prueba:

`text
tests\Ors.Core.Tests\KeyBindingsTests.cs(125,68): error CS1503: Argumento 3: no se puede convertir de 'out Ors.Core.Settings.KeyAction' a 'out Ors.Core.Settings.KeyRefusal'
tests\Ors.Core.Tests\KeyBindingsTests.cs(125,92): error CS1503: Argumento 4: no se puede convertir de 'out string' a 'out Ors.Core.Settings.KeyAction'
tests\Ors.Core.Tests\KeyBindingsTests.cs(191,57): error CS1503: Argumento 4: no se puede convertir de 'out string' a 'out Ors.Core.Settings.KeyAction'
tests\Ors.Core.Tests\KeyBindingsTests.cs(195,55): error CS1503: Argumento 4: no se puede convertir de 'out string' a 'out Ors.Core.Settings.KeyAction'
tests\Ors.Core.Tests\KeyBindingsTests.cs(198,80): error CS1503: Argumento 4: no se puede convertir de 'out string' a 'out Ors.Core.Settings.KeyAction'
`

**Cero errores en `game/Scripts/`**: el compilador nombra a todos los lectores y
ninguno vive en el juego. Eso es la prueba de que la sobrecarga no era API que
otro frente consumiera.

## Lo que cambio en las pruebas (misma cobertura)

- `Remapear_RechazaCadaTeclaReservada` (antes `...YNombraLaTecla`): las mismas
  quince teclas, ahora con la clasificacion de produccion (`KeyRefusal.Reserved`
  y conflicto = la accion que se quizo atar) y con la exigencia de que la frase
  del motivo tenga un solo hueco (`{0}`), que es lo que la pantalla rellena con
  la etiqueta de la tecla.
- `Remapear_ElMotivoDelRechazo_SaleDeLaTabla`: las dos frases literales siguen
  escritas a mano; se arman desde la tabla (`Localization.Get(ReasonKey(...))`)
  con la etiqueta de la tecla, igual que la pantalla. `ReasonKey` se conserva.

## Mutacion

Quitada `"Shift"` de `KeyBindings.Reserved`:

`text
[xUnit.net 00:00:00.30]     Ors.Core.Tests.KeyBindingsTests.Remapear_RechazaCadaTeclaReservada(key: "Shift") [FAIL]
Con error! - Con error: 1, Superado: 14, Omitido: 0, Total: 15
`

Revertida. La prueba reescrita sigue mordiendo por tecla.

## Las lineas (cierre)

`text
dotnet test: Correctas! - Con error: 0, Superado: 987, Omitido: 0, Total: 987
--menu-test: MENUTEST teclas shift=True reservada="La tecla Shift esta reservada por el juego." p=True q=True conflicto="La tecla Q ya hace otra cosa." mapa_intacto=True atada=True guardada=True estado=True ok=True
--menu-test: MENUTEST OK
--mixed-test: MIXEDTEST 17 remapeo fabrica=True ata=True fabrica_muda=True nueva_hace=True escala=1->2 conflicto=True conflicto_intacto=True reservada=True reservada_intacto=True guardado=True restaurado=True ok=True
--mixed-test: MIXEDTEST OK
Test-Path game\.godot\mono\temp\bin\Debug\Ors.Game.dll: True
`

El motivo visible no cambia: la linea de `--menu-test teclas` es **identica
byte a byte** antes y despues (la salida limpia de `--menu-test` entera compara
sin diferencias con `Compare-Object`).

## Fragmento

`text
archivo: TODO.md
donde: item 485 (linea 617)
antes: - [ ] 485. **La sobrecarga que arma la frase del rechazo sigue sin lector de juego** (REVISION-479 #6, deuda 3 del 455 que el 468 movio de sitio): `TryBind(..., out reason)` solo la llama `KeyBindingsTests.cs:125`, y el juego usa `KeyRefusal` + `ReasonKey`. Una sola forma de explicar el rechazo: retirar la sobrecarga o hacer que el juego la use, y decir cual. ARCHIVOS: `src/Ors.Core/Settings/KeyBindings.cs`, `tests/`, `game/Scripts/`. PRUEBAS: las que ya cubren el rechazo.
despues: - [x] 485. **Una sola forma de explicar el rechazo de una tecla** (REVISION-479 #6, deuda 3 del 455 que el 468 movio de sitio): la sobrecarga `TryBind(..., out reason)` se retiro. La frase visible es de la pantalla, que es la unica que sabe la etiqueta de la tecla (`KeyMap.KeyLabel` lleva `Comma` a `Coma`); el nucleo se queda con la clasificacion (`KeyRefusal`) y la clave (`ReasonKey`), que es lo que `SettingsPanel.cs:588` ya usaba. Al retirarla, el compilador no nombro ningun lector en `game/Scripts/` y si dos usos internos que habia que arreglar (`TryBind(action, key, out conflict)` reenviaba por la sobrecarga retirada). La prueba del rechazo por tecla se reescribio sobre la clasificacion y sigue mordiendo (mutacion: quitar `"Shift"` de `Reserved` da 1 con error). El motivo visible no cambio (`--menu-test teclas` identica). ARCHIVOS: `src/Ors.Core/Settings/KeyBindings.cs`, `tests/Ors.Core.Tests/KeyBindingsTests.cs`. PRUEBAS: `dotnet test` 987, `--menu-test`, `--mixed-test`.
comando: dotnet test; Godot --headless --path game -- --menu-test; Godot --headless --path game -- --mixed-test
`
