# Pruebas con dientes — transferencia y persistencia

Ítem 169. Seis reglas, una mutación mínima cada una, `--filter` de una sola
prueba, compilación entre cada paso. **Muerden 5 de 6.**

`text
status: completed
summary: Se auditó por mutación una prueba por regla en TransferTests, DockedTransferTests y PersistenceTests. Cinco muerden con su línea; el modo de vuelo guardado no tiene diente.
files_changed:
  - analisis/PRUEBAS-DIENTES-TRANSFERENCIA.md: informe de las seis mutaciones
evidencia:
  - dotnet build: "0 Errores" en las doce corridas (seis mutadas, seis restauradas)
  - SHA-256 agregado de src/**/*.cs (89 archivos): 83dc84513940bd3afb1f6b51ef3cec71cf004b95f9fc6ccefb057ffb583bb721, antes y después
  - tests/Ors.Core.Tests/TransferTests.cs:36: Assert.InRange del delta-v de salida
  - tests/Ors.Core.Tests/TransferTests.cs:56: Assert.InRange del ángulo de fase
  - tests/Ors.Core.Tests/DockedTransferTests.cs:174: Assert.Equal del tope de hueco
  - tests/Ors.Core.Tests/DockedTransferTests.cs:85: Assert.Equal del remanente en origen
  - tests/Ors.Core.Tests/PersistenceTests.cs:168: Assert.Throws de versión no soportada
  - tests/Ors.Core.Tests/PersistenceTests.cs:88-89: índice de warp y su velocidad derivada
mutation:
  - TransferPlanner.cs:135 2.0*r2 -> 2.0*r1: rojo en TransferTests.cs:36
  - TransferPlanner.cs:148 PI - n*t -> PI + n*t: rojo en TransferTests.cs:56
  - DockedTransfer.cs:118 free -> amount: rojo en DockedTransferTests.cs:174
  - DockedTransfer.cs:125 Amount-moved -> 0.0: rojo en DockedTransferTests.cs:85
  - SaveGame.cs:424 sin || Version > CurrentVersion: rojo en PersistenceTests.cs:168
  - SaveGame.cs:539-541 Mode -> Physics: verde, no muerde
risks:
  - PersistenceTests no afirma ni Mode ni Angle: SaveGame.cs:362 y 547 restauran el ángulo sin prueba en la suite
  - PersistenceTests.cs:89 compara Warp.Speed contra sí misma: es función de Warp.Index (TimeWarpController.cs:51)
  - Archivo temporal fuera del árbol: %TEMP%\ors-src-before.txt (lista de hashes), para borrar por el padre
`

## Tabla

| # | suite | prueba | mutación (archivo:línea) | corrida | veredicto |
|---|---|---|---|---|---|
| 1 | `TransferTests` | `TierraLuna_QuemaDeSalida` | `src/Ors.Core/Orbital/TransferPlanner.cs:135`: `2.0 * r2` → `2.0 * r1` en `departureDeltaV` | `Assert.InRange Failure: Value not in range` — `TransferTests.cs:36` | muerde |
| 2 | `TransferTests` | `TierraLuna_AnguloDeFaseNecesario` | `src/Ors.Core/Orbital/TransferPlanner.cs:148`: `Math.PI - targetMeanMotion * transferTime` → `Math.PI + …` | `Assert.InRange Failure: Value not in range` — `TransferTests.cs:56` | muerde |
| 3 | `DockedTransferTests` | `Move_MueveLoPedidoYNoSuperaLaCapacidadDelDestino` | `src/Ors.Core/Physics/DockedTransfer.cs:118`: `free` → `amount` en el segundo `Min` (se pierde el recorte al hueco) | `Assert.Equal Failure: Values are not within 9 decimal places` — `DockedTransferTests.cs:174` | muerde |
| 4 | `DockedTransferTests` | `Acopladas_MueveElCombustible` | `src/Ors.Core/Physics/DockedTransfer.cs:125`: `origin.Amount(resource) - moved` → `0.0` (se pierde lo no transferido) | `Assert.Equal Failure: Values are not within 9 decimal places` — `DockedTransferTests.cs:85` | muerde |
| 5 | `PersistenceTests` | `VersionNoSoportada_ProduceErrorClaro` | `src/Ors.Core/Persistence/SaveGame.cs:424`: `save.Version < FirstSupportedVersion \|\| save.Version > CurrentVersion` → sólo el límite inferior | `Assert.Throws Failure: No exception was thrown` — `PersistenceTests.cs:168` | muerde |
| 6 | `PersistenceTests` | `GuardarYCargar_ConservaModoYAceleracion` | `src/Ors.Core/Persistence/SaveGame.cs:539-541`: `Enum.TryParse<FlightMode>(save.Mode)` → `FlightMode.Physics` | `Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1` | **no muerde** |

Salidas literales de las seis corridas, con el filtro usado cada vez:

`text
FullyQualifiedName~Ors.Core.Tests.TransferTests.TierraLuna_QuemaDeSalida
  Con error Ors.Core.Tests.TransferTests.TierraLuna_QuemaDeSalida [15 ms]
  Assert.InRange Failure: Value not in range
   at...TransferTests.TierraLuna_QuemaDeSalida in...TransferTests.cs:line 36

FullyQualifiedName~Ors.Core.Tests.TransferTests.TierraLuna_AnguloDeFaseNecesario
  Con error Ors.Core.Tests.TransferTests.TierraLuna_AnguloDeFaseNecesario [17 ms]
  Assert.InRange Failure: Value not in range
   at...TransferTests.TierraLuna_AnguloDeFaseNecesario in...TransferTests.cs:line 56

FullyQualifiedName~Ors.Core.Tests.DockedTransferTests.Move_MueveLoPedidoYNoSuperaLaCapacidadDelDestino
  Con error Ors.Core.Tests.DockedTransferTests.Move_MueveLoPedidoYNoSuperaLaCapacidadDelDestino [11 ms]
  Assert.Equal Failure: Values are not within 9 decimal places
   at...Move_MueveLoPedidoYNoSuperaLaCapacidadDelDestino in...DockedTransferTests.cs:line 174

FullyQualifiedName~Ors.Core.Tests.DockedTransferTests.Acopadas_MueveElCombustible
  Con error Ors.Core.Tests.DockedTransferTests.Acopadas_MueveElCombustible [20 ms]
  Assert.Equal Failure: Values are not within 9 decimal places
   at...Acopladas_MueveElCombustible in...DockedTransferTests.cs:line 85

FullyQualifiedName~Ors.Core.Tests.PersistenceTests.VersionNoSoportada_ProduceErrorClaro
  Con error Ors.Core.Tests.PersistenceTests.VersionNoSoportada_ProduceErrorClaro [41 ms]
  Assert.Throws Failure: No exception was thrown
Expected: typeof(Ors.Core.Persistence.SaveGameException)
   at...VersionNoSoportada_ProduceErrorClaro in...PersistenceTests.cs:line 168

FullyQualifiedName~Ors.Core.Tests.PersistenceTests.GuardarYCargar_ConservaModoYAceleracion
  Correctas Ors.Core.Tests.PersistenceTests.GuardarYCargar_ConservaModoYAceleracion [62 ms]
`

Restauradas las seis mutaciones, las seis pruebas vuelven a verde:

`text
TierraLuna_QuemaDeSalida => Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
TierraLuna_AnguloDeFaseNecesario => Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
Move_MueveLoPedidoYNoSuperaLaCapacidadDelDestino => Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
Acopladas_MueveElCombustible => Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
VersionNoSoportada_ProduceErrorClaro => Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
GuardarYCargar_ConservaModoYAceleracion => Correctas! - Con error: 0, Superado: 1, Omitido: 0, Total: 1
`

`src/` quedó idéntico: 89 archivos `.cs` (sin `obj/` ni `bin/`), hash agregado
SHA-256 `83dc84513940bd3afb1f6b51ef3cec71cf004b95f9fc6ccefb057ffb583bb721`
antes de la primera mutación y después de la última; la comparación línea por
línea dio `identico al inicial: True`.

## La que no muerde

**#6 — `GuardarYCargar_ConservaModoYAceleracion` no vigila el modo.** El nombre
promete modo y aceleración; las dos aserciones (`PersistenceTests.cs:88-89`)
son sobre `Warp.Index` y sobre `Warp.Speed`, que es `SpeedAt(Index)`
(`TimeWarpController.cs:51`), o sea la misma magnitud dos veces. El campo `Mode`
se escribe en `SaveGame.cs:363`, se lee en `SaveGame.cs:539-541` y se aplica en
`SaveGame.cs:549`; forzar `FlightMode.Physics` deja la prueba verde porque nunca
se afirma y porque el escenario sólo transita el modo por defecto: `SetOrbit`
fija `Physics` (`FlightSimulator.cs:1305`) y `Warp.SetIndex(4)`
(`TimeWarpController.cs:84`) no toca `Mode`.

Aserción que faltaría, en la misma prueba y sin tocar producción:

`csharp
Assert.Equal(sim.Mode, loaded.Mode);
`

…y un escenario con un modo distinto del constructor, porque con la nave en
`Physics` la aserción no distingue nada. `BaseSaveTests.cs:90` ya lo hace con
`FlightMode.Landed`; `PersistenceTests` no tiene ningún caso equivalente.

Mismo hueco, sin probar aquí: `Angle` se guarda en `SaveGame.cs:362` y se
restaura en `SaveGame.cs:547`, y `PersistenceTests` no menciona `Angle` en
ninguna línea (búsqueda de `Angle` en el archivo: cero coincidencias).

## Key Learnings

- Cinco de seis muerden; las cuatro primeras mueren en la línea exacta de la
  regla, no en un efecto colateral.
- Las dos suites de transferencia tienen dientes en el número: mutar una
  constante de la fórmula rompe la prueba que la nombra.
- El hueco no está en persistir, está en afirmar: la aceleración se afirma por
  partida doble y el modo de vuelo no se afirma nunca.

## Corrección del 29/11/2026 (padre)

La prueba #6 ya muerde: el ítem 174 afirmó `Mode`, `Angle` y la velocidad de warp con valores propios. Hoy vaciar `Mode` en `SaveGame.cs:363` falla en `PersistenceTests.cs:120`, poner `Angle` en cero falla en `:148` y el índice de warp en cero falla en `:125`. La fila 6 queda como registro de la auditoría original.
