# Pruebas dientes: limite de 1 MiB en los ocho lectores del 709

Item 719. El 713 fijo el limite en `PlayerFile.MaxFileBytes` (1 MiB = 1 048 576 B)
y lo probo solo sobre `partida.json`. El 709 ruteo los otros ocho archivos del
jugador por `PlayerFile.Read`, asi que el limite deberia cubrirlos; ninguna
prueba lo demostraba. La suite `PlayerFileReadersSizeLimitTests` cubre las dos
mitades de la regla en cada uno: **un byte de mas sobre 1 MiB se rechaza** con
`PlayerFileTooLargeException`, y **exactamente 1 MiB carga**. El documento de
cada prueba es el del escritor real de ese formato, completado con espacios de
cola (JSON ignora el espacio en blanco final); la unica diferencia entre las dos
mitades es el tamano.

Los ocho puntos de paso por la puerta: `World/SolarSystemLoader.cs:453`,
`Settings/GameSettingsStore.cs:67`, `Settings/KeyBindingsStore.cs:197`,
`Persistence/VesselDesignStore.cs:221`, `Parts/PartLibraryFile.cs:263`,
`Career/CareerState.cs:150`, `Challenges/ChallengeProgress.cs:133` y
`Career/CareerUpgrades.cs:176`. Ningun formato declara un tope propio menor: la
unica cota por bytes del nucleo es `PlayerFile.MaxFileBytes`
(`Persistence/PlayerFile.cs:111`).

Metodo: una sola edicion en `src/Ors.Core/Persistence/PlayerFile.cs:111`
(`1L * 1024 * 1024` → `int.MaxValue`), `dotnet build` del `.csproj` absoluto de
pruebas con `-t:Rebuild`, `dotnet test` del mismo `.csproj` con `--no-build` y
`--filter "FullyQualifiedName~PlayerFileReadersSizeLimitTests"`, restauracion del
texto original y `-t:Rebuild`. El archivo restaurado volvio al SHA-256 de la
linea base (`04E687C6C7EA13074A864E1DA9CF6CD1A6C2311C66654A811AE17F7F5ED7E12D`),
asi que la restauracion es la misma compilacion. Las ocho filas comparten esa
unica corrida: con `int.MaxValue` el archivo de 1 MiB + 1 pasa la puerta y el
`Assert.Throws` de `PlayerFileReadersSizeLimitTests.cs:331` no ve ninguna
excepcion.

| # | suite | prueba | rama | mutacion | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | PlayerFileReadersSizeLimitTests | `PlayerFileReadersSizeLimitTests.SistemaDe1MiBPorEncimaDelLimite_LanzaElRechazoYElBordeExactoCarga` | `src/Ors.Core/Persistence/PlayerFile.cs:111` la constante `MaxFileBytes` | `1L * 1024 * 1024` → `int.MaxValue` | FALLO en `PlayerFileReadersSizeLimitTests.cs:331` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.Persistence.PlayerFileTooLargeException)` | muerde |
| 2 | PlayerFileReadersSizeLimitTests | `PlayerFileReadersSizeLimitTests.AjustesDe1MiBPorEncimaDelLimite_LaPuertaRechazaYElLectorQuedaEnFabrica` | `src/Ors.Core/Persistence/PlayerFile.cs:111` la constante `MaxFileBytes` | `1L * 1024 * 1024` → `int.MaxValue` | FALLO en `PlayerFileReadersSizeLimitTests.cs:331` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.Persistence.PlayerFileTooLargeException)` | muerde |
| 3 | PlayerFileReadersSizeLimitTests | `PlayerFileReadersSizeLimitTests.TeclasDe1MiBPorEncimaDelLimite_LaPuertaRechazaYElLectorQuedaEnFabrica` | `src/Ors.Core/Persistence/PlayerFile.cs:111` la constante `MaxFileBytes` | `1L * 1024 * 1024` → `int.MaxValue` | FALLO en `PlayerFileReadersSizeLimitTests.cs:331` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.Persistence.PlayerFileTooLargeException)` | muerde |
| 4 | PlayerFileReadersSizeLimitTests | `PlayerFileReadersSizeLimitTests.DisenoDe1MiBPorEncimaDelLimite_LanzaElRechazoYElBordeExactoCarga` | `src/Ors.Core/Persistence/PlayerFile.cs:111` la constante `MaxFileBytes` | `1L * 1024 * 1024` → `int.MaxValue` | FALLO en `PlayerFileReadersSizeLimitTests.cs:331` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.Persistence.PlayerFileTooLargeException)` | muerde |
| 5 | PlayerFileReadersSizeLimitTests | `PlayerFileReadersSizeLimitTests.PiezasDe1MiBPorEncimaDelLimite_LanzaElRechazoYElBordeExactoCarga` | `src/Ors.Core/Persistence/PlayerFile.cs:111` la constante `MaxFileBytes` | `1L * 1024 * 1024` → `int.MaxValue` | FALLO en `PlayerFileReadersSizeLimitTests.cs:331` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.Persistence.PlayerFileTooLargeException)` | muerde |
| 6 | PlayerFileReadersSizeLimitTests | `PlayerFileReadersSizeLimitTests.CarreraDe1MiBPorEncimaDelLimite_LanzaElRechazoYElBordeExactoCarga` | `src/Ors.Core/Persistence/PlayerFile.cs:111` la constante `MaxFileBytes` | `1L * 1024 * 1024` → `int.MaxValue` | FALLO en `PlayerFileReadersSizeLimitTests.cs:331` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.Persistence.PlayerFileTooLargeException)` | muerde |
| 7 | PlayerFileReadersSizeLimitTests | `PlayerFileReadersSizeLimitTests.DesafiosDe1MiBPorEncimaDelLimite_LanzaElRechazoYElBordeExactoCarga` | `src/Ors.Core/Persistence/PlayerFile.cs:111` la constante `MaxFileBytes` | `1L * 1024 * 1024` → `int.MaxValue` | FALLO en `PlayerFileReadersSizeLimitTests.cs:331` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.Persistence.PlayerFileTooLargeException)` | muerde |
| 8 | PlayerFileReadersSizeLimitTests | `PlayerFileReadersSizeLimitTests.MejorasDe1MiBPorEncimaDelLimite_LanzaElRechazoYElBordeExactoCarga` | `src/Ors.Core/Persistence/PlayerFile.cs:111` la constante `MaxFileBytes` | `1L * 1024 * 1024` → `int.MaxValue` | FALLO en `PlayerFileReadersSizeLimitTests.cs:331` | `Assert.Throws Failure: No exception was thrown` / `Expected: typeof(Ors.Core.Persistence.PlayerFileTooLargeException)` | muerde |

La segunda mitad de cada prueba —el borde de 1 MiB con el JSON valido del mismo
formato— sigue verde con la mutacion: el diente es el rechazo, no el borde.

## Hallazgo: dos lectores no dejan salir el rechazo

`ajustes.json` y `teclas.json` pasan por la puerta, pero su `Load` atrapa
`System.IO.IOException` (`GameSettingsStore.cs:69` y `KeyBindingsStore.cs:199`)
y `PlayerFileTooLargeException` hereda de `IOException` a proposito
(`PlayerFile.cs:712`). Efecto observable: el archivo de 1 MiB + 1 no se carga,
pero tampoco lanza; el lector devuelve los valores de fabrica. Las pruebas de
esos dos ficheros fijan las dos cosas (la puerta rechaza y el lector queda en
fabrica) en vez de prometer una excepcion que el contrato del lector no da. No
se toca `src/`: es el comportamiento documentado de esos dos `Load` y la
superficie de esta unidad es de pruebas.
