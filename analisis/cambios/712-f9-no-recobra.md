# 712 — `F9` sobre la partida anterior al aterrizaje no vuelve a cobrar

## Qué cambió

La marca de «este aterrizaje ya está cobrado» vive en el vuelo
(`FlightSimulator.LandingPaid`) y viaja en la partida; la partida guarda además
la foto de `CareerState.CompletedMissions` (`SaveGame.CareerMissions`). Al cargar,
`FlightIncome.MarkLandingPaidIfCareerAdvanced` marca el vuelo cuando la carrera
tiene más misiones que el archivo: la economía ya pagó ese aterrizaje y el vuelo
cargado lo repite. El despegue siguiente borra la marca porque arma la misión
siguiente, y un aterrizaje normal la enciende al pagar.

`SaveGameService.CurrentVersion` sube de **5 a 6**: un escritor anterior acepta la
partida por el rango de versiones, descarta la marca al reescribirla y el defecto
vuelve sin aviso. Una partida v5 sin el campo se lee con `CareerMissions` nulo y
la carga no compara: conserva el comportamiento que tenía.

Cubre el mismo cobro doble al **continuar** una partida guardada antes de
aterrizar (`_Ready`), no sólo `F9`.

## Evidencia

Rojo antes del arreglo (`--c22-test`, `C22TEST FALLIDO`, código 1):

`
C22TEST n12 guardar=True cargar=True naves=1 premio1=198 saldo1=1398 premio2=198 saldo2=1596 vuelve_a_cobrar=True ok=False
C22TEST n12b guardar=True cargar=True premio3=198 saldo3=1794 misiones=3 vuelve_a_cobrar=True ok=False
`

Verde después (`C22TEST OK`, código 0):

`
C22TEST n12 guardar=True cargar=True naves=1 premio1=198 saldo1=1398 premio2=0 saldo2=1398 vuelve_a_cobrar=False ok=True
C22TEST n12b guardar=True cargar=True premio3=0 saldo3=1398 misiones=1 vuelve_a_cobrar=False ok=True
`

`n12` recarga la partida guardada antes del aterrizaje; `n12b` guarda con `F5` el
vuelo recién recargado —todavía en el aire— y lo vuelve a cargar, que es la mitad
que prueba que la marca sobrevive al guardado.

Suite: `Con error: 0, Superado: 1224, Omitido: 0, Total: 1224` (1220 + 4 de
`LandingPaidTests`). Puerta: `[verde] verificacion COMPLETA en verde: build, suite
y 27 verificaciones de escena`.

## Cifras del ciclo de carrera

El premio sigue en **198**, el catálogo sigue costando **6122** y la cuenta sigue
pidiendo **25 aterrizajes** (4922 por pagar / 198 = 24,86). Lo que el defecto
cambiaba no era el precio sino el **conteo**: cada `F9` sobre la misma partida
sumaba +198 y +1 en `CompletedMissions`, así que las 25 misiones se podían cobrar
con un solo aterrizaje repetido 25 veces. Con el arreglo, 25 cobros vuelven a
pedir 25 aterrizajes reales.

## Fragmentos de documentación

`text
archivo: PRUEBAS.md
donde: bloque «Total contado con el runner» y la línea de la corrida (PRUEBAS.md:20-32)
antes: Total: 1213 casos en 172 suites
despues: Total: 1224 casos en 177 suites
comando: dotnet test --list-tests
`

`text
archivo: PRUEBAS.md
donde: bloque «Total contado con el runner», línea de la corrida (PRUEBAS.md:30)
antes: Correctas! - Con error:     0, Superado:  1213, Omitido:     0, Total:  1213
despues: Correctas! - Con error:     0, Superado:  1224, Omitido:     0, Total:  1224
comando: dotnet test <repo>-worktrees\ors-f9-cobra\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
`

`text
archivo: PRUEBAS.md
donde: tabla de suites, antes de la fila de `ManoeuvreTests`
antes: falta la fila
despues: | `LandingPaidTests` | 4 | El aterrizaje ya cobrado viaja con la partida (item 712): un vuelo marcado lo sigue diciendo después de guardar y cargar, un vuelo sin cobrar no escribe el campo y vuelve sin la marca, una partida v5 anterior al campo abre sin la marca, y la foto de misiones de la carrera viaja en la partida mientras una v5 la entrega nula para que la carga no compare. |
`

`text
archivo: PRUEBAS.md
donde: fila de `--c22-test` en la tabla «Cada autotest imprime una o más líneas…»
antes:... `C22TEST n12 guardar=<bool> cargar=<bool> naves=<n> premio1=<n> saldo1=<n> premio2=<n> saldo2=<n> vuelve_a_cobrar=<bool> ok=<bool>`, y el cierre `C22TEST OK`/`C22TEST FALLIDO` |
despues:... `C22TEST n12 guardar=<bool> cargar=<bool> naves=<n> premio1=<n> saldo1=<n> premio2=<n> saldo2=<n> vuelve_a_cobrar=<bool> ok=<bool>`, `C22TEST n12b guardar=<bool> cargar=<bool> premio3=<n> saldo3=<n> misiones=<n> vuelve_a_cobrar=<bool> ok=<bool>`, y el cierre `C22TEST OK`/`C22TEST FALLIDO` |
comando: `--c22-test` con `APPDATA` propio (ver `analisis/cambios/c22-instrumentacion.md`)
`

`text
archivo: ESTADO.md
donde: tabla de cifras, filas «Casos de prueba» y «Resultado de la suite» (ESTADO.md:37-39)
antes: 1220 / 1220 superadas, 0 omitidas, 0 errores, 1220 en total
despues: 1224 / 1224 superadas, 0 omitidas, 0 errores, 1224 en total
comando: dotnet test <repo>-worktrees\ors-f9-cobra\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
nota: la profundidad de auditoría por mutación (509 de 1220) la regenera `tools/cobertura-mutacion.ps1`
`
