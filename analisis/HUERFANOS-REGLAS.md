# Reglas sin llamador de juego (ítem 406)

Barrido de los 19 miembros públicos de `src/Ors.Core` que el cruce con `game/`
dejó con llamadores sólo en pruebas. El método es el de `HUERFANOS.md`: se buscó
el miembro por nombre con comparador ordinal y se leyó el receptor de cada
aparición; un llamador interno de otra clase del núcleo descarta el huérfano
(regla del encargo).

## Recuento

| concepto | cantidad |
|---|---|
| miembros medidos | 19 |
| falsos positivos (llamador real en `src/` o `game/`) | 8 |
| falso positivo por contrato del runtime (`GetHashCode`) | 1 |
| utilidades (se quedan) | 10 |
| muertos (se borran) | 0 |
| defectos de juego (falta cableado) | 0 |
| utilidades que recuperaron llamador de producción | 2 (`SpecificEnergy`, `FuelRequired`) |

Los 8 falsos positivos tienen llamador de producción que el conteo por nombre
no podía separar: `BuildServiceShip` lo usa el menú; `TryGetRadiusScale`,
`TryGetGravityScale`, `HasFeature`, `IsMet`, `MoveOnEva`, `ConsumeOxygen` y
`EvaRules.Refuel` los llama otra clase del núcleo por dentro.

## Tabla

| miembro | archivo:línea | llamadores reales (fuera de pruebas) | veredicto | qué hice |
|---|---|---|---|---|
| `ChallengeProgress.IsFailed` | `src/Ors.Core/Challenges/ChallengeProgress.cs:144` | 0; sólo `ChallengeTests.cs:294` | utilidad (catálogo) | se queda; ya documentado con `<remarks>`. El juego lee el fallo en vivo (`Challenge.Failed`, `Main.cs:1285`); esta consulta es para la pantalla de desafíos sobre el progreso guardado. |
| `OrbitalState.SpecificEnergy` | `src/Ors.Core/Orbital/ConicOrbit.cs:32` | 0 en pruebas; ahora `ConicOrbit.TryCreate` (`ConicOrbit.cs:174`) | utilidad (regla de la órbita) | eliminé la copia inline de la fórmula en `TryCreate`; la regla tiene llamador de producción. |
| `KeplerSolver.EscapeVelocity` | `src/Ors.Core/Orbital/KeplerSolver.cs:47` | 0; 7 usos en pruebas | utilidad (catálogo) | se queda; documentado con `<remarks>`; la pantalla de datos orbitales debe mostrarla. |
| `ManoeuvreNode.FuelRequired` | `src/Ors.Core/Orbital/ManoeuvreNode.cs:128` | 0 en pruebas; ahora `ManoeuvreNode.BurnDuration` (`ManoeuvreNode.cs:123`) | utilidad (regla de la maniobra) | `BurnDuration` ahora llama a la regla en vez de repetir la cuenta del cohete. |
| `ControlTorqueRules.HasControlTorque` | `src/Ors.Core/Parts/ControlTorqueRules.cs:70` | 0; sólo `ControlTorqueTests.cs:168,189` | utilidad (predicado) | se queda; la regla real (`Authority`/`Torque`) está cableada en `FlightSimulator.cs:486`. |
| `CoverageRules.CoveredEngines` | `src/Ors.Core/Parts/CoverageRules.cs:67` | 0; sólo `CoverageTests.cs` | utilidad (lista para panel) | se queda; el rechazo al encender ya lo cubre `WhyCovered` (`CoverageRules.cs:47`). |
| `ExampleVessels.BuildServiceShip` | `src/Ors.Core/Parts/ExampleVessels.cs:62` | `game/Scripts/ExampleShips.cs:21` (grupo de método del menú) | falso positivo | sin cambio. |
| `MathUtil.LerpAngle` | `src/Ors.Core/Numerics/MathUtil.cs:62` | 0; sólo `MathTests.cs:92` | utilidad (regla 5 de `HUERFANOS.md`) | se queda. |
| `MathUtil.RoundToMultiple` | `src/Ors.Core/Numerics/MathUtil.cs:67` | 0; sólo `MathTests.cs:101-103` | utilidad (regla 5) | se queda. |
| `MathUtil.SmoothStep` | `src/Ors.Core/Numerics/MathUtil.cs:75` | 0; sólo `MathTests.cs:117-120` | utilidad (regla 5) | se queda. |
| `Vec2d.IsApproximately` | `src/Ors.Core/Numerics/Vec2d.cs:75` | 0; 11 usos en pruebas | utilidad (helper documentado) | se queda; su llamador previsto son las pruebas. |
| `Vec2d.GetHashCode` | `src/Ors.Core/Numerics/Vec2d.cs:82` | runtime (`Equals`/`IEquatable<Vec2d>`) | falso positivo | sin cambio; es el `override` que exige el contrato de igualdad. |
| `DifficultyPreset.TryGetRadiusScale` | `src/Ors.Core/Career/DifficultyPreset.cs:232` | `SolarSystem.cs:351` (`Add` → `Scaling.ApplyRadius`, `SolarSystem.cs:52`) | falso positivo | sin cambio; llamador interno del núcleo. |
| `DifficultyPreset.TryGetGravityScale` | `src/Ors.Core/Career/DifficultyPreset.cs:236` | `SolarSystem.cs:367` (`Add` → `Scaling.ApplyGravity`, `SolarSystem.cs:53`) | falso positivo | sin cambio; llamador interno del núcleo. |
| `UpgradeRules.HasFeature` | `src/Ors.Core/Career/UpgradeRules.cs:95` | `PrecisionLandingRules.cs:38` → `Main.cs:274` | falso positivo | sin cambio; la cadena llega al juego por `ToleranceMultiplier`. |
| `ChallengeStep.IsMet` | `src/Ors.Core/Challenges/ChallengeStep.cs:52` | `Challenge.cs:201` | falso positivo | sin cambio; es el bucle de avance del desafío. |
| `CrewMember.MoveOnEva` | `src/Ors.Core/Crew/CrewMember.cs:197` | `EvaRules.cs:508` | falso positivo | sin cambio; integración EVA. |
| `CrewMember.ConsumeOxygen` | `src/Ors.Core/Crew/CrewMember.cs:295` | `EvaRules.cs:513` | falso positivo | sin cambio; integración EVA. |
| `EvaRules.Refuel` | `src/Ors.Core/Crew/EvaRules.cs:442` | `EvaRules.cs:277` (`Return`) | falso positivo | sin cambio; reingreso EVA. |

## Qué se borró

Nada. Ninguno de los 19 quedó sin llamador ni siquiera en pruebas, y ninguno
duplica un camino que funcione distinto. Los dos que sí tenían una copia inline
(`SpecificEnergy`, `FuelRequired`) se arreglaron reusando la regla, no borrándola.

## Qué se cableó

No hay cableado de juego: ninguna de las 10 utilidades describe una mecánica que
el jugador esté perdiendo. Las dos reglas que el núcleo repetía inline ahora se
llaman desde el camino de producción:

- `src/Ors.Core/Orbital/ConicOrbit.cs:174`: `double specificEnergy = state.SpecificEnergy(gravitationalParameter);` (antes, la fórmula `v²/2 - mu/r` copiada a mano).
- `src/Ors.Core/Orbital/ManoeuvreNode.cs:123`: `return FuelRequired(isp, initialMass) / massFlow;` (antes, `initialMass - finalMass` recalculado dentro de `BurnDuration`).

No hay rojo posible en estos dos cambios: sustituyen una fórmula idéntica por la
llamada a la regla, así que el comportamiento observable no cambia. La
equivalencia ya está fijada por `DuracionDeQuema_SigueLaEcuacionDelCohete`
(`ManoeuvreTests.cs:174-204`), que comprueba `BurnDuration` y `FuelRequired`
contra la ecuación del cohete, y por las pruebas orbitales que pasan por
`TryCreate`. Se declara la excepción de test-first por cambio no conductual.

## Evidencia

`text
dotnet build Ors.slnx -v q --nologo
  Compilación correcta.
  1 Advertencia(s)
  0 Errores

dotnet test tests\Ors.Core.Tests\Ors.Core.Tests.csproj --no-build --nologo --filter "FullyQualifiedName~ManoeuvreTests|FullyQualifiedName~OrbitalTests|FullyQualifiedName~BandaParabolicaTests|FullyQualifiedName~OrbitalPropertyTests"
  Correctas! - Con error: 0, Superado: 36, Omitido: 0, Total: 36, Duración: 161 ms - Ors.Core.Tests.dll (net8.0)

dotnet test --no-build --nologo
  Correctas! - Con error: 0, Superado: 817, Omitido: 0, Total: 817, Duración: 1 s - Ors.Core.Tests.dll (net8.0)

Godot_v4.7.2-stable_mono_win64_console.exe --headless --path game -- --mixed-test
  MIXEDTEST OK
  EXIT=0
`

## Límites

- El conteo es por nombre y receptor, como el resto de `HUERFANOS.md`; un
  homónimo de otro tipo podría tapar un huérfano. Los nombres de esta lista son
  largos y específicos, y cada fila se leyó en su contexto.
- `IsFailed` y `EscapeVelocity` siguen sin llamador de juego: se quedan como
  catálogo documentado (grupo (c) del 260), no como defecto, porque el
  comportamiento que describen ya se aplica por otro camino (`Challenge.Update`
  marca el fallo; la velocidad de escape se usa para armar escenarios de prueba
  y la pantalla de datos orbitales la mostrará).
