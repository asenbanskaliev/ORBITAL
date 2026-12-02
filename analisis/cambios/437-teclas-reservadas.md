# Unidad 437 — teclas reservadas

Fragmentos para aplicar en una sola pasada al cerrar la tanda. La cifra de casos
se midió con `dotnet test` después de esta unidad: **905** (`Superado`/`Total`).
El conteo previo que traía el encargo era 887; los documentos dicen 886 (un caso
de deriva anterior a esta unidad). Las suites no cambian (112): los casos nuevos
entran en `KeyBindingsTests`. Si otra unidad de la tanda agrega casos, la cifra
final es la de `dotnet test` al cerrar la tanda. `README.md`,

`text
archivo: PRUEBAS.md
donde: resumen de conteo, linea "Total: 886 casos en 112 suites"
antes: Total: 886 casos en 112 suites
despues: Total: 905 casos en 112 suites
comando: dotnet test
`

`text
archivo: PRUEBAS.md
donde: fila de `--mixed-test` en la tabla de banderas, seccion `MIXEDTEST 17 remapeo`
antes: MIXEDTEST 17 remapeo fabrica/ata/fabrica_muda/nueva_hace/escala/conflicto/conflicto_intacto/guardado/restaurado/ok
despues: MIXEDTEST 17 remapeo fabrica/ata/fabrica_muda/nueva_hace/escala/conflicto/conflicto_intacto/reservada/reservada_intacto/guardado/restaurado/ok
comando: Godot --headless --path game -- --mixed-test
`

`text
archivo: ESTADO.md
donde: tabla "Cifras al dia", fila "Casos de prueba"
antes: | Casos de prueba | 886 | `dotnet test --list-tests` |
despues: | Casos de prueba | 905 | `dotnet test --list-tests` |
comando: dotnet test
`

`text
archivo: ESTADO.md
donde: tabla "Cifras al dia", fila "Suite en verde"
antes: | Suite en verde | 886/886, 0 omitidas | `dotnet test` |
despues: | Suite en verde | 905/905, 0 omitidas | `dotnet test` |
comando: dotnet test
`
