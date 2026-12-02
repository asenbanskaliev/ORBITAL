# Item 517 — eventos de la bitacora (C04/P8)

La bitacora guarda ahora eventos ademas de muestras. El detector vive en el
nucleo (`TelemetryRecorder.Track`, `RecordDock`) y el panel solo escribe: elige
la frase del tipo en la tabla (`hud.log.*`) y no tiene copias del texto.

Implementados: aterrizaje (tierra y agua), choque por impacto, orbita alcanzada,
reingreso atmosferico y acople. Declarados fuera: `Flag` y `CollectedRock` (no
existen en ORS), `Changed_SOI`, `Height` y `LeftCapsule` (detectables, no entran
en esta unidad). La destruccion por calor no escribe "choque": usa el nuevo
`FlightSimulator.LastDestruction`.

Pruebas: 17 casos nuevos en una suite nueva (`TelemetryEventTests`).
`dotnet test` pasa de **1032 casos en 125 suites** a **1049 casos en 126 suites**.

## Fragmentos para el padre

`text
archivo: PRUEBAS.md
donde: parrafo de recuento (linea 23)
antes: Total: 1032 casos en 125 suites
despues: Total: 1049 casos en 126 suites
comando: dotnet test --list-tests, agrupando por la clase del nombre completo
`

`text
archivo: PRUEBAS.md
donde: tabla «Suites existentes», antes de la fila de `TelemetryTests` (linea 165)
antes: | `TelemetryTests` | 7 | Historial de vuelo: muestrea por intervalo y no por fotograma, el buffer circular descarta lo viejo y conserva lo último, las estadísticas salen de las muestras y limpiar reinicia. |
despues: | `TelemetryEventTests` | 17 | Eventos de vuelo en la bitacora: aterrizaje en tierra y en agua, choque por impacto (y la destruccion por calor que no es choque), orbita estable alcanzada, reingreso atmosferico y acople dejan una linea por transicion y no una por fotograma; limpiar vuelve a sembrar el estado; cada tipo tiene su frase en los dos idiomas sin acentos y el panel no guarda copias del texto. |
| `TelemetryTests` | 7 | Historial de vuelo: muestrea por intervalo y no por fotograma, el buffer circular descarta lo viejo y conserva lo último, las estadísticas salen de las muestras y limpiar reinicia. |
comando: dotnet test --list-tests --filter "FullyQualifiedName~TelemetryEventTests"
`

`text
archivo: PRUEBAS.md
donde: fila «Casos y suites» de la tabla de cifras (linea 539)
antes: | Casos y suites | 1032 casos en 125 suites | `dotnet test --list-tests`, agrupando por la clase del nombre completo (el comando de «Suites existentes»); la tabla se regenera, no se edita a mano |
despues: | Casos y suites | 1049 casos en 126 suites | `dotnet test --list-tests`, agrupando por la clase del nombre completo (el comando de «Suites existentes»); la tabla se regenera, no se edita a mano |
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: vineta «Bitacora de vuelo» de «Que vigila --hud-test» (linea 471)
antes: Nueve muestras más llevan el historial a doce y el panel tiene que recortarse a `Hud.LogRowLimit` renglones; sin historial dice `Bitacora: sin muestras`;
despues: Nueve muestras más llevan el historial a doce y el panel tiene que recortarse a `Hud.LogRowLimit` renglones; sin historial dice `Bitacora: sin muestras`; los eventos que el vuelo registre se agregan despues de las muestras con su hora y la frase de la tabla (`hud.log.*`), y el renglon de un evento no se cuenta como muestra porque no empieza con `t `;
comando: Godot --headless --path game -- --hud-test
`
