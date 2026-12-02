# Unidad 442 — paracaídas de la dificultad cableado

Fragmentos para aplicar en una sola pasada al cerrar la tanda. La cifra de cierre
medida con `dotnet test` es **916 casos en 114 suites** (antes de esta unidad:
910 en 113). Esta es la cifra final de la tanda: reemplaza los valores
intermedios de los fragmentos 436 (892/113) y 437 (905/112) si se aplican en la
misma pasada.

`text
archivo: PRUEBAS.md
donde: resumen de conteo, linea "Total: 886 casos en 112 suites"
antes: Total: 886 casos en 112 suites
despues: Total: 916 casos en 114 suites
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: tabla "Suites existentes", despues de la fila `DifficultyHeatTests` (o de `DifficultyTests` si esa fila todavia no existe)
antes: falta la fila
despues: | `DifficultyParachuteTests` | 6 | Paracaidas de la dificultad cableado: dos dificultades frenan en la proporcion del preset (Dificil x0,85 de Normal), el ajuste del jugador se multiplica con el preset, en Normal el ajuste llega solo, un nivel fuera del enum cae en Normal, el multiplicador derivado no agrega un campo y el factor de la atmosfera del cuerpo se multiplica en vez de reemplazarse. |
comando: dotnet test --list-tests; dotnet test
`

`text
archivo: PRUEBAS.md
donde: tabla "Fuentes de verdad", fila "Casos y suites"
antes: | Casos y suites | 886 casos en 112 suites |
despues: | Casos y suites | 916 casos en 114 suites |
comando: dotnet test --list-tests
`

`text
archivo: README.md
donde: seccion "Que esta verificado y que no", linea de los casos
antes: **Con prueba ejecutable** (`dotnet test`, 886 casos -`dotnet test --list-tests`
despues: **Con prueba ejecutable** (`dotnet test`, 916 casos -`dotnet test --list-tests`
comando: dotnet test
`

`text
archivo: ESTADO.md
donde: tabla "Cifras al dia", fila "Casos de prueba"
antes: | Casos de prueba | 886 | `dotnet test --list-tests` |
despues: | Casos de prueba | 916 | `dotnet test --list-tests` |
comando: dotnet test
`

`text
archivo: ESTADO.md
donde: tabla "Cifras al dia", fila "Suite en verde"
antes: | Suite en verde | 886/886, 0 omitidas | `dotnet test` |
despues: | Suite en verde | 916/916, 0 omitidas | `dotnet test` |
comando: dotnet test
`

Nota: `docs/MANUAL.md:629-635` ya publica «area efectiva de los paracaidas x0,85»
en Dificil y «castiga mas... el paracaidas (x0,85)»; con este cableado el texto
pasa a ser verdad y no necesita cambio. El ajuste del jugador
(`GameSettings.ParachuteDifficulty`, por defecto 1.0) no tiene deslizador en
`SettingsPanel.cs`: esa pantalla queda fuera de la superficie de esta unidad.
