# Unidad 468 — el rechazo de una tecla se explica con su motivo

Fragmentos para aplicar en una sola pasada al cerrar la tanda.

Cifras observadas en este worktree: `dotnet test` deja **968** casos en **121**
suites (base del worktree: 966 casos). Los dos casos nuevos son de esta unidad
(`Remapear_ClasificaElMotivoDelRechazo` y `Remapear_ElMotivoDelRechazo_SaleDeLaTabla`)
y entran en `KeyBindingsTests`, asi que no agregan suites; la cuenta de 121 sale
del mismo comando que imprime `PRUEBAS.md:56`. La cifra final es la de
`dotnet test` al cerrar la tanda, porque cada unidad agrega casos.

`text
archivo: PRUEBAS.md
donde: resumen de conteo, linea "Total: 916 casos en 114 suites"
antes: Total: 916 casos en 114 suites
despues: Total: 968 casos en 121 suites
comando: dotnet test
`

`text
archivo: ESTADO.md
donde: tabla "Cifras al dia", fila "Casos de prueba"
antes: | Casos de prueba | 916 | `dotnet test --list-tests` |
despues: | Casos de prueba | 968 | `dotnet test --list-tests` |
comando: dotnet test
`

`text
archivo: ESTADO.md
donde: tabla "Cifras al dia", fila "Suite en verde"
antes: | Suite en verde | 916/916, 0 omitidas | `dotnet test` |
despues: | Suite en verde | 968/968, 0 omitidas | `dotnet test` |
comando: dotnet test
`

`text
archivo: PRUEBAS.md
donde: tabla de banderas, fila de `--menu-test`, ultima linea impresa de la fila
antes: `MENUTEST pantallas OK` |
despues: `MENUTEST teclas shift=<bool> reservada="<frase>" p=<bool> q=<bool> conflicto="<frase>" mapa_intacto=<bool> atada=<bool> guardada=<bool> estado=<bool> ok`, `MENUTEST pantallas OK` |
comando: Godot --headless --path game -- --menu-test
`

## Regla nueva

`KeyBindings.TryBind` tiene una sobrecarga que clasifica el rechazo con
`KeyRefusal` (`None`, `Empty`, `Reserved`, `Taken`) y
`KeyBindings.ReasonKey` devuelve la clave de la tabla de textos del motivo, igual
que `AbortRules.ReasonKey` para el aborto: el nucleo no tiene copia de la frase.
La sobrecarga con `out string? reason` sigue existiendo y arma el texto desde esa
misma clave. `KeyMap.TryBind` y `GameFlow.BindKey` arrastran el motivo hasta
`SettingsPanel._UnhandledKeyInput`, que publica `settings.keyReserved` cuando la
tecla es del juego y `settings.keyTaken` cuando la usa otra accion.

Las tres frases viven en `Localization` y nombran la tecla con `{0}`:

`text
settings.keyTaken     La tecla {0} ya hace otra cosa. / The key {0} already does something else.
settings.keyReserved  La tecla {0} esta reservada por el juego. / The key {0} is reserved by the game.
settings.keyEmpty     No se recibio ninguna tecla. / No key was received.
`

`settings.keyTaken` cambio de texto: antes era «Esa tecla ya hace otra cosa.» y
ahora nombra la tecla. Es el unico texto que ya existia y se reescribio; los
otros dos son nuevos y estan en los dos idiomas.

## Notas que no se editan

- `analisis/cambios/451-shift-reservada.md:39-46` deja anotado este defecto para
  «la unidad que administra `SettingsPanel.cs` y `Localization.cs`»: queda
  cerrado por esta unidad.
- Los bloques de conteo de `451-shift-reservada.md` y `459-teclas-fila-reservada.md`
  parten de la misma linea (`Total: 916`): el que manda es el del cierre.
- `analisis/REVISION-455.md:25` cita `KeyBindings.cs:179`, que ahora es la
  sobrecarga de tres argumentos; la sobrecarga con `out reason` sigue en el mismo
  archivo. Es una revision historica y no se reescribe.
