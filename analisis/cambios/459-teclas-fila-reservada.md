# Unidad 459 — una fila reservada no borra el mapa

Fragmentos para aplicar en una sola pasada al cerrar la tanda.

Cifras observadas en este worktree con `dotnet test`: **960** casos, de los cuales
**2** son de esta unidad (`UnArchivoConUnaTeclaReservada_ConservaLosDemasRemapeos`
y `UnArchivoIntegramenteValido_NoCambiaYLaFabricaSigueIntacta`). El encargo fijaba
**955** para la base de la tanda; la diferencia restante corresponde a otras
unidades ya presentes en este worktree. Las suites no cambian (114): los dos
casos entran en `KeyBindingsTests`. Si otra unidad de la tanda agrega casos, la
cifra final es la de `dotnet test` al cerrar la tanda.

`text
archivo: PRUEBAS.md
donde: resumen de conteo, linea "Total: 916 casos en 114 suites"
antes: Total: 916 casos en 114 suites
despues: Total: 960 casos en 114 suites
comando: dotnet test
`

`text
archivo: ESTADO.md
donde: tabla "Cifras al dia", fila "Casos de prueba"
antes: | Casos de prueba | 916 | `dotnet test --list-tests` |
despues: | Casos de prueba | 960 | `dotnet test --list-tests` |
comando: dotnet test
`

`text
archivo: ESTADO.md
donde: tabla "Cifras al dia", fila "Suite en verde"
antes: | Suite en verde | 916/916, 0 omitidas | `dotnet test` |
despues: | Suite en verde | 960/960, 0 omitidas | `dotnet test` |
comando: dotnet test
`

## Regla nueva

`KeyBindings.Clamped` (`src/Ors.Core/Settings/KeyBindings.cs:233-264`) arregla
**fila por fila**: si una acción trae una tecla de `Reserved`, esa acción vuelve
a `Factory[action]` y las demás conservan su remapeo. Antes, una sola fila con
`Shift` devolvía la tabla de fábrica completa y el siguiente guardado la escribía.

La **repetición entre acciones sigue siendo rechazo total** del archivo, tal como
está declarado en `PERSISTENCIA-434.md:239-240`; la prueba que lo fija
(`UnArchivoConDosAccionesEnLaMismaTecla_VuelveALaFabrica`) sigue en verde. Una
repetición que aparece recién al reponer la tecla de fábrica de una fila
reservada también devuelve la tabla entera: sigue siendo una repetición entre
acciones y la tabla repartida no es un estado jugable.

## Notas que no se editan

- `PERSISTENCIA-434.md:239-240` describe el rechazo total por repetición, no por
  tecla reservada: la declaración queda vigente sin cambios.
- `analisis/REVISION-455.md:24` cita `KeyBindings.cs:244-246`, que era la línea
  del recorte total. Es una revisión histórica; el código vivo ahora recorta en
  `:246-258`.
