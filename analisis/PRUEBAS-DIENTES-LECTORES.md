# Dientes de los ocho lectores del jugador (ítem 709)

Cada fila prueba una sola cosa: si el lector deja de abrir su `.bak`, la prueba
que le corresponde cae. Todas viven en
`tests/Ors.Core.Tests/PlayerFileReadersBackupTests.cs` y todas entran por la
puerta única `PlayerFile.Read` (`src/Ors.Core/Persistence/PlayerFile.cs:167`),
que es la regla escrita una sola vez: vivo válido primero, `.bak` con el mismo
validador solo si el vivo no pasa, y la ausencia del vivo nunca recupera.

La mutación de cada fila es la misma clase: se reemplaza el cuerpo del lector
por la lectura directa del archivo vivo (`File.ReadAllText` + validador, sin
`PlayerFile.Read`) y se corre la prueba con
`--filter "FullyQualifiedName~<nombre literal>"`. El rojo se observó en los
ocho y se restituyó con `dotnet build... -t:Rebuild`. Después de restituir, la
suite vuelve a `Con error: 0`.

## Dientes observados

| suite | prueba | mutación | rojo observado | restitución | veredicto |
|---|---|---|---|---|---|
| `PlayerFileReadersBackupTests` | `SistemaConArchivoVivoCorrupto_SeCargaDesdeElRespaldo` | el cuerpo de `SolarSystemLoader.LoadFile` (`src/Ors.Core/World/SolarSystemLoader.cs:453`) lee el vivo con `File.ReadAllText` + `SolarSystemLoader.FromJson`, sin `PlayerFile.Read` | `Ors.Core.World.SolarSystemException: El archivo del sistema no es JSON valido.` | `dotnet build... -t:Rebuild`; la suite vuelve a `Con error: 0` | muerde |
| `PlayerFileReadersBackupTests` | `AjustesConArchivoVivoCorrupto_SeCargaDesdeElRespaldo` | el cuerpo de `GameSettingsStore.Load` (`src/Ors.Core/Settings/GameSettingsStore.cs:67`) lee el vivo con `File.ReadAllText` + `FromJson`, sin `PlayerFile.Read` | `Assert.Equal Failure: Values are not within 6 decimal places` | `dotnet build... -t:Rebuild`; la suite vuelve a `Con error: 0` | muerde |
| `PlayerFileReadersBackupTests` | `TeclasConArchivoVivoCorrupto_SeCargaDesdeElRespaldo` | el cuerpo de `KeyBindingsStore.Load` (`src/Ors.Core/Settings/KeyBindingsStore.cs:197`) lee el vivo con `File.ReadAllText` + `KeyBindingsStore.FromJson`, sin `PlayerFile.Read` | `la carga de teclas no informo que uso el respaldo` | `dotnet build... -t:Rebuild`; la suite vuelve a `Con error: 0` | muerde |
| `PlayerFileReadersBackupTests` | `DisenoConArchivoVivoCorrupto_SeCargaDesdeElRespaldo` | el cuerpo de `VesselDesignStore.LoadFile` (`src/Ors.Core/Persistence/VesselDesignStore.cs:221`) lee el vivo con `File.ReadAllText` + `VesselDesignStore.FromJson`, sin `PlayerFile.Read` | `Ors.Core.Persistence.DesignException: El disenio guardado no es JSON valido.` | `dotnet build... -t:Rebuild`; la suite vuelve a `Con error: 0` | muerde |
| `PlayerFileReadersBackupTests` | `PiezasConArchivoVivoCorrupto_SeCargaDesdeElRespaldo` | el cuerpo de `PartLibraryLoader.LoadFile` (`src/Ors.Core/Parts/PartLibraryFile.cs:263`) lee el vivo con `File.ReadAllText` + `PartLibraryLoader.FromJson`, sin `PlayerFile.Read` | `Ors.Core.Parts.PartLibraryException: El archivo de piezas no es JSON valido.` | `dotnet build... -t:Rebuild`; la suite vuelve a `Con error: 0` | muerde |
| `PlayerFileReadersBackupTests` | `CarreraConArchivoVivoCorrupto_SeCargaDesdeElRespaldo` | el cuerpo de `CareerState.LoadFile` (`src/Ors.Core/Career/CareerState.cs:150`) lee el vivo con `File.ReadAllText` + `CareerState.FromJson`, sin `PlayerFile.Read` | `Ors.Core.Career.CareerException: El estado de carrera no es JSON válido.` | `dotnet build... -t:Rebuild`; la suite vuelve a `Con error: 0` | muerde |
| `PlayerFileReadersBackupTests` | `DesafiosConArchivoVivoCorrupto_SeCargaDesdeElRespaldo` | el cuerpo de `ChallengeProgress.LoadFile` (`src/Ors.Core/Challenges/ChallengeProgress.cs:133`) lee el vivo con `File.ReadAllText` + `ChallengeProgress.FromJson`, sin `PlayerFile.Read` | `Ors.Core.Challenges.ChallengeException: El progreso de desafíos no es JSON válido.` | `dotnet build... -t:Rebuild`; la suite vuelve a `Con error: 0` | muerde |
| `PlayerFileReadersBackupTests` | `MejorasConArchivoVivoCorrupto_SeCargaDesdeElRespaldo` | el cuerpo de `CareerUpgrades.LoadFile` (`src/Ors.Core/Career/CareerUpgrades.cs:176`) lee el vivo con `File.ReadAllText` + `CareerUpgrades.FromJson`, sin `PlayerFile.Read` | `Ors.Core.Career.CareerException: El progreso de mejoras no es JSON válido.` | `dotnet build... -t:Rebuild`; la suite vuelve a `Con error: 0` | muerde |

## Controles negativos

Las ocho pruebas `..._NoLeeElRespaldo` no se mutaron: el `709` no registró rojo
para ellas y por eso no llevan fila. Fijan la otra mitad de la regla —un vivo
sano no abre el `.bak`— y caen con la mutación espejo, «el respaldo gana aunque
el vivo valide», observada sobre `PlayerFile.Read` en
`analisis/PRUEBAS-DIENTES-RESPALDO.md:20` para otra suite, no para esta:

- `SistemaConArchivoVivoSano_NoLeeElRespaldo`
- `AjustesConArchivoVivoSano_NoLeeElRespaldo`
- `TeclasConArchivoVivoSano_NoLeeElRespaldo`
- `DisenoConArchivoVivoSano_NoLeeElRespaldo`
- `PiezasConArchivoVivoSano_NoLeeElRespaldo`
- `CarreraConArchivoVivoSano_NoLeeElRespaldo`
- `DesafiosConArchivoVivoSano_NoLeeElRespaldo`
- `MejorasConArchivoVivoSano_NoLeeElRespaldo`

## sistema.json

- Lector: `src/Ors.Core/World/SolarSystemLoader.cs:453` (`LoadFile(string, WorldSettings, out bool)`).
- Validador: `SolarSystemLoader.FromJson(string, WorldSettings)` (`:413`).
- Recuperación: `SistemaConArchivoVivoCorrupto_SeCargaDesdeElRespaldo`.
- Control negativo: `SistemaConArchivoVivoSano_NoLeeElRespaldo`.

## ajustes.json

- Lector: `src/Ors.Core/Settings/GameSettingsStore.cs:67` (`Load(string, out bool)`).
- Validador: `GameSettingsStore.ParseStrict` (`:85`), estricto a propósito:
  `FromJson` (`:34`) devuelve los valores de fábrica en vez de rechazar y con
  ese lector la puerta nunca miraba el `.bak` (defecto del 630).
- Recuperación: `AjustesConArchivoVivoCorrupto_SeCargaDesdeElRespaldo`.
- Control negativo: `AjustesConArchivoVivoSano_NoLeeElRespaldo`.

## teclas.json

- Lector: `src/Ors.Core/Settings/KeyBindingsStore.cs:197` (`Load(string, out bool)`).
- Validador: `KeyBindingsStore.FromJson` (`:141`), que ya rechazaba con
  `KeyBindingsException`; lo que faltaba era la puerta.
- Recuperación: `TeclasConArchivoVivoCorrupto_SeCargaDesdeElRespaldo`.
- Control negativo: `TeclasConArchivoVivoSano_NoLeeElRespaldo`.

## diseno.json

- Lector: `src/Ors.Core/Persistence/VesselDesignStore.cs:221` (`LoadFile(string, out bool)`).
- Validador: `VesselDesignStore.FromJson` (`:188`), que reconstruye la nave.
- Recuperación: `DisenoConArchivoVivoCorrupto_SeCargaDesdeElRespaldo`.
- Control negativo: `DisenoConArchivoVivoSano_NoLeeElRespaldo`.

## piezas.json

- Lector: `src/Ors.Core/Parts/PartLibraryFile.cs:263` (`LoadFile(string, out bool)`).
- Validador: `PartLibraryLoader.FromJson` (`:229`).
- Recuperación: `PiezasConArchivoVivoCorrupto_SeCargaDesdeElRespaldo`.
- Control negativo: `PiezasConArchivoVivoSano_NoLeeElRespaldo`.

## carrera.json

- Lector: `src/Ors.Core/Career/CareerState.cs:150` (`LoadFile(string, out bool)`).
- Validador: `CareerState.FromJson` (`:69`).
- Recuperación: `CarreraConArchivoVivoCorrupto_SeCargaDesdeElRespaldo`.
- Control negativo: `CarreraConArchivoVivoSano_NoLeeElRespaldo`.

## desafios.json

- Lector: `src/Ors.Core/Challenges/ChallengeProgress.cs:133` (`LoadFile(string, out bool)`).
- Validador: `ChallengeProgress.FromJson` (`:71`).
- Recuperación: `DesafiosConArchivoVivoCorrupto_SeCargaDesdeElRespaldo`.
- Control negativo: `DesafiosConArchivoVivoSano_NoLeeElRespaldo`.

## mejoras.json

- Lector: `src/Ors.Core/Career/CareerUpgrades.cs:176` (`LoadFile(string, CareerState, out bool)`).
- Validador: `CareerUpgrades.FromJson(string, CareerState)` (`:93`).
- Recuperación: `MejorasConArchivoVivoCorrupto_SeCargaDesdeElRespaldo`.
- Control negativo: `MejorasConArchivoVivoSano_NoLeeElRespaldo`.

## Llamadores del juego que todavía no entran por el lector nuevo

Cinco de los ocho ya leen por el núcleo, así que la corrección los alcanza sin
tocar `game/`: `GameFlow.cs:169` (ajustes), `KeyMap.cs:53` (teclas),
`Main.cs:580` (sistema), `Editor.cs:2709` (diseño), y `PartLibraryLoader` no
tiene llamador de escena. Los tres restantes leen el archivo en la capa de
juego y hay que cambiarlos para que usen el lector nuevo:

- `game/Scripts/Main.cs:791` → `CareerState.LoadFile(careerPath, out bool usado)`.
- `game/Scripts/Main.cs:807` → `CareerUpgrades.LoadFile(upgradePath, career, out bool usado)`.
- `game/Scripts/Hub.cs:118` → `ChallengeProgress.LoadFile(GameFlow.ChallengePath, out bool usado)`.

Mientras eso no se aplique, `carrera.json`, `mejoras.json` y `desafios.json`
siguen abriendo solo el vivo desde la escena, aunque el lector del núcleo ya
recupere del `.bak`.

## Por qué el script no veía estas filas (ítem 718)

Este informe no tenía ninguna tabla: las dieciséis pruebas estaban en viñetas de
prosa, y `tools/cobertura-mutacion.ps1` solo resuelve filas de tabla. La mención
en prosa exige el nombre completo `Suite.Prueba` entre backticks, y aquí los
nombres iban sueltos; por eso el diagnóstico del script era «Sin filas de
tabla: PRUEBAS-DIENTES-LECTORES.md», no una fila «no resuelta». La tabla de
arriba resuelve la suite con los ocho dientes observados; los ocho controles
negativos siguen sin fila porque no tienen mutación observada, y aparecen como
pruebas de suite auditada sin auditar.
