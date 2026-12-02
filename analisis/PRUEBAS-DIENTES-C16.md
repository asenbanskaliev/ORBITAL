# Pruebas dientes de C16: mutación ampliada

Ítem 587. Tres frentes en un solo worktree: (1) el superviviente **R13** —las
llamadas que leen `FlightSimulator.MaxPhysicsStep`—, (2) las **siete suites de
fuzzing de C15** (`Fuzz*Tests`), que eran las únicas sin ninguna fila de
auditoría, y (3) los caminos que el ítem 576 declaró no ejecutados:
`FlightSimulator.cs:795`, `:1140`, `:799` y el mundo.

Método por fila: una edición en `src/Ors.Core/`; `dotnet build` del `.csproj`
**absoluto** de pruebas con `-t:Rebuild`; `dotnet test` del mismo `.csproj` con
`--no-build` y `--filter` del área; restauración escribiendo de vuelta el texto
original y `-t:Rebuild` antes de la mutación siguiente. Nunca hubo dos mutaciones
a la vez. **Trece mutaciones distintas, quince corridas y quince restauraciones**
(la del paso se corrió tres veces: la suite completa, y otra vez por cada aserción
agregada); el agregado de `src/` volvió al de la línea base (ver el cierre).

Lo que el encargo daba por cierto —«mutar el paso de 0,05 a 0,5 no hace caer
ninguna prueba»— **ya no es cierto**. La mutación A, sola, pone en rojo **14
pruebas de 11 suites**. Lo que sí quedaba abierto es más chico y está abajo: dos
pruebas que leían el paso y no caían (`ControlSurfaceTests` y
`BuoyancyTests.AmerizarYaNoCongelaLaNave`) y el recuento por camino, que ahora
tiene testigo en los cuatro.

## Los cuatro caminos del paso de física

`MaxPhysicsStep` se lee en dos lugares de `src/`: `FlightSimulator.cs:514`
(el bucle de `AdvancePhysics`) y, de forma indirecta, `WindowJump.cs:55`
(`MaxJumpSeconds = MaxPhysicsStep * RailsSpeed(10)`). Los cuatro caminos que el
encargo nombra se cubren así:

| camino | dónde se ejerce | testigo observado |
|---|---|---|
| integración | `FlightSimulator.cs:514`, el bucle de subpasos | `FlightPropertyTests.CaidaLibreSinAtmosfera_...` (fila 2) |
| rieles | `WindowJump.cs:55`, el tope de warp de la escalera de rieles | `WindowJumpTests.TopeDeWarp_EsUnPasoEnElEscalonMasAlto` (fila 3) |
| predicción | la conica que el vuelo tiene que seguir: `FlightSimulator.cs:358` (`CurrentOrbit`) contra el estado integrado | `FlightTests.OrbitaCircularEnFisica_SeMantieneEstable` (fila 4) |
| calor | el `dt` que llega a `ThermalModel` desde el mismo bucle | `ThermalTests.EnElVacio_LaPerdidaAcumuladaSigueLaLeyDelOriginal` (fila 5) |

`TrajectoryPredictor` **no** lee el paso: propaga con `ConicOrbit.StateAt` y no
integra. Una mutación de `MaxPhysicsStep` no puede hacerlo caer por construcción,
y por eso el camino «predicción» se mide contra la conica del vuelo
(`OrbitaCircularEnFisica_...`), que es el único lugar donde una predicción y una
integración se comparan de verdad.

## Tabla

`rama` es el código mutado; `corrida` cita la línea de la aserción que falló con
el archivo de prueba de hoy. Las citas de `rojo observado` van recortadas con `···`
donde la salida repite la misma entrada.

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 1 | BuoyancyTests | BuoyancyTests.UnaNaveLigera_FlotaYNoSeHunde | `Physics/FlightSimulator.cs:82` el paso de física | `MaxPhysicsStep = 0.05` → `0.5` | FALLO en `BuoyancyTests.cs:92` | `Assert.InRange Failure: Value not in range` / `Range: (-2 - 1)` / `Actual: -3,2324388629494933` | muerde |
| 2 | FlightPropertyTests | FlightPropertyTests.CaidaLibreSinAtmosfera_ConservaLaEnergiaEspecificaEnDoscientosPasos | `Physics/FlightSimulator.cs:82` el paso de física | `MaxPhysicsStep = 0.05` → `0.5` | FALLO en `FlightPropertyTests.cs:265` | `el tramo de 0,5 s suma 1,250E+000 J/kg contra 1,251E-001 J/kg en 200 pasos de 0,05 s: factor 9,995 (limite 3, o sea un paso real de hasta 0,15 s)` | muerde |
| 3 | WindowJumpTests | WindowJumpTests.TopeDeWarp_EsUnPasoEnElEscalonMasAlto | `Physics/FlightSimulator.cs:82` el paso de física | `MaxPhysicsStep = 0.05` → `0.5` | FALLO en `WindowJumpTests.cs:148` | `Assert.Equal Failure: Values differ` / `Expected: 250000` / `Actual: 2500000` | muerde |
| 4 | FlightTests | FlightTests.OrbitaCircularEnFisica_SeMantieneEstable | `Physics/FlightSimulator.cs:82` el paso de física | `MaxPhysicsStep = 0.05` → `0.5` | FALLO en `FlightTests.cs:96` | `Assert.InRange Failure: Value not in range` / `Range: (-10 - 10)` / `Actual: -28,202769311028533` | muerde |
| 5 | ThermalTests | ThermalTests.EnElVacio_LaPerdidaAcumuladaSigueLaLeyDelOriginal | `Physics/FlightSimulator.cs:82` el paso de física | `MaxPhysicsStep = 0.05` → `0.5` | FALLO en `ThermalTests.cs:568` | `Assert.Equal Failure: Values are not within 0 decimal places` / `Expected: 43 (rounded from 42,742108578650459)` / `Actual: 41 (rounded from 41,17394243108032)` | muerde |
| 6 | ControlSurfaceTests | ControlSurfaceTests.ConAtmosfera_ElSimuladorTraeLaDensidadYLaAletaGeneraPar | `Physics/FlightSimulator.cs:82` el paso de física | `MaxPhysicsStep = 0.05` → `0.5` | FALLO en `ControlSurfaceTests.cs:144` (aserción agregada en este ítem) | `Assert.Equal Failure: Values are not within 12 decimal places` / `Expected: 0,038710735985000001` / `Actual: 0,38710735985400002` | muerde (nació verde: cerró con aserción) |
| 7 | ControlTorqueTests | ControlTorqueTests.ElParDelPaso_EsLaAutoridadPorElTiempo | `Physics/FlightSimulator.cs:82` el paso de física | `MaxPhysicsStep = 0.05` → `0.5` | FALLO en `ControlTorqueTests.cs:231` | `Assert.Equal Failure: Values are not within 9 decimal places` / `Expected: 0,037499999999999999` / `Actual: 0,375` | muerde |
| 8 | TractionTests | TractionTests.EnUnaPendiente_LaRuedaNecesitaMasTraccionParaSubir | `Physics/FlightSimulator.cs:82` el paso de física | `MaxPhysicsStep = 0.05` → `0.5` | FALLO en `TractionTests.cs:580` | `Assert.Equal Failure: Values are not within 7 decimal places` / `Expected: 4,7057538000000001` / `Actual: 4,7057693` | muerde |
| 9 | DebrisTests | DebrisTests.ElEscombro_ArrancaConLaVelocidadDelPunto | `Physics/FlightSimulator.cs:82` el paso de física | `MaxPhysicsStep = 0.05` → `0.5` | FALLO en `DebrisTests.cs:175` | `Assert.Single Failure: The collection contained 2 items` / `Collection: [Debris { ··· Part = capsule_small#1@(0,0) }, Debris { ··· Part = tank_2x4#2@(0,2) }]` | muerde |
| 10 | PartIntegrityTests | PartIntegrityTests.DosGolpesSuaves_RompenLoQueUnoFuerte | `Physics/FlightSimulator.cs:82` el paso de física | `MaxPhysicsStep = 0.05` → `0.5` | FALLO en `PartIntegrityTests.cs:140` | `un solo golpe suave no tiene que soltar la pieza` | muerde |
| 11 | PartIntegrityTests | PartIntegrityTests.UnGolpeSobreElUmbralCatastrofico_DestruyeLaNaveAunqueElMandoNoToqueElSuelo | `Physics/FlightSimulator.cs:82` el paso de física | `MaxPhysicsStep = 0.05` → `0.5` | FALLO en `PartIntegrityTests.cs:228` | `el mando quedo por encima del suelo: lo destruyo el umbral, no la perdida del mando` | muerde |
| 12 | RelativeImpactTests | RelativeImpactTests.DescensoSuaveSobreLaTierra_AterrizaEntero | `Physics/FlightSimulator.cs:82` el paso de física | `MaxPhysicsStep = 0.05` → `0.5` | FALLO en `RelativeImpactTests.cs:98` | `Assert.InRange Failure: Value not in range` / `Range: (3 - 5)` / `Actual: 7,847145025883707` | muerde |
| 13 | RelativeImpactTests | RelativeImpactTests.AmerizajeSuaveSobreLaTierra_ConservaLaMasa | `Physics/FlightSimulator.cs:82` el paso de física | `MaxPhysicsStep = 0.05` → `0.5` | FALLO en `RelativeImpactTests.cs:146` | `Assert.InRange Failure: Value not in range` / `Range: (3 - 5)` / `Actual: 7,8472560122989652` | muerde |
| 14 | RelativeImpactTests | RelativeImpactTests.ImpactoFuerteSobreLaTierra_SigueDestruyendo | `Physics/FlightSimulator.cs:82` el paso de física | `MaxPhysicsStep = 0.05` → `0.5` | FALLO en `RelativeImpactTests.cs:129` | `Assert.InRange Failure: Value not in range` / `Range: (38 - 44)` / `Actual: 44,318431541943461` | muerde |
| 15 | WaterTests | WaterTests.EnElMar_UnImpactoQueDestruiriaEnTierraAmeriza | `Physics/FlightSimulator.cs:82` el paso de física | `MaxPhysicsStep = 0.05` → `0.5` | FALLO en `WaterTests.cs:91` | `15 m/s contra el suelo tiene que destruir la nave` | muerde |
| 16 | WaterTests | WaterTests.EnElMar_UnGolpeSobreElUmbralDeTierra_Ameriza | `Physics/FlightSimulator.cs:795` la tolerancia del agua de la nave | `isWater ? CrashSpeed * CurrentBody.WaterImpactMultiplier: CrashSpeed` → `CrashSpeed` | FALLO en `WaterTests.cs:146` | `Assert.False Failure` / `Expected: False` / `Actual: True` | muerde |
| 17 | WaterTests | WaterTests.EnElMar_UnImpactoQueDestruiriaEnTierraAmeriza | `Physics/FlightSimulator.cs:1140` la tolerancia del agua por pieza | `tolerance *= CurrentBody.WaterImpactMultiplier;` → bloque desactivado | FALLO en `WaterTests.cs:100` | `Assert.False Failure` / `Expected: False` / `Actual: True` | muerde |
| 18 | BuoyancyTests | BuoyancyTests.UnaNaveLigera_FlotaYNoSeHunde | `Physics/FlightSimulator.cs:1140` la tolerancia del agua por pieza | `tolerance *= CurrentBody.WaterImpactMultiplier;` → bloque desactivado | FALLO en `BuoyancyTests.cs:86` | `Assert.Equal Failure: Values differ` / `Expected: Splashed` / `Actual: Destroyed` | muerde |
| 19 | PartIntegrityTests | PartIntegrityTests.UnGolpeSobreElUmbralCatastrofico_DestruyeLaNaveAunqueElMandoNoToqueElSuelo | `Physics/FlightSimulator.cs:799` el umbral catastrófico | `impactSpeed > tolerance * CatastrophicImpactFactor` → `··· * CatastrophicImpactFactor * 10.0` | FALLO en `PartIntegrityTests.cs:225` | `el impacto sobre el umbral destruye la nave; modo=Landed` | muerde |
| 20 | RelativeImpactTests | RelativeImpactTests.CuerpoSinRotacion_MideLaVelocidadDelCuerpoRigido | `Physics/FlightSimulator.cs:799` el umbral catastrófico | `impactSpeed > tolerance * CatastrophicImpactFactor` → `··· * CatastrophicImpactFactor * 10.0` | FALLO en `RelativeImpactTests.cs:166` | `Assert.True Failure` / `Expected: True` / `Actual: False` | muerde |
| 21 | RailsWaterTests | RailsWaterTests.LaSuperficieDelMar_EstaSobreElNivelDelTerreno | `World/SolarSystem.cs:203` la superficie que cuenta el agua | `body.Radius + Math.Max(TerrainHeightAt(...), body.SeaLevel ?? -inf)` → `body.Radius + TerrainHeightAt(...)` | FALLO en `RailsWaterTests.cs:122` | `Assert.Equal Failure: Values are not within 6 decimal places` / `Expected: 100400` / `Actual: 100055,970824` | muerde |
| 22 | WaterTests | WaterTests.LaSuperficieDelMarTapaElTerreno | `World/SolarSystem.cs:203` la superficie que cuenta el agua | `body.Radius + Math.Max(TerrainHeightAt(...), body.SeaLevel ?? -inf)` → `body.Radius + TerrainHeightAt(...)` | FALLO en `WaterTests.cs:175` | `Assert.Equal Failure: Values are not within 6 decimal places` | muerde |
| 23 | FuzzSaveGameTests | FuzzSaveGameTests.CampanaDePartidas_SoloRechazaConSaveGameException | `Persistence/SaveGame.cs:1042` la guarda de la nave nula | `if (save.Vessel is null)` → `if (false)` | FALLO en `FuzzSaveGameTests.cs:92` | `SaveGameService.Load: 1 caso(s) fuera del contrato (semilla 20261201, 100 casos).` / `nulo-Vessel: ··· excepción inesperada NullReferenceException` | muerde |
| 24 | FuzzVesselDesignTests | FuzzVesselDesignTests.CampanaDeDisenos_SoloRechazaConDesignException | `Persistence/VesselDesignStore.cs:96` la guarda de la lista de piezas | `if (design.Parts is null \|\| design.Parts.Count == 0)` → `if (design.Parts.Count == 0)` | FALLO en `FuzzVesselDesignTests.cs:79` | `VesselDesignStore.FromJson: 1 caso(s) fuera del contrato (semilla 20261201, 100 casos).` / `nulo-Parts: ··· excepción inesperada NullReferenceException` | muerde |
| 25 | FuzzPartLibraryTests | FuzzPartLibraryTests.CampanaDeCatalogos_SoloRechazaConPartLibraryException | `Parts/PartLibraryFile.cs:221` el envoltorio de `JsonException` | `catch (JsonException error) { throw new PartLibraryException(···); }` → `catch (JsonException) { throw; }` | FALLO en `FuzzPartLibraryTests.cs:100` | `PartLibraryLoader.FromJson: 55 caso(s) fuera del contrato (semilla 20261201, 100 casos).` / `vacio: ··· excepción inesperada JsonException: The input does not contain any JSON tokens.` | muerde |
| 26 | FuzzKeyBindingsTests | FuzzKeyBindingsTests.CampanaDeTeclas_SoloRechazaConKeyBindingsExceptionYDejaElMapaCompleto | `Settings/KeyBindings.cs:439` la reparación de la tecla reservada | `if (value is not null && !IsReserved(value))` → `if (value is not null)` | FALLO en `FuzzKeyBindingsTests.cs:122` | `KeyBindingsStore.FromJson: 4 caso(s) fuera del contrato (semilla 20261201, 100 casos).` / `tecla-reservada: ··· la acción TimeWarpDown quedó con la tecla reservada 'M'` | muerde |
| 27 | FuzzCareerTests | FuzzCareerTests.CampanaDeCarrera_SoloRechazaConCareerExceptionYDejaElEstadoValido | `Career/CareerState.cs:163` la deduplicación del desbloqueo | `if (!IsUnlocked(part.Id))` → `if (true)` | FALLO en `FuzzCareerTests.cs:110` | `CareerState.FromJson: 1 caso(s) fuera del contrato (semilla 20261201, 100 casos).` / `desbloqueo-repetido: ··· el desbloqueo 'tank_1x2' quedó repetido` | muerde |
| 28 | FuzzChallengeProgressTests | FuzzChallengeProgressTests.CampanaDeDesafios_SoloRechazaConChallengeExceptionYDejaElProgresoCoherente | `Challenges/ChallengeProgress.cs:114` la guarda del desafío repetido | `if (progress.Find(entry.ChallengeId) is not null)` → `if (false)` | FALLO en `FuzzChallengeProgressTests.cs:152` | `ChallengeProgress.FromJson: 1 caso(s) fuera del contrato (semilla 20261201, 100 casos).` / `desafio-repetido: ··· el desafío 'challenge_return' quedó repetido` | muerde |
| 29 | FuzzGameSettingsTests | FuzzGameSettingsTests.CampanaDeAjustes_NuncaLanzaYDejaTodoDentroDeRango | `Settings/GameSettings.cs:143` el recorte del volumen | `System.Math.Clamp(clamped.MasterVolume, 0.0, 1.0)` → `clamped.MasterVolume` | FALLO en `FuzzGameSettingsTests.cs:79` | `GameSettingsStore.FromJson: 3 caso(s) fuera del contrato (semilla 20261201, 100 casos).` / `volumen-fuera-de-rango: ··· el volumen quedó en 8` | muerde |
| 30 | BuoyancyTests | BuoyancyTests.AmerizarYaNoCongelaLaNave | `Physics/FlightSimulator.cs:82` el paso de física | `MaxPhysicsStep = 0.05` → `0.5` | FALLO en `BuoyancyTests.cs:192` (aserción agregada en este ítem) | `Assert.Equal Failure: Values are not within 6 decimal places` / `Expected: 20 (rounded from 20)` / `Actual: 200 (rounded from 200)` | muerde (nació verde: cerró con aserción) |

## Las dos aserciones que cerraron huecos del paso

Dos pruebas leían el paso y no caían, y las dos se cerraron con una aserción, sin
casos nuevos.

**`ControlSurfaceTests`** era la única de las seis suites que leen
`MaxPhysicsStep` sin ninguna prueba que cayera: sus cinco llamadas pasan el valor
mutado a `AdvancePhysics` y las aserciones que las rodean miran el signo del giro
y la existencia del par, que son invariantes de escala. La fila 6 la cierra en
`ControlSurfaceTests.ConAtmosfera_ElSimuladorTraeLaDensidadYLaAletaGeneraPar`:

`csharp
        // El par es un dato del paso: una llamada al simulador gira la nave lo
        // que dictan el par y el paso documentado, 0,05 s. El paso va escrito
        // como literal a proposito: pedirlo con FlightSimulator.MaxPhysicsStep
        // deja la constante fuera de la prueba (el diente corto del item 339) y
        // mutar el tope a 0,5 s dejaba este caso verde (item 587).
        var reference = InAtmosphere(WithFin);
        reference.TurnAxis = 1.0;
        reference.AdvancePhysics(0.05);

        Assert.Equal(reference.RigidBody.AngularVelocity, air.RigidBody.AngularVelocity, 12);
`

Ninguna prueba nueva, ningún caso nuevo: la misma prueba, una aserción. Con el
paso en 0,05 las dos corridas dan el mismo giro; con el paso mutado a 0,5 la
llamada que pide el tope avanza diez veces más y el rojo es exacto (0,0387 contra
0,3871).

**`BuoyancyTests.AmerizarYaNoCongelaLaNave`** lee el paso en sus dos bucles
(`:162` y `:181`) y sobrevivió a la mutación: afirma el modo, que la nave no se
congela y que queda en reposo, y con `dt = 0,5` flota igual. Lo que cambiaba en
silencio era la ventana de asentamiento —400 pasos de 0,05 son 20 s; con el tope
mutado son 200 s—, así que la fila 30 fija esa ventana con un literal:

`csharp
        double settleStart = sim.Time;

        for (int i = 0; i < 400; i++)
        {
            sim.AdvancePhysics(FlightSimulator.MaxPhysicsStep);
            lowest = System.Math.Min(lowest, sim.Altitude);
        }

        // La ventana de asentamiento son veinte segundos: 400 pasos del paso
        // documentado, 0,05 s. El literal va acá a proposito, porque las dos
        // llamadas de arriba leen el tope del simulador y con el tope mutado a
        // 0,5 s la ventana se vuelve diez veces mas larga sin que nada lo note
        // (diente corto del item 339, cerrado en el 587).
        Assert.Equal(20.0, sim.Time - settleStart, 6);
`

## Mutaciones que no cayeron

| # | rama | mutación | qué se observó | por qué no cuenta como diente |
|---|---|---|---|---|
| S1 | `Career/CareerState.cs:131` la conversión del desbloqueo inexistente | `career.Unlock(partId);` → `if (PartCatalog.Find(partId) is not null) { career.Unlock(partId); }` | **VERDE**: `Correctas! - Con error: 0, Superado: 3, Omitido: 0, Total: 3, Duración: 141 ms` | **equivalente respecto del oráculo declarado**: la campaña afirma que un estado *aceptado* no deja identificadores que no existan en el catálogo (`FuzzCareerTests.cs:196-199`), y descartar la pieza desconocida cumple eso. El cambio de comportamiento —aceptar en silencio un archivo con una pieza inexistente en lugar de rechazarlo— no es parte de lo que la campaña mide |

Las otras doce mutaciones cayeron; no hubo ninguna inválida (todas compilaron y
ninguna rompió el arnés).

## Llamadas que leen el paso y no caen

De las 29 llamadas de `tests/` que leen `FlightSimulator.MaxPhysicsStep`, la
mutación A pone en rojo al menos una prueba en las **seis** suites. Eso no
significa que cada llamada esté vigilada: la llamada lee el tope, así que el paso
más grueso entra por ella sin aviso, y lo que decide si la prueba cae es la
aserción que la rodea. Las llamadas que siguen sin caer son las que comparan dos
simuladores o dos direcciones —el factor común del paso se cancela—. Se declaran
con su línea y su motivo; **no** son un diente.

| # | archivo de prueba | llamadas | cuáles caen | motivo de las que no caen |
|---|---|---|---|---|
| D1 | `ControlSurfaceTests` | `:126`, `:164`, `:175`, `:221`, `:233` | `:126` (fila 6, con aserción de este ítem) | `:164` y `:175` comparan `positive` contra `negative` (el signo se conserva); `:221` compara aire contra vacío (decide la densidad, no el paso); `:233` mide el par publicado, no el giro acumulado |
| D2 | `ControlTorqueTests` | `:65`, `:74`, `:99`, `:116`, `:127`, `:143`, `:229`, `:239`, `:294`, `:300` | `:229` (fila 7) | las demás comparan dos simuladores entre sí (con y sin pieza, saturado contra libre, con y sin aleta): el factor común del paso se cancela |
| D3 | `TractionTests` | `:125`, `:407`, `:416`, `:431`, `:451`, `:463`, `:507`, `:573`, `:665` | `:573` (fila 8) | `:507` y `:665` calculan su propio `step` a partir del tope mutado, así que la prueba se mueve con él; `:407`, `:416`, `:431`, `:451` y `:463` afirman la publicación de un motivo, no una cifra de vuelo |
| D4 | `DebrisTests` | `:70`, `:167` | `:167` (fila 9) | `:70` es el ayudante `AdvanceUntilDebris`, que corta en el primer escombro: un paso más grueso mueve el instante del impacto, no la regla |
| D5 | `BuoyancyTests` | `:162`, `:181` | `:162` y `:181` (fila 30, con aserción de este ítem) | ninguna: las dos son de `AmerizarYaNoCongelaLaNave`, que sobrevivía porque afirmaba el modo y el reposo; la ventana de asentamiento se fijó en la fila 30 |
| D6 | `WindowJumpTests` | `:150` | `:150` (fila 3) | ninguna: es la única llamada de la suite y cae, porque la prueba fija el tope con el literal `250_000.0` en `:148` |

Un detalle que conviene no perder: la prueba de `BuoyancyTests` que cae con la
mutación sola (`UnaNaveLigera_FlotaYNoSeHunde`, fila 1) **no** lee el paso —avanza
20 s con un literal en `:84`—; la que lo lee es la fila 30.

Y las **10 llamadas de `game/Scripts`** (`SelfTest.Fleet` 1, `SelfTest.Flight` 4,
`SelfTest.Hud` 3, `SelfTest.World` 2) siguen fuera del alcance de `dotnet test`:
son autotests de escena y esta unidad no lanzó Godot (ver «Lo que no se hizo»).

## Evidencia literal

Línea base antes de la primera mutación:

`text
dotnet test <repo>-worktrees\ors-c16-mutacion\tests\Ors.Core.Tests\Ors.Core.Tests.csproj
  Correctas! - Con error:     0, Superado:  1097, Omitido:    10, Total:  1107, Duración: 2 s - Ors.Core.Tests.dll (net8.0)
`

Mutación A, suite completa (`MaxPhysicsStep = 0.05` → `0.5`):

`text
Con error! - Con error:    14, Superado:  1083, Omitido:    10, Total:  1107, Duración: 2 s - Ors.Core.Tests.dll (net8.0)
[xUnit.net 00:00:00.32]     Ors.Core.Tests.BuoyancyTests.UnaNaveLigera_FlotaYNoSeHunde [FAIL]
[xUnit.net 00:00:00.32]     Ors.Core.Tests.FlightPropertyTests.CaidaLibreSinAtmosfera_ConservaLaEnergiaEspecificaEnDoscientosPasos [FAIL]
[xUnit.net 00:00:00.45]     Ors.Core.Tests.RelativeImpactTests.AmerizajeSuaveSobreLaTierra_ConservaLaMasa [FAIL]
[xUnit.net 00:00:00.46]     Ors.Core.Tests.RelativeImpactTests.DescensoSuaveSobreLaTierra_AterrizaEntero [FAIL]
[xUnit.net 00:00:00.46]     Ors.Core.Tests.RelativeImpactTests.ImpactoFuerteSobreLaTierra_SigueDestruyendo [FAIL]
[xUnit.net 00:00:00.52]     Ors.Core.Tests.WaterTests.EnElMar_UnImpactoQueDestruiriaEnTierraAmeriza [FAIL]
[xUnit.net 00:00:00.59]     Ors.Core.Tests.PartIntegrityTests.DosGolpesSuaves_RompenLoQueUnoFuerte [FAIL]
[xUnit.net 00:00:00.60]     Ors.Core.Tests.DebrisTests.ElEscombro_ArrancaConLaVelocidadDelPunto [FAIL]
[xUnit.net 00:00:00.61]     Ors.Core.Tests.PartIntegrityTests.UnGolpeSobreElUmbralCatastrofico_DestruyeLaNaveAunqueElMandoNoToqueElSuelo [FAIL]
[xUnit.net 00:00:00.71]     Ors.Core.Tests.WindowJumpTests.TopeDeWarp_EsUnPasoEnElEscalonMasAlto [FAIL]
[xUnit.net 00:00:00.72]     Ors.Core.Tests.TractionTests.EnUnaPendiente_LaRuedaNecesitaMasTraccionParaSubir [FAIL]
[xUnit.net 00:00:00.73]     Ors.Core.Tests.ControlTorqueTests.ElParDelPaso_EsLaAutoridadPorElTiempo [FAIL]
[xUnit.net 00:00:00.81]     Ors.Core.Tests.ThermalTests.EnElVacio_LaPerdidaAcumuladaSigueLaLeyDelOriginal [FAIL]
[xUnit.net 00:00:01.68]     Ors.Core.Tests.FlightTests.OrbitaCircularEnFisica_SeMantieneEstable [FAIL]
`

Mutación A otra vez, con la aserción nueva de `ControlSurfaceTests` puesta:

`text
--filter "FullyQualifiedName~ControlSurfaceTests"
[xUnit.net 00:00:00.73]     Ors.Core.Tests.ControlSurfaceTests.ConAtmosfera_ElSimuladorTraeLaDensidadYLaAletaGeneraPar [FAIL]
Con error! - Con error:     1, Superado:     8, Omitido:     0, Total:     9, Duración: 128 ms
  Mensaje de error:
  Assert.Equal Failure: Values are not within 12 decimal places
  Expected: 0,038710735985000001 (rounded from 0,038710735985375715)
  Actual:   0,38710735985400002 (rounded from 0,3871073598537571)
`

Mutación A otra vez, con la aserción nueva de `BuoyancyTests` puesta:

`text
--filter "FullyQualifiedName~BuoyancyTests"
[xUnit.net 00:00:01.05]     Ors.Core.Tests.BuoyancyTests.UnaNaveLigera_FlotaYNoSeHunde [FAIL]
[xUnit.net 00:00:01.06]     Ors.Core.Tests.BuoyancyTests.AmerizarYaNoCongelaLaNave [FAIL]
Con error! - Con error:     2, Superado:     2, Omitido:     0, Total:     4, Duración: 172 ms
  Mensaje de error:
  Assert.Equal Failure: Values are not within 6 decimal places
  Expected: 20 (rounded from 20)
  Actual:   200 (rounded from 200)
`

Mutaciones W (los caminos que el 576 no ejecutó):

`text
#:795  tolerancia del agua de la nave -> CrashSpeed
--filter "FullyQualifiedName~WaterTests"
[xUnit.net 00:00:00.85]     Ors.Core.Tests.WaterTests.EnElMar_UnGolpeSobreElUmbralDeTierra_Ameriza [FAIL]
Con error! - Con error:     1, Superado:    10, Omitido:     0, Total:    11, Duración: 183 ms

#:1140  tolerancia del agua por pieza, bloque desactivado
--filter "FullyQualifiedName~WaterTests|~RelativeImpactTests|~BuoyancyTests|~PartIntegrityTests"
[xUnit.net 00:00:01.08]     Ors.Core.Tests.WaterTests.EnElMar_UnImpactoQueDestruiriaEnTierraAmeriza [FAIL]
[xUnit.net 00:00:01.08]     Ors.Core.Tests.BuoyancyTests.UnaNaveLigera_FlotaYNoSeHunde [FAIL]
[xUnit.net 00:00:01.08]     Ors.Core.Tests.BuoyancyTests.AmerizarYaNoCongelaLaNave [FAIL]
[xUnit.net 00:00:01.08]     Ors.Core.Tests.WaterTests.Amerizado_NoSePuedeDespegar [FAIL]
[xUnit.net 00:00:01.08]     Ors.Core.Tests.WaterTests.LaSuperficieDelMarTapaElTerreno [FAIL]
[xUnit.net 00:00:01.08]     Ors.Core.Tests.WaterTests.EnElMar_UnGolpeSobreElUmbralDeTierra_Ameriza [FAIL]
Con error! - Con error:     6, Superado:    21, Omitido:     0, Total:    27, Duración: 233 ms

#:799  umbral catastrofico x10
--filter "FullyQualifiedName~PartIntegrityTests|~WaterTests|~RelativeImpactTests"
[xUnit.net 00:00:01.01]     Ors.Core.Tests.RelativeImpactTests.CuerpoSinRotacion_MideLaVelocidadDelCuerpoRigido [FAIL]
[xUnit.net 00:00:01.05]     Ors.Core.Tests.PartIntegrityTests.UnGolpeSobreElUmbralCatastrofico_DestruyeLaNaveAunqueElMandoNoToqueElSuelo [FAIL]
Con error! - Con error:     2, Superado:    21, Omitido:     0, Total:    23, Duración: 248 ms

# SolarSystem.cs:203  la superficie que cuenta el agua
--filter "FullyQualifiedName~WaterTests|~BuoyancyTests|~WorldTests"
[xUnit.net 00:00:02.07]     Ors.Core.Tests.RailsWaterTests.LaSuperficieDelMar_EstaSobreElNivelDelTerreno [FAIL]
[xUnit.net 00:00:02.08]     Ors.Core.Tests.BuoyancyTests.UnaNaveMuyPesada_SeHunde [FAIL]
[xUnit.net 00:00:02.10]     Ors.Core.Tests.BuoyancyTests.UnaNaveLigera_FlotaYNoSeHunde [FAIL]
[xUnit.net 00:00:02.11]     Ors.Core.Tests.WaterTests.LaSuperficieDelMarTapaElTerreno [FAIL]
[xUnit.net 00:00:02.11]     Ors.Core.Tests.BuoyancyTests.AmerizarYaNoCongelaLaNave [FAIL]
Con error! - Con error:     5, Superado:    29, Omitido:     0, Total:    34, Duración: 528 ms
`

## Recuento al cerrar

| veredicto | mutaciones | filas |
|---|---:|---:|
| detectadas (al menos un rojo observado) | 12 | 30 |
| supervivientes | 1 (S1) | 0 |
| equivalentes (justificadas por el dominio) | 1 (S1, la misma) | 0 |
| inválidas (no compilan o rompen el arnés) | 0 | 0 |
| **total** | **13** | **30** |

De las 30 filas, dieciséis salen de una sola mutación (el paso de física: la suite
completa más las dos corridas con las aserciones nuevas) y siete son la primera
fila de cada suite de fuzzing de C15. Después de este informe el índice pasa de
**129 / 136** a **136 / 136** suites con al menos una auditoría, las siete
`Fuzz*Tests` dejan de figurar como no auditadas y las pruebas con mutación
observada pasan de **397** a **411**.

## `src/` idéntico

`text
src, 106 archivos.cs, SHA-256 agregado antes de la primera mutación: 3366369C2A08E208CCBD69BB6EFD41C3460C5DAA5D75DEA34E9D1B3A27D2BDD0
src, 106 archivos.cs, SHA-256 agregado al cerrar:                    3366369C2A08E208CCBD69BB6EFD41C3460C5DAA5D75DEA34E9D1B3A27D2BDD0
`

El agregado es el SHA-256 de la concatenación, en orden de ruta, de los SHA-256
en hexadecimal de cada `.cs` de `src/` (sin `bin/` ni `obj/`), unidos por salto de
línea.

## Cierre

`text
dotnet test <repo>-worktrees\ors-c16-mutacion\tests\Ors.Core.Tests\Ors.Core.Tests.csproj   (al cerrar)
  Correctas! - Con error:     0, Superado:  1097, Omitido:    10, Total:  1107, Duración: 2 s - Ors.Core.Tests.dll (net8.0)
`

Los diez omitidos son los `Skip` de C15 que C17 tiene que encender; ninguno es de
esta unidad.

`text
pwsh tools/cobertura-mutacion.ps1   (al cerrar)
== Informes leidos: 64
   tablas de auditoria: 68
   tablas ignoradas (no son de auditoria): 52
   suites con auditoria: 136 / 136
   suites sin auditoria: 0
   pruebas auditadas: 411 de 1107 (37,1 %)
   filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
   abiertas por veredicto: diente corto 0 | no muerde 0 | sin clasificar 0
== Huecos abiertos (0)
   411 auditadas + 696 en suites auditadas sin auditar + 0 en suites sin auditar = 1107   [OK]
== Suites sin auditoria (0), orden alfabetico
== Filas no resueltas: 13
`

## Lo que no se hizo

- **No se lanzó Godot.** Las 10 llamadas de `game/Scripts` que leen el paso
  siguen sin testigo ejecutable, y `Get-Process Godot*` quedó vacío antes y
  después de la unidad.
- **No se agregó ninguna prueba nueva**: la única escritura en `tests/` son dos
  aserciones, una en `ControlSurfaceTests` y otra en `BuoyancyTests`.
- **Las 696 pruebas sin fila** que el índice declara después de este informe no se
  tocan: esta unidad audita siete suites y un riesgo, no el resto del runner.

## Key Learnings

- El inventario medía el paso con una prueba que leía el paso: la corrección de
  `FlightPropertyTests` (ítem 339) ya había convertido esa mutación en un rojo de
  14 pruebas, y el dato «0,05 a 0,5 no cae ninguna» envejeció sin que nadie lo
  volviera a correr.
- Una suite de fuzzing se audita mutando **la guarda que produce el caso**, no el
  lector: las siete campañas caen con una línea y sin tocar una sola prueba.
- El oráculo decide el veredicto: descartar una pieza desconocida al cargar la
  carrera es equivalente para una campaña que solo exige coherencia del estado
  aceptado, y sería un hueco para una que exigiera el rechazo.

## Cierre del ítem 663: la campaña C-16

La campaña `CampaignC16Tests` (cruce de esfera de influencia a warp máximo) se
escribió y se reparó en la misma unidad. Su fila va en este anexo y no en la
tabla del 587 porque aquel informe auditó el paso de física y este cruce vive en
el salto en rieles: el cuerpo de arriba no se toca.

La campaña quedó **verde** con el arreglo puesto, así que necesita su fila. La
mutación quita la muestra nueva de la rejilla del salto y restituye el texto
original; el hash del archivo se verificó antes y después.

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 31 | CampaignC16Tests | CampaignC16Tests.ElCruceDeLaEsferaDeInfluencia_NoSeSalteaConWarpMaximo | `Physics/FlightSimulator.cs:1375` la muestra de la esfera en la rejilla del salto | `return IsSphereOfInfluenceCrossedAt(position, time);` → `return false;` | FALLO en `CampaignC16Tests.cs:429-432` | `salida C-16: el salto tiene que cortarse al cruzar la esfera y no en el extremo de 12500 s; termino en 12500,0 s` | muerde |

Evidencia literal de la mutación y de la restitución:

`text
dotnet build...\Ors.Core.Tests.csproj -t:Rebuild          ->  0 Errores
dotnet test...\Ors.Core.Tests.csproj --no-build --filter "FullyQualifiedName~CampaignC16"
  Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 99 ms - Ors.Core.Tests.dll (net8.0)

# restitución del texto y -t:Rebuild
FlightSimulator.cs SHA-256 antes de mutar:   D607DF75579B923B161EE89BBB99204B6AB0ECDC6CAE39F4659C74D82E8349CA
FlightSimulator.cs SHA-256 al restituir:     D607DF75579B923B161EE89BBB99204B6AB0ECDC6CAE39F4659C74D82E8349CA
dotnet test...\Ors.Core.Tests.csproj --no-build --filter "FullyQualifiedName~CampaignC16"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 111 ms - Ors.Core.Tests.dll (net8.0)
`

La mutación cae por la mitad de salida, que es la que corre primero; la mitad de
entrada ya había caído con el mismo defecto antes del arreglo
(`analisis/c19/C16-HALLAZGO.md`, rojo del ítem 663).

## Anexo del ítem 685: las dos mitades contra la producción

El 677 separó las dos mitades en dos `[Fact]`, pero con `src/` vedado: la fila 4
de `PRUEBAS-DIENTES-C19B5.md` mutó **el oráculo de la entrada** y dejó declarado
que el defecto de producción de esa mitad seguía sin diente propio. Esta unidad
repite la mutación de producción contra las dos mitades por separado. Aquí sí se
tocó `src/`, dos veces y de a una por vez, y las dos se restituyeron con build y
hash verificados.

### Las dos mitades por separado, ya separadas por el 677

Filtro literal, una prueba por corrida: cada filtro declara
`1 archivos de prueba en total coincidieron con el patrón especificado`, así que
ninguna de las dos corridas mide la otra mitad.

`text
dotnet test <repo>-worktrees\ors-c16-entrada\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --no-build --filter "FullyQualifiedName=Ors.Core.Tests.CampaignC16Tests.LaEntradaEnLaEsferaDeInfluencia_NoSeSalteaConWarpMaximo"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 112 ms - Ors.Core.Tests.dll (net8.0)

dotnet test <repo>-worktrees\ors-c16-entrada\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --no-build --filter "FullyQualifiedName=Ors.Core.Tests.CampaignC16Tests.ElCruceDeLaEsferaDeInfluencia_NoSeSalteaConWarpMaximo"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 28 ms - Ors.Core.Tests.dll (net8.0)
`

### Filas de auditoría

Las filas 32 y 34 son la mitad de entrada, que no tenía ninguna; las 33 y 35 son
la de salida, que ya tenía la fila 31. `rama` es el código mutado; `corrida` cita
la línea de la aserción con el archivo de prueba de hoy.
En las filas 32 y 34, el intervalo completo y correcto es `:366-371`: `:366` abre
`Assert.True` y `:371` cierra la llamada. Ambas filas conservan esa cita completa.

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 32 | CampaignC16Tests | CampaignC16Tests.LaEntradaEnLaEsferaDeInfluencia_NoSeSalteaConWarpMaximo | `Physics/FlightSimulator.cs:1375` la muestra de la esfera en la rejilla del salto | `return IsSphereOfInfluenceCrossedAt(position, time);` → `return false;` | FALLO en `CampaignC16Tests.cs:366-371` (desde `:103`) | `entrada C-16: el salto de 12500 s a warp maximo paso por la esfera de la Luna (SOI 2,402E+7 m, parametro de impacto 1,201E+7 m, t_entrada 439,0 s, t_salida 1825,9 s) sin que el cuerpo central cambiara; secuencia de cuerpos: Planeta -> Estrella; tiempo final 1250000,0 s` | muerde |
| 33 | CampaignC16Tests | CampaignC16Tests.ElCruceDeLaEsferaDeInfluencia_NoSeSalteaConWarpMaximo | `Physics/FlightSimulator.cs:1375` la muestra de la esfera en la rejilla del salto | `return IsSphereOfInfluenceCrossedAt(position, time);` → `return false;` | FALLO en `CampaignC16Tests.cs:429-432` (desde `:86`) | `salida C-16: el salto tiene que cortarse al cruzar la esfera y no en el extremo de 12500 s; termino en 12500,0 s` | muerde |
| 34 | CampaignC16Tests | CampaignC16Tests.LaEntradaEnLaEsferaDeInfluencia_NoSeSalteaConWarpMaximo | `Physics/FlightSimulator.cs:1483` el cambio de cuerpo del corte del salto | `if (ResolveBodyChange)` → `if (false)` | FALLO en `CampaignC16Tests.cs:366-371` (desde `:103`) | `entrada C-16: el salto de 12500 s a warp maximo paso por la esfera de la Luna (SOI 2,402E+7 m, parametro de impacto 1,201E+7 m, t_entrada 439,0 s, t_salida 1825,9 s) sin que el cuerpo central cambiara; secuencia de cuerpos: Planeta; tiempo final 448,2 s` | muerde |
| 35 | CampaignC16Tests | CampaignC16Tests.ElCruceDeLaEsferaDeInfluencia_NoSeSalteaConWarpMaximo | `Physics/FlightSimulator.cs:1483` el cambio de cuerpo del corte del salto | `if (ResolveBodyChange)` → `if (false)` | FALLO en `CampaignC16Tests.cs:419-423` (desde `:86`) | `salida C-16: el salto de 12500 s a warp maximo salio de la esfera de la Luna (SOI 2,402E+7 m) y no publico el cambio de cuerpo; cuerpo actual 'Luna' a 2,427E+7 m del centro` | muerde |

La aserción del instante de la entrada (`:378-382`, la que cayó con la mutación de
oráculo de la fila 4 del 677) sigue viva y no es la que cae acá: con las dos
mutaciones de producción el rojo de la entrada es la aserción anterior, `:366-371`,
que es la que dice que el cuerpo central no cambió. El diente del instante no se
perdió: lo mide la fila 4 de `PRUEBAS-DIENTES-C19B5.md`.

### Qué mitad cae con cada mutación

| mutación | mitad de entrada | mitad de salida |
|---|---|---|
| `:1375` la muestra de la esfera → `return false` | cae, `CampaignC16Tests.cs:366-371` | cae, `CampaignC16Tests.cs:429-432` |
| `:1483` el cambio de cuerpo → `if (false)` | cae, `CampaignC16Tests.cs:366-371` | cae, `CampaignC16Tests.cs:419-423` |

**Hallazgo de la separación, dicho sin adorno:** ninguna de las dos mutaciones de
producción tumba una sola mitad. Las dos matan las dos, porque el salto que
atraviesa la esfera necesita las dos piezas —la muestra en la rejilla y el cambio
de cuerpo en el corte— y cada mitad recorre ese mismo salto con el cuerpo central
al revés. Lo que la separación del 677 compró no es un diente exclusivo por
mitad: es que cada mitad tenga **su propia aserción fallando** (la de entrada en
`:366-371`, la de salida en `:419-423` o `:429-432`) en vez de que el rojo de la salida
absorba el de la entrada. La mitad de entrada no prueba «la muestra de la esfera»
sola ni «el cambio de cuerpo» solo: prueba el cruce de entrada completo, y su
rojo es propio. Eso es lo que la fila 32 y la fila 34 demuestran, y es distinto de
lo que el 677 podía declarar.

### Restitución y hash

`text
FlightSimulator.cs SHA-256 al empezar:                 D607DF75579B923B161EE89BBB99204B6AB0ECDC6CAE39F4659C74D82E8349CA
mutación 1 (:1375 -> return false), -t:Rebuild:        0 Errores
  texto original restituido, -t:Rebuild:               0 Errores
FlightSimulator.cs SHA-256 tras restituir la 1:        D607DF75579B923B161EE89BBB99204B6AB0ECDC6CAE39F4659C74D82E8349CA
mutación 2 (:1483 -> if (false)), -t:Rebuild:          0 Errores
  texto original restituido, -t:Rebuild:               0 Errores
FlightSimulator.cs SHA-256 al cerrar:                  D607DF75579B923B161EE89BBB99204B6AB0ECDC6CAE39F4659C74D82E8349CA
`

El hash es el mismo que el de la fila 31 (`PRUEBAS-DIENTES-C16.md:358-359`), así
que la unidad no dejó ninguna mutación aplicada ni cambió una línea de producción.

`text
dotnet build <repo>-worktrees\ors-c16-entrada\Ors.slnx -t:Rebuild
    1 Advertencia(s)
    0 Errores
dotnet test...\Ors.Core.Tests.csproj --no-build  (las dos mitades, con el build de la solucion)
  CampaignC16Tests.LaEntradaEnLaEsferaDeInfluencia_NoSeSalteaConWarpMaximo
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 121 ms
  CampaignC16Tests.ElCruceDeLaEsferaDeInfluencia_NoSeSalteaConWarpMaximo
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 21 ms
FlightSimulator.cs SHA-256 con el build de la solucion:  D607DF75579B923B161EE89BBB99204B6AB0ECDC6CAE39F4659C74D82E8349CA
`

### Evidencia literal de las mutaciones

`text
# mutación 1, mitad de entrada
[xUnit.net 00:00:00.74]     Ors.Core.Tests.CampaignC16Tests.LaEntradaEnLaEsferaDeInfluencia_NoSeSalteaConWarpMaximo [FAIL]
   entrada C-16: el salto de 12500 s a warp maximo paso por la esfera de la Luna (SOI 2,402E+7 m, parametro de impacto 1,201E+7 m, t_entrada 439,0 s, t_salida 1825,9 s) sin que el cuerpo central cambiara; secuencia de cuerpos: Planeta -> Estrella; tiempo final 1250000,0 s
     at Ors.Core.Tests.CampaignC16Tests.EntradaEnLaEsferaDeLaLuna(...) in...\CampaignC16Tests.cs:line 269
     at Ors.Core.Tests.CampaignC16Tests.LaEntradaEnLaEsferaDeInfluencia_NoSeSalteaConWarpMaximo in...\CampaignC16Tests.cs:line 103
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 114 ms - Ors.Core.Tests.dll (net8.0)

# mutación 1, mitad de salida
[xUnit.net 00:00:00.21]     Ors.Core.Tests.CampaignC16Tests.ElCruceDeLaEsferaDeInfluencia_NoSeSalteaConWarpMaximo [FAIL]
   salida C-16: el salto tiene que cortarse al cruzar la esfera y no en el extremo de 12500 s; termino en 12500,0 s
     at Ors.Core.Tests.CampaignC16Tests.SalidaDeLaEsferaDeLaLuna(...) in...\CampaignC16Tests.cs:line 332
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 20 ms - Ors.Core.Tests.dll (net8.0)

# mutación 2, mitad de salida
[xUnit.net 00:00:00.67]     Ors.Core.Tests.CampaignC16Tests.ElCruceDeLaEsferaDeInfluencia_NoSeSalteaConWarpMaximo [FAIL]
   salida C-16: el salto de 12500 s a warp maximo salio de la esfera de la Luna (SOI 2,402E+7 m) y no publico el cambio de cuerpo; cuerpo actual 'Luna' a 2,427E+7 m del centro
     at Ors.Core.Tests.CampaignC16Tests.SalidaDeLaEsferaDeLaLuna(...) in...\CampaignC16Tests.cs:line 322
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 102 ms - Ors.Core.Tests.dll (net8.0)

# mutación 2, mitad de entrada
[xUnit.net 00:00:00.26]     Ors.Core.Tests.CampaignC16Tests.LaEntradaEnLaEsferaDeInfluencia_NoSeSalteaConWarpMaximo [FAIL]
   entrada C-16: el salto de 12500 s a warp maximo paso por la esfera de la Luna (SOI 2,402E+7 m, parametro de impacto 1,201E+7 m, t_entrada 439,0 s, t_salida 1825,9 s) sin que el cuerpo central cambiara; secuencia de cuerpos: Planeta; tiempo final 448,2 s
     at Ors.Core.Tests.CampaignC16Tests.EntradaEnLaEsferaDeLaLuna(...) in...\CampaignC16Tests.cs:line 269
Con error! - Con error:     1, Superado:     0, Omitido:     0, Total:     1, Duración: 26 ms - Ors.Core.Tests.dll (net8.0)

# restituidas las dos mutaciones, las dos mitades otra vez
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 390 ms   (entrada)
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 28 ms    (salida)
`

### Cruce final

`text
dotnet test <repo>-worktrees\ors-c16-entrada\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --no-build
  Correctas! - Con error:     0, Superado:  1217, Omitido:     0, Total:  1217, Duración: 9 s - Ors.Core.Tests.dll (net8.0)

pwsh -NoProfile -File <repo>-worktrees\ors-c16-entrada\tools\verify.ps1
  [verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.
  (la corrida deja su registro en analisis\ejecuciones\20261201T232859Z-46a3a234\ejecucion.txt:
   `id: 20261201T232859Z-46a3a234`... `cuenta_escenas: OK: 28`)

Get-Process Godot* antes de verify.ps1:  0 procesos
Get-Process Godot* despues de verify.ps1: 0 procesos

pwsh -NoProfile -File <repo>-worktrees\ors-c16-entrada\tools\cobertura-mutacion.ps1
== Informes leidos: 73
   suites con auditoria: 175 / 175
   suites sin auditoria: 0
   pruebas auditadas: 506 de 1217 (41,6 %)
== Huecos abiertos (0)
   506 auditadas + 711 en suites auditadas sin auditar + 0 en suites sin auditar = 1217   [OK]
== Suites sin auditoria (0), orden alfabetico
== Filas no resueltas: 13
`

Las filas 32 a 35 entran en `pruebas auditadas` con la misma prueba que ya estaba
auditada por la fila 31 y por la fila 4 del informe del 677: el recuento de
pruebas no sube, sube el de filas. Las trece filas no resueltas son anteriores a
esta unidad y no se tocaron.

## Anexo del ítem 689: un diente por pieza de producción de C-16

El 685 dejó medido que las dos mutaciones de producción tumban las dos mitades,
porque cada mitad recorre el mismo salto y ese salto necesita las dos piezas. Lo
que faltaba era un caso que cayera por una pieza sola. Se separó por observable,
no por escenario: los dos casos nuevos salen del mismo montaje de un salto (la
salida de la esfera de la Luna) y cada uno afirma el observable de una sola pieza.

- `ElSaltoSeCortaEnElBordeDeLaEsfera_SinDependerDelCambioDeCuerpo`
  (`CampaignC16Tests.cs:114`) afirma el corte: terminó antes de los 12 500 s y a
  una distancia a la Luna entre la esfera y el 1,02 de la esfera (la muestra usa
  el margen 0,99). No afirma el cambio de cuerpo.
- `ElCambioDeCuerpo_SePublicaAlCruzarLaEsfera` (`CampaignC16Tests.cs:155`) afirma
  el cambio: `SphereOfInfluenceChanged` publicado y cuerpo nuevo `Planeta`. No
  afirma el instante del corte.

La distancia del primer caso se arma con el estado absoluto
(`CurrentBody.SolarSystemPosition(t) + RigidBody.Position`) porque el cambio de
cuerpo reescribe la posición relativa; así la aserción no depende de la otra pieza
y el caso no cae con la mutación del cambio de cuerpo.

### Separación medida

| mutación | `ElSaltoSeCorta…` (la esfera) | `ElCambioDeCuerpo…` (el cambio) | las dos mitades del 677 |
|---|---|---|---|
| `:1375` la muestra de la esfera → `return false` | **cae**, `CampaignC16Tests.cs:127` | pasa | caen las dos |
| `:1483` el cambio de cuerpo → `if (false)` | pasa | **cae**, `CampaignC16Tests.cs:167` | caen las dos |

Las dos mitades del 677 siguen cayendo con las dos mutaciones: eso no cambió y no
se reescribió. Lo que cambió es que ahora cada pieza de producción tiene al menos
un caso que cae por ella sola.

### Filas de auditoría

| # | suite | prueba | rama | mutación | corrida | rojo observado | veredicto |
|---|---|---|---|---|---|---|---|
| 36 | CampaignC16Tests | CampaignC16Tests.ElSaltoSeCortaEnElBordeDeLaEsfera_SinDependerDelCambioDeCuerpo | `Physics/FlightSimulator.cs:1375` la muestra de la esfera en la rejilla del salto | `return IsSphereOfInfluenceCrossedAt(position, time);` → `return false;` | FALLO en `CampaignC16Tests.cs:127` | `corte por esfera C-16: el salto de 12500 s a warp maximo salio de la esfera de la Luna (SOI 2,402E+7 m) sin cortarse; termino en 12500,0 s` | muerde |
| 37 | CampaignC16Tests | CampaignC16Tests.ElCambioDeCuerpo_SePublicaAlCruzarLaEsfera | `Physics/FlightSimulator.cs:1483` el cambio de cuerpo del corte del salto | `if (ResolveBodyChange)` → `if (false)` | FALLO en `CampaignC16Tests.cs:167` | `cambio de cuerpo C-16: el salto de 12500 s a warp maximo salio de la esfera de la Luna (SOI 2,402E+7 m) y no publico el cambio de cuerpo; cuerpo actual 'Luna' a 2,427E+7 m del centro` | muerde |

### El caso que no se pudo escribir

El caso «cuerpo central correcto y esfera ausente, no debe cortar» **no puede ser
un diente de estas dos mutaciones**: `:1375` → `return false` sólo **quita**
cortes, así que un salto que no cruza esfera no cambia de comportamiento y queda
verde con las dos mutaciones. No se agregó una prueba que no muerde. El caso de
la esfera que sí muerde es el complemento exacto: un salto que **sí** cruza y
tiene que cortarse en el borde.

### Evidencia literal

`text
# línea base, las cuatro pruebas de la campaña con los dos casos nuevos
dotnet test <repo>-worktrees\ors-c16-diente\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --no-build --filter "FullyQualifiedName~CampaignC16"
  Correctas! - Con error:     0, Superado:     4, Omitido:     0, Total:     4, Duración: 126 ms - Ors.Core.Tests.dll (net8.0)

FlightSimulator.cs SHA-256 antes de mutar:   D607DF75579B923B161EE89BBB99204B6AB0ECDC6CAE39F4659C74D82E8349CA

# mutación 1 de 1375 -> return false; -t:Rebuild -> 0 Errores
dotnet test... --filter "FullyQualifiedName~CampaignC16"
[xUnit.net 00:00:00.74]     Ors.Core.Tests.CampaignC16Tests.ElCruceDeLaEsferaDeInfluencia_NoSeSalteaConWarpMaximo [FAIL]
[xUnit.net 00:00:00.75]     Ors.Core.Tests.CampaignC16Tests.ElSaltoSeCortaEnElBordeDeLaEsfera_SinDependerDelCambioDeCuerpo [FAIL]
[xUnit.net 00:00:00.75]     Ors.Core.Tests.CampaignC16Tests.LaEntradaEnLaEsferaDeInfluencia_NoSeSalteaConWarpMaximo [FAIL]
  Con error! - Con error:     3, Superado:     1, Omitido:     0, Total:     4, Duración: 107 ms - Ors.Core.Tests.dll (net8.0)

# el caso que sobrevive a la mutación de la esfera es el del cambio de cuerpo
dotnet test... --filter "FullyQualifiedName~ElCambioDeCuerpo_SePublica"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 30 ms - Ors.Core.Tests.dll (net8.0)

# rojo literal de la pieza de la esfera
  corte por esfera C-16: el salto de 12500 s a warp maximo salio de la esfera de la Luna (SOI 2,402E+7 m) sin cortarse; termino en 12500,0 s
     at Ors.Core.Tests.CampaignC16Tests.ElSaltoSeCortaEnElBordeDeLaEsfera_SinDependerDelCambioDeCuerpo in...\CampaignC16Tests.cs:line 127

# texto original restituido; -t:Rebuild -> 0 Errores
FlightSimulator.cs SHA-256 tras restituir la 1:       D607DF75579B923B161EE89BBB99204B6AB0ECDC6CAE39F4659C74D82E8349CA

# mutación 2 de 1483 -> if (false); -t:Rebuild -> 0 Errores
dotnet test... --filter "FullyQualifiedName~CampaignC16"
[xUnit.net 00:00:00.86]     Ors.Core.Tests.CampaignC16Tests.ElCruceDeLaEsferaDeInfluencia_NoSeSalteaConWarpMaximo [FAIL]
[xUnit.net 00:00:00.87]     Ors.Core.Tests.CampaignC16Tests.LaEntradaEnLaEsferaDeInfluencia_NoSeSalteaConWarpMaximo [FAIL]
[xUnit.net 00:00:00.87]     Ors.Core.Tests.CampaignC16Tests.ElCambioDeCuerpo_SePublicaAlCruzarLaEsfera [FAIL]
  Con error! - Con error:     3, Superado:     1, Omitido:     0, Total:     4, Duración: 144 ms - Ors.Core.Tests.dll (net8.0)

# el caso que sobrevive a la mutación del cambio de cuerpo es el de la esfera
dotnet test... --filter "FullyQualifiedName~ElSaltoSeCortaEnElBorde"
  Correctas! - Con error:     0, Superado:     1, Omitido:     0, Total:     1, Duración: 18 ms - Ors.Core.Tests.dll (net8.0)

# rojo literal de la pieza del cambio de cuerpo
  cambio de cuerpo C-16: el salto de 12500 s a warp maximo salio de la esfera de la Luna (SOI 2,402E+7 m) y no publico el cambio de cuerpo; cuerpo actual 'Luna' a 2,427E+7 m del centro
     at Ors.Core.Tests.CampaignC16Tests.ElCambioDeCuerpo_SePublicaAlCruzarLaEsfera in...\CampaignC16Tests.cs:line 167

# texto original restituido; -t:Rebuild -> 0 Errores
FlightSimulator.cs SHA-256 al cerrar:                 D607DF75579B923B161EE89BBB99204B6AB0ECDC6CAE39F4659C74D82E8349CA
`

### Cierre

`text
dotnet test <repo>-worktrees\ors-c16-diente\tests\Ors.Core.Tests\Ors.Core.Tests.csproj --no-build
  Correctas! - Con error:     0, Superado:  1220, Omitido:     0, Total:  1220, Duración: 5 s - Ors.Core.Tests.dll (net8.0)

pwsh -NoProfile -File <repo>-worktrees\ors-c16-diente\tools\verify.ps1
  [verde] verificacion COMPLETA en verde: build, suite y 28 verificaciones de escena.
  id: 20261201T234551Z-db9e0378
Get-Process Godot* antes de verify.ps1:  0 procesos
Get-Process Godot* despues de verify.ps1: 0 procesos

pwsh -NoProfile -File <repo>-worktrees\ors-c16-diente\tools\cobertura-mutacion.ps1   (al cerrar)
== Informes leidos: 74
   tablas de auditoria: 84
   suites con auditoria: 176 / 176
   suites sin auditoria: 0
   pruebas auditadas: 509 de 1220 (41,7 %)
== Aviso de formato: tablas de indice sin veredicto (0 tablas, 0 filas, no cuentan)
   filas de hueco: 41  ->  abiertas 0 | cerradas despues 41
   abiertas por veredicto: diente corto 0 | no muerde 0 | sin clasificar 0
== Huecos abiertos (0)
   509 auditadas + 711 en suites auditadas sin auditar + 0 en suites sin auditar = 1220   [OK]
== Suites sin auditoria (0), orden alfabetico
== Filas no resueltas: 13
`

Los 1218 de la línea base suben a 1220 con los dos casos nuevos. Las cifras de
este anexo son de este árbol: la suite completa cierra en 1220, sin omitidos, y
las cifras de las secciones del 587 y del 685 quedan como se midieron entonces.

## Key Learnings

- Una pieza de producción se aísla por observable, no por escenario: el mismo
  salto de salida da dos casos, uno que sólo afirma el corte y otro que sólo
  afirma el cambio, y cada mutación tumba exactamente uno.
- Un caso «no debe cortar» no puede ser diente de una mutación que sólo quita
  cortes: la mutación no agrega el defecto que el caso vigila y la prueba queda
  verde por construcción.
- El cambio de cuerpo reescribe la posición relativa: toda aserción geométrica
  posterior al corte tiene que armarse con el estado absoluto o se vuelve
  sensible a la otra pieza.
