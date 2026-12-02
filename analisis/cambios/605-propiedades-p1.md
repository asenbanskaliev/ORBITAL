# Ítem 605 · P1-b: propiedades de C14 (R11, R17, R23)

Tres suites nuevas de `tests/Ors.Core.Tests/`, sin cambios en `src/`:

- `PropertyActivationZoneTests` (3 casos) — matriz estado × acción de
  `ActivationZones` (R11, `T-C14-08`).
- `PropertyCollisionTests` (2 casos) — momento conservado y restitución `e = 0`
  con oráculo propio (R17, `T-C14-13`).
- `PropertyCareerFundsTests` (2 casos) — conservación de fondos de
  `CareerRules` (R23, `T-C14-16`).

La suite pasa de **1152 a 1159 casos** y de **149 a 152 suites**. Los fragmentos
de abajo son los que hay que aplicar al cerrar la tanda.

`text
archivo: PRUEBAS.md
donde: bloque «Total contado con el runner el 1/12/2026» (línea 23)
antes: Total: 1152 casos en 149 suites
despues: Total: 1159 casos en 152 suites
comando: dotnet test <repo>-worktrees\ors-p1-propiedades\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --no-build --list-tests  (agrupando por el cuarto segmento del nombre completo)
`

`text
archivo: PRUEBAS.md
donde: línea final de esa misma corrida (línea 30)
antes: Correctas! - Con error: 0, Superado: 1152, Omitido: 0, Total: 1152
despues: Correctas! - Con error: 0, Superado: 1159, Omitido: 0, Total: 1159
comando: dotnet test <repo>-worktrees\ors-p1-propiedades\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --no-build
`

`text
archivo: PRUEBAS.md
donde: párrafo «Las 0 omitidas son la cifra que importa aquí» (línea 34)
antes: así que `1152/1152` es hoy literalmente cierto
despues: así que `1159/1159` es hoy literalmente cierto
`

`text
archivo: PRUEBAS.md
donde: párrafo «Salió de `dotnet test --list-tests`» (línea 41)
antes: la suma de la tabla se regenera con el comando de abajo y el runner informa 1152
despues: la suma de la tabla se regenera con el comando de abajo y el runner informa 1159
`

`text
archivo: PRUEBAS.md
donde: párrafo «El conteo sale de `dotnet test --list-tests`» (línea 88)
antes: la columna `Casos` de la tabla se regenera para cerrar en 1152 (el
despues: la columna `Casos` de la tabla se regenera para cerrar en 1159 (el
`

`text
archivo: PRUEBAS.md
donde: tabla «Suites existentes»
antes: falta la fila
despues: | `PropertyActivationZoneTests` | 3 | Matriz estado × acción de `ActivationZones`: la acción que ofrece cada estado de pieza, su nombre, el resultado de ejecutarla y el motivo exacto, con el rechazo sin mutar los observables (R11, P-18). |
        | `PropertyCollisionTests` | 2 | Choque inelástico: momento total conservado y restitución `e = 0` con las velocidades reconstruidas por la ley escrita en la prueba; el contacto que se separa no aplica impulso (R17). |
        | `PropertyCareerFundsTests` | 2 | Conservación de fondos: `saldo_final = saldo_inicial + premios - gastos` sobre una secuencia aleatoria de compras y premios, saldo nunca negativo y rechazo sin mutar el progreso (R23). |
`

`text
archivo: PRUEBAS.md
donde: sección «Casos aplazados con `Skip`: cerrado» (línea 614)
antes: El runner cierra en `Superado: 1152, Omitido: 0, Total: 1152`
despues: El runner cierra en `Superado: 1159, Omitido: 0, Total: 1159`
`

## Nota para quien aplique los fragmentos

Las tres suites nuevas no están auditadas por mutación: no tienen fila en
`analisis/` de dientes todavía. Si el padre quiere que
`pwsh tools/cobertura-mutacion.ps1` las cuente como «con auditoría», hay que
escribir su registro en la tanda de C14, no acá.
