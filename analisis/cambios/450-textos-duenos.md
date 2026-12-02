# Item 450 — tres textos con un solo dueno

Estado: **los tres textos quedaron con un dueno unico; suite 949/949 y las tres
escenas en verde.** Las cifras de `ESTADO.md` de abajo las aplica el padre al
cerrar.

## Los tres textos

1. **Aviso de aborto.** `AbortRules.ReasonKey(AbortRejection)` es la unica
   traduccion del motivo (`hud.telemetry.tower.reason.*`). El aviso de vuelo
   (`AbortResult.Rejection`) y el HUD (`Hud.Telemetry.TowerReasonKey`, ahora una
   linea que delega) leen la misma clave. Se fue la copia con acentos que vivia
   en `AbortRules.RejectionText`. Consecuencia querida: el aviso cambia con el
   idioma, como ya cambiaba la tercera celda de la torre.
2. **Fila del paracaidas.** `settings.parachute` = "Dificultad de paracaidas" /
   "Parachute difficulty". `SettingsPanel.AddParachuteRow` la usa y deja de
   prestar `keys.action.parachute`, que es el nombre de la accion de vuelo.
3. **Franja de controles.** `hud.controls.eva` = "EVA" en las dos tablas. La
   franja la usa y ya no lee `keys.action.eva`; esa clave sigue viva para la
   lista de ajustes y `KeyMap`.

## Evidencia

`text
dotnet test: Correctas! - Con error: 0, Superado: 949, Omitido: 0, Total: 949
Godot --headless --path game -- --hud-test: HUDTEST OK (exit=0)
Godot --headless --path game -- --menu-test: MENUTEST OK (exit=0)
Godot --headless --path game -- --mixed-test: MIXEDTEST OK (exit=0)
`

## Lo que no se cubre aca

- El prefijo `"No se puede abortar: "` lo escribe `Main.cs:2266`, que es la
  superficie de la unidad 449. Con el idioma en ingles ese prefijo queda en
  castellano y el motivo en ingles. Esta unidad no toca `Main.cs`.
- `analisis/ARQUITECTURA-431.md` (hallazgos 3 y 4) y el fragmento
  `analisis/cambios/427-nucleo-textos-hud.md:19-20` describen el estado anterior
  (aviso en castellano y motivo con acentos). No se editan aca.
- `ESTADO.md` §6 (auditorias por mutacion) no se re-midio: la cifra de 916 ya
  estaba atrasada antes de esta unidad (el baseline medido fue 946). La unidad
  agrega la suite `TextosConUnSoloDuenoTests`, sin auditoria de mutacion.

`text
archivo: ESTADO.md
donde: tabla «Cifras al día», fila «Casos de prueba» (linea 37)
antes: | Casos de prueba | 916 | `dotnet test --list-tests` |
despues: | Casos de prueba | 949 | `dotnet test --list-tests` |
comando: dotnet test --list-tests
`

`text
archivo: ESTADO.md
donde: tabla «Cifras al día», fila «Suites» (linea 38)
antes: | Suites | 114 | ídem, agrupando por el cuarto segmento del nombre completo |
despues: | Suites | 118 | ídem, agrupando por el cuarto segmento del nombre completo |
comando: dotnet test --list-tests
`

`text
archivo: ESTADO.md
donde: tabla «Cifras al día», fila «Suite en verde» (linea 39)
antes: | Suite en verde | 916/916, 0 omitidas | `dotnet test` |
despues: | Suite en verde | 949/949, 0 omitidas | `dotnet test` |
comando: dotnet test
`
