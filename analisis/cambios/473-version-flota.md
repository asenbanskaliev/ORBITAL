# 473 — El sobre de flota no declara version

## Decision

**El sobre deja de ser dueno de la version: la declara cada nave y se valida por
nave.** Razon: la raiz solo podia compararse por igualdad contra un numero de
contenedor que ningun archivo en disco respeta —`Capture` escribia 2 en la raiz y
cada nave 3—, asi que rechazaba sobres que la compilacion sabe leer (raiz 3) y,
cuando la raiz pasaba la guarda, el error de contenido salia por `Restore`
atribuido a una nave (`no se pudo reconstruir una nave`).

## Regla que queda

- La forma del documento la decide su estructura (`Vessels` o una partida suelta),
  no un numero. Una clave `Version` en la raiz se ignora al leer.
- La version del formato es `SaveGame.Version` de cada nave, validada contra
  `SaveGameService.FirstSupportedVersion`..`SaveGameService.CurrentVersion` al
  leer el sobre completo, antes de reconstruir nada.
- Una version de contenido fuera de rango se rechaza con un mensaje de flota:
  `La flota guardada tiene la version de partida 4, no soportada (se aceptan de 1 a 3).`
- Un sobre viejo (raiz 2, naves 3) sigue abriendo y migrando el mundo al sobre
  (lo fija el 447/469, `FleetSaveTests.UnaFlotaViejaConElMundoPorNave_RecuperaElMundoAlLeerla`).
- Se elimina `FleetSaveService.CurrentVersion` y `FleetSaveFile.Version`: eran el
  segundo contador. Ningun consumidor de `game/` los usaba.

## Fragmentos para el padre

`text
archivo: analisis/PRUEBAS-DIENTES-GUARDAS.md
donde: fila 19 de la tabla
antes: | 19 | FleetGuardTests | `UnaFlotaConVersionAnterior_SeRechaza` |:224 | `FleetSave.cs:182-186` la versión de flota es exactamente la actual | `if (version != CurrentVersion)` → `if (version > CurrentVersion)` | FALLÓ en `:232`: `No exception was thrown` | muerde |
despues: la fila se retira: el 473 borra esa prueba y la guarda que medía (la raíz ya no se valida). El diente de la versión vive en `FleetSaveTests.UnaNaveConVersionImposible_SeRechazaConElMensajeDeLaFlota`, y el de la forma en `FleetGuardTests.UnSobreConCualquierNumeroEnLaRaiz_SeLeePorSuForma`.
comando: dotnet test --filter "FullyQualifiedName~FleetGuardTests"
`

`text
archivo: analisis/PRUEBAS-DIENTES-PERSISTENCIA.md
donde: fila F11
antes: | F11 | `FleetSave.cs:182-186` | la versión de flota es exactamente la actual | `if (version > CurrentVersion)` | verde 54 → **no caía** | hueco → aserción nueva |
despues: la fila se retira junto con la guarda: el 473 quita la versión de la raíz y valida la de cada nave al leer el sobre.
comando: dotnet test --filter "FullyQualifiedName~Fleet"
`

`PRUEBAS.md` no cambia: las lineas literales de `--fleet-test` (fila 312, repetida
en Rendimiento 545) y de `--save-test` (fila 309) son las mismas tras esta unidad.

## Pendiente en `game/` (fuera de la superficie de esta unidad)

`SelfTest.Fleet.cs:437-440` arma su caso «version futura» parchando `"Version": 2`
en la raiz del sobre. El 473 deja de escribir esa clave, asi que el `Replace` no
encuentra nada: `FLEETTEST 5c... version_futura=Hard/4242` sigue verde pero ya no
ejercita el rechazo. El parche equivalente es `"Version": 3` → `"Version": 9`
sobre la primera nave del sobre escrito.
