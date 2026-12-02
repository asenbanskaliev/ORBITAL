# Unidad 451 — Shift reservada

Fragmentos para aplicar en una sola pasada al cerrar la tanda.

Cifras observadas en este worktree con `dotnet test`: **947** casos, de los cuales
**1** es el caso nuevo de esta unidad (`Remapear_RechazaCadaTeclaReservadaYNombraLaTecla`
con `key: "Shift"`). La base del worktree quedó en **946**: los documentos traen
**916**, cifra que ya venía atrasada por unidades anteriores de la tanda. Las
suites no cambian (114): el caso entra en `KeyBindingsTests`. Si otra unidad de la
tanda agrega casos, la cifra final es la de `dotnet test` al cerrar la tanda.

`text
archivo: PRUEBAS.md
donde: resumen de conteo, linea "Total: 916 casos en 114 suites"
antes: Total: 916 casos en 114 suites
despues: Total: 947 casos en 114 suites
comando: dotnet test
`

`text
archivo: ESTADO.md
donde: tabla "Cifras al dia", fila "Casos de prueba"
antes: | Casos de prueba | 916 | `dotnet test --list-tests` |
despues: | Casos de prueba | 947 | `dotnet test --list-tests` |
comando: dotnet test
`

`text
archivo: ESTADO.md
donde: tabla "Cifras al dia", fila "Suite en verde"
antes: | Suite en verde | 916/916, 0 omitidas | `dotnet test` |
despues: | Suite en verde | 947/947, 0 omitidas | `dotnet test` |
comando: dotnet test
`

`ARQUITECTURA.md:292` (916 casos en 114 suites),
`PLAN.md:50` y `:444` llevan la misma cifra vieja; `PRUEBAS.md:539` también.

## Nota para otra unidad (no se tocó)

El panel de ajustes informa el rechazo de una tecla reservada con
`settings.keyTaken` (`game/Scripts/SettingsPanel.cs:533-536`), cuyo texto es
«Esa tecla ya hace otra cosa.» / «That key already does something else.»
(`src/Ors.Core/Text/Localization.cs:78` y `:390`). Con `Shift` reservada, el
jugador lee ese texto genérico y no que la tecla la usa el juego; el matiz es de
la unidad que administra `SettingsPanel.cs` y `Localization.cs`.
