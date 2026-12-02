# C02 — Auditoría de arquitectura del núcleo (ítem 415)

Alcance: `src/Ors.Core` del commit de esta unidad, **98 archivos `.cs`**, catorce
áreas (`Audio`, `Career`, `Challenges`, `Crew`, `Numerics`, `Orbital`, `Parts`,
`Persistence`, `Physics`, `Settings`, `Telemetry`, `Text`, `Tutorials`, `World`).
Método: lectura dirigida y barrido de `using Ors.Core.*` por archivo para armar el
grafo de dependencias; las duplicaciones se confirman leyendo las dos (o cinco)
copias completas. No se ejecutó `dotnet test` ni se tocó código: la unidad es una
auditoría y su superficie es este archivo.

Veredictos: `defecto` = rompe algo demostrable · `deuda menor` = hoy compensa o
no se ve, pero dos copias ya divergen en riesgo · `correcto` = no tocar.

## Recuento

| Concepto | Cantidad |
|---|---:|
| Áreas revisadas | 14 |
| Archivos `.cs` leídos o barridos | 98 |
| Hallazgos `defecto` | 2 |
| Hallazgos `deuda menor` | 15 |
| Hallazgos `correcto` | 6 |

## Hallazgos, de mayor a menor riesgo

### 1. `defecto` — El giro del anillo de gravedad no viaja en la partida

`ArtificialGravity` guarda la velocidad angular de cada anillo en una tabla
estática por simulador: `ArtificialGravity.cs:56`
(`ConditionalWeakTable<FlightSimulator, SpinState>`) y la escribe en
`ArtificialGravity.cs:177`. `SaveGameService.Capture` vuelca un conjunto fijo de
campos (`SaveGame.cs:414-465`) que no incluye ese estado, y `Load` construye un
`FlightSimulator` nuevo (`SaveGame.cs:540`, `:677`). El objeto nuevo no tiene
entrada en la tabla, así que `AngularVelocity` devuelve cero
(`ArtificialGravity.cs:223`). Consecuencia: una base anclada con el anillo
girando se guarda y vuelve detenida; lo mismo pasa al revertir al lanzamiento,
que pasa por `SaveGameService.Load` (`RevertStack.cs:76`, `:118`). Es
demostrable por construcción; no hay prueba que lo cubra.

### 2. `defecto` — La tripulación fuera de la nave se pierde al cargar

`CrewRoster` vive en otra tabla estática por nave (`CrewRoster.cs:20`, `:50`) y
el guardado no tiene bloque de tripulación (`SaveGame.cs:414-465`). Al cargar,
la nave es otra instancia y el roster arranca vacío; la capa de juego vuelve a
enrolar hasta la capacidad con nombres y oxígeno de fábrica
(`game/Scripts/Main.cs:1164-1174`). Un tripulante en EVA al guardar reaparece
adentro y con la reserva de oxígeno llena. El docstring de `CrewRoster.cs:13-16`
declara la migración pendiente del roster a la nave, pero no declara la pérdida
de estado en el guardado.

### 3. `deuda menor` — `Vessel` concentra vuelo, calor y tracción (ciclo Parts↔Physics)

`Vessel` decide el armado (masa, etapas, combustible) y además aplica física de
vuelo: `ApplyThrust` (`Vessel.cs:604`), `ApplyHeating` (`Vessel.cs:367`),
`ApplyTraction` (`Vessel.cs:797`). Ese último grupo obliga a `Parts` a importar
`Physics` (`Vessel.cs:2`, `ActivationZone.cs:1`), mientras `Physics` importa
`Parts` en once archivos (`BaseRules`, `Buoyancy`, `ThermalModel`,
`VesselCollision`, `VesselMerge`, `DockedTransfer`, `DockingRules`, `Debris`,
`FlightSimulator`, `TransferAutopilot`, `VesselFleet`). El ciclo es real y está
demostrado por los dos `using`. El régimen de calentamiento pertenece a
`ThermalModel` y hoy vive en la nave: `Vessel.ApplyHeating` elige qué piezas
están en la cara frontal y llama a `ThermalModel.Approach` pieza por pieza
(`Vessel.cs:380-414`), mientras `ThermalModel` ya calcula la silueta expuesta
(`ThermalModel.cs:166-184`). No rompe nada; encarece cualquier cambio de
régimen térmico.

### 4. `deuda menor` — Las mejoras compradas viven fuera de `CareerState`

`CareerUpgrades` guarda la lista de mejoras en una `ConditionalWeakTable` por
estado de carrera (`CareerUpgrades.cs:38`) y la serializa en un **archivo
aparte** (`CareerUpgrades.cs:68`, `:92`). `CareerState.ToJson` no las incluye
(`CareerState.cs:60`). El juego carga los dos archivos seguidos
(`game/Scripts/Main.cs:300-303`) y los escribe por separado
(`game/Scripts/Editor.cs:1219`, `:1336`); un fallo entre las dos escrituras deja
los dos archivos desfasados, con los fondos gastados y la mejora sin comprar.
Además, cualquier consumidor del núcleo que use sólo `CareerState` pierde las
mejoras. El patrón se repite en `CrewRoster` y `ArtificialGravity` (hallazgos 1
y 2): estado por objeto que vive en una tabla estática.

### 5. `deuda menor` — La regla de rotación de una pieza está escrita cinco veces

La regla «con rotación impar se intercambian ancho y alto» aparece en cinco
archivos con la misma forma:

- `PartInstance.cs:143-146` (`(w, h) = (h, w)`),
- `PartStructure.cs:14-17` (`GridRect.Of`),
- `AdaptationRules.cs:220-221` (`HorizontalWidth`),
- `VesselMerge.cs:149-150` (`Place`),
- `Buoyancy.cs:185-186` (`PartHeight`).

Una de ellas (`VesselMerge`) usa el resultado para fijar celdas enteras de la
nave fusionada, así que una corrección en un solo sitio deja geometrías
inconsistentes entre estructura, flotación y acople.

### 6. `deuda menor` — La ecuación del cohete está escrita tres veces

`PartDefinition.DeltaVCapacity` (`PartDefinition.cs:149-151`) y `Vessel.DeltaV`
(`Vessel.cs:219-231`) calculan `isp · G0 · ln(m0/m1)` con la misma forma y la
misma convención de masa; `ManoeuvreNode.FuelRequired` (`ManoeuvreNode.cs:128-141`)
invierte esa misma ecuación para dar combustible. Tres sitios, dos direcciones,
ningún auxiliar compartido; un cambio de `G0` o de la convención de masa tiene
que tocar los tres.

### 7. `deuda menor` — El techo de warp está duplicado entre tres áreas

`TimeWarpController` define la escalera de física (`TimeWarpController.cs:16`) y
el tope por defecto como literal `3` (`:19`), y recorta con
`PhysicsSpeeds.Length - 1` (`:23`, `:39`); `Settings/GameSettings.Clamped`
recorta el mismo índice contra el literal `0..3` (`GameSettings.cs:60`) sin
conocer la escalera. La profundidad de rieles (`+ 10`)
también está dos veces: `TimeWarpController.cs:94` y `WindowJump.cs:41`
(`TopRailsIndex`). Si mañana la escalera de física gana un escalón, los ajustes
seguirán recortando a 3 y `WindowJump.MaxJumpSeconds` seguirá calculado sobre el
mismo 10 (`WindowJump.cs:52-53`). Este último es, además, el único motivo por el
que `Orbital` importa `Physics` (`WindowJump.cs:1`).

### 8. `deuda menor` — «¿Alcanzan los fondos?» está contestado en tres lugares

`UpgradeTree.Next` filtra con `career.Funds >= upgrade.Cost`
(`UpgradeTree.cs:58`), `UpgradeRules.CanBuy` rechaza con `career.Funds <
canonical.Cost` (`UpgradeRules.cs:47`) y `CareerRules.Buy` deja la decisión en
`career.TrySpend(price)` (`CareerRules.cs:165-170`). Las tres respuestas coinciden
hoy; un descuento, un préstamo o un coste variable obliga a tocar las tres.

### 9. `deuda menor` — El filtro de motores líquidos está copiado en `Vessel`

`EffectiveIsp` (`Vessel.cs:180-192`) y `MassFlow` (`Vessel.cs:207-213`) recorren
con el mismo predicado (`Attached && EngineOn && !SolidFuel && StageIndex ==
ActiveStageIndex`). La copia ya diverge: `MassFlow` exige `HasReachableFuel`
(`Vessel.cs:206`) y `EffectiveIsp` no. Hoy no rompe porque `DeltaV` guarda por
`FuelMass > 0` (`Vessel.cs:225`), pero es exactamente el tipo de duplicación que
un cambio futuro convierte en defecto.

### 10. `deuda menor` — La persistencia está repartida en siete áreas

`Persistence` sólo contiene partida, flota, diseño y reversión. Además
persisten: `Parts/PartLibraryFile.cs:234-241` (biblioteca), `World/
SolarSystemLoader.cs:352-359` (sistema), `Settings/GameSettingsStore.cs:25-54` y
`KeyBindingsStore.cs:78-89` (ajustes y teclas), `Career/CareerState.cs:60-68` y
`CareerUpgrades.cs:68-92`, `Challenges/ChallengeProgress.cs:51-70`,
`Tutorials/TutorialProgress.cs`. Cada uno declara su propio
`JsonSerializerOptions` con el mismo contenido: **once copias** (`SaveGame.cs:272`,
`FleetSave.cs:49`, `VesselDesignStore.cs:24`, `PartLibraryFile.cs:103`,
`SolarSystemLoader.cs:137`, `CareerState.cs:38`, `CareerUpgrades.cs:32`,
`ChallengeProgress.cs:38`, `TutorialProgress.cs:32`, `GameSettingsStore.cs:14`,
`KeyBindingsStore.cs:33`). Consecuencia: cinco excepciones de archivo
(`SaveGameException`, `CareerException`, `ChallengeException`,
`TutorialException`, `SolarSystemException`) para el mismo tipo de fallo.

### 11. `deuda menor` — La dificultad tiene dos dueños

`GameSettings.Difficulty` (`Settings/GameSettings.cs:36`) elige el preset con el
que el editor escala piezas (`game/Scripts/Editor.cs:1615`) y con el que se crea
el mundo (`game/Scripts/Main.cs:237`); `WorldSettings.Difficulty`
(`World/WorldSettings.cs:38`) es la dificultad con la que **se creó** cada
sistema y viaja en la partida (`SaveGame.cs:525-529`). Nada en el núcleo obliga a
que coincidan: cambiar el ajuste a mitad de partida escala las piezas nuevas con
un preset y deja el mundo con otro. La capa de juego hoy lo evita por el orden de
llamadas, no por un invariante.

### 12. `deuda menor` — El nombre visible de una pieza se arma en tres sitios

`ActivationZone.cs:750`, `AdaptationRules.cs:223` y `CoverageRules.cs:132`
tienen literalmente `$"{part.Definition.DisplayName}#{part.Id}"`. Es una línea,
pero es el texto que ve el jugador en los rechazos y hoy no tiene una sola
fuente.

### 13. `deuda menor` — El predicado «pieza de mando tripulada» está en dos clases

`CrewControl.HasCrewedCommand` (`Crew/CrewControl.cs`) usa `Attached &&
Category == Command && CrewCapacity > 0` (`CrewControl.cs:68-71`);
`EvaRules.HatchOf` repite el mismo filtro para elegir la escotilla
(`EvaRules.cs:543-547`). Si cambia el criterio de «mando tripulado», la escotilla
y la regla de control pueden quedar en desacuerdo.

### 14. `deuda menor` — Constantes físicas con copia local

- `ActivationZone.cs:133` define `GravityRingGravity = 9.8` mientras
  `MathUtil.G0` ya vale 9.8 (`Numerics/MathUtil.cs:13`); el anillo calcula su
  giro con la copia (`ActivationZone.cs:539`).
- La densidad mínima de aire `1e-5` está en `ParachuteRules.cs:53`,
  `BalloonRules.cs:115` y `ControlSurfaceRules.cs:79`. Son tres perillas con el
  mismo valor; no hay una fuente común para «aire que no cuenta».

### 15. `deuda menor` — `Parts` depende de `Career` sólo para poner precio a las variantes

`PartVariant.cs:1` importa `Career` y la única referencia es
`CareerRules.PriceOf` al construir la tabla estática de familias
(`PartVariant.cs:83-84`), mientras `Career` importa `Parts` en cuatro archivos
(`CareerState.cs:3`, `CareerRules.cs:2`, `UpgradeTree.cs:1`,
`DifficultyPreset.cs:1`). El ciclo existe por un dato de presentación (precio en
la paleta). `Detect` ya acepta un `costOf` inyectado
(`PartVariant.cs:132-134`); sólo la tabla de fábrica usa la dependencia directa.

### 16. `deuda menor` — `Vessel.Clone` no copia `HasControl`

`Clone` copia `_nextPartId`, `ActiveStageIndex` e `IsAnchored`
(`Vessel.cs:1595-1600`) y no copia `HasControl` (`Vessel.cs:54`). Una nave sin
control clonada vuelve a responder. Hoy `Clone` sólo tiene llamadores en pruebas
(`tests/Ors.Core.Tests/BaseServeTests.cs:193`, `BaseAnchorTests.cs:186`,
`DockedTransferTests.cs:199`), así que el caso no es observable en el juego hoy,
pero quedaría expuesto en cuanto una unidad de reutilización de nave use `Clone`.

### 17. `deuda menor` — Dos motores de pasos ordenados con reglas distintas

`Tutorial` (pasos + `HashSet` de completados, ids sin espacios, comparación
`Ordinal`: `Tutorial.cs:31-50`, `:74-84`) y `Challenge`/`ChallengeProgress`
(pasos con prefijo exacto, ids comparados `OrdinalIgnoreCase`:
`Challenge.cs:69`, `:134-166`; `ChallengeProgress.cs:185-196`) implementan la
misma idea con invariantes distintos. No es un defecto —los dos están probados—,
pero una tercera mecánica de pasos debería reutilizar una de las dos.

### 18. `correcto` — Dependencia mutua `Orbital` ↔ `World`

`Orbital/TrajectoryPredictor.cs:2` usa `CelestialBody` y `World` usa
`ConicOrbit`/`KeplerSolver` (`CelestialBody.cs:2`, `SolarSystem.cs:3`,
`SolarSystemLoader.cs:3`, `Teleport.cs:2`, `DefaultSolarSystem.cs:3`). El ciclo
es el de dos modelos del mismo dominio: el cuerpo sabe describir su órbita y el
predictor necesita cuerpos. Ninguna de las dos direcciones esconde una regla de
juego duplicada; se deja.

### 19. `correcto` — `World` ↔ `Physics` vía `Teleport`

`Teleport.cs:3` importa `Physics` para mover un `FlightSimulator`, y `Physics`
lee `World` para cuerpos y atmósferas (`ParachuteRules.cs:2`,
`TimeWarpController.cs:1`, `FlightSimulator.cs:4`). La dirección `World→Physics`
está contenida en un archivo de teletransporte y se apoya en
`FlightSimulator.RestoreState` (`Teleport.cs:201-217`), sin reimplementar el
paso de simulación. Se deja.

### 20. `correcto` — `ToString` con texto de pantalla en modelos de dominio

`GameSettings.cs:79-82`, `TimeWarpController.cs:165`, `VesselStage.cs:28` y
`CrewRoster.cs:64` arman frases en español dentro de modelos que también deciden
reglas. Se buscaron usos en `game/`: ninguno de esos `ToString` alimenta una
pantalla —el HUD arma sus propias cadenas, por ejemplo
`game/Scripts/Hud.Telemetry.cs:153`— y `Text/Localization.cs` sólo alimenta el
menú de pausa (`Localization.cs:17-23`). Son cadenas de diagnóstico.
`Localization.Current` es estático mutable (`Localization.cs:80`, `:93`) pero
tiene un solo escritor y ningún llamador en el juego (`Localization.cs:86-92`):
no hay dos rutas escribiéndolo.

### 21. `correcto` — El precio de una pieza tiene una sola regla

`CareerRules.PriceOf` (`CareerRules.cs:117-120`) es la única fórmula
(`BasePrice(category) + MassPriceFactor * DryMass`); el catálogo la referencia en
comentario (`PartCatalog.cs:635-636`) y las variantes la reciben inyectada. No
hay una segunda tabla de precios.

### 22. `correcto` — El área frontal tiene una sola fuente

`Vessel.FrontalArea` reutiliza `ThermalModel.ExposedLength`
(`Vessel.cs:268-269`) y el docstring lo declara como la misma magnitud que mueve
la absorción de calor (`Vessel.cs:250-255`). `Vessel.DragArea` es una envoltura
para la orientación de reposo (`Vessel.cs:278`). No hay una segunda proyección de
silueta.

### 23. `correcto` — Reutilización de las puertas existentes

`FleetSaveService.Capture` compone `SaveGameService.Capture` por nave
(`FleetSave.cs:64`) en vez de duplicar el referencia; `ActivationZone` delega el
servicio en `BaseRules.Refuel`/`Repair` (`ActivationZone.cs:653`, `:694`) y el
rechazo sale de la regla; `SolarSystemLoader` crea los cuerpos con
`system.Add` (`SolarSystemLoader.cs:247`), conservando la validación y el
escalado de `SolarSystem.Add` (`SolarSystem.cs:58-67`).

## Dependencias cruzadas: resumen del grafo

Ciclos confirmados por `using` en el commit actual:

| Ciclo | Lado `A→B` | Lado `B→A` |
|---|---|---|
| `Parts` ↔ `Physics` | `Vessel.cs:2`, `ActivationZone.cs:1` | 11 archivos de `Physics` |
| `Parts` ↔ `Career` | `PartVariant.cs:1` | `CareerState.cs:3`, `CareerRules.cs:2`, `UpgradeTree.cs:1`, `DifficultyPreset.cs:1` |
| `Orbital` ↔ `Physics` | `WindowJump.cs:1` | `BurnAutopilot.cs:2`, `FlightSimulator.cs:2`, `TransferAutopilot.cs:2`, `VesselFleet.cs:1` |
| `Orbital` ↔ `World` | `TrajectoryPredictor.cs:2` | `CelestialBody.cs:2` y cuatro más |
| `World` ↔ `Physics` | `Teleport.cs:3` | `ParachuteRules.cs:2`, `TimeWarpController.cs:1`, `FlightSimulator.cs` |

No hay dependencias de `Numerics` ni de `Text` hacia el resto: `Numerics` es hoja
y `Text` sólo se consume desde la capa de juego. `Settings` no es importado por
ninguna otra área del núcleo.

## Cambios mínimos propuestos

Cada uno es independiente y no altera física ni balance. Los dos primeros tocan
el formato guardado, así que **requieren decisión del propietario** antes de
implementarse (regla del contrato de handoff).

| # | Cambio | Justificación | Riesgo |
|---|---|---|---|
| 1 | Guardar y restaurar el giro del anillo (`ArtificialGravity.SpinState`) en `SaveGame` | Cierra el hallazgo 1; la reversión y el guardado dejan de perder estado | **Cambia datos guardados**: agregar campos opcionales y versión; probar guardar/cargar y revertir con un anillo girando |
| 2 | Guardar la tripulación (nombre, oxígeno, propelente, estado EVA) o declarar la pérdida en el docstring y en la doc de guardado | Cierra el hallazgo 2 | **Cambia datos guardados**; si se opta por no persistir, el riesgo es sólo de documentación |
| 3 | Un auxiliar único `PartDefinition.SizeFor(int rotation)` y usarlo en los cinco sitios del hallazgo 5 | Borra cuatro copias de una regla que fija celdas y volúmenes | Bajo: mismo resultado numérico; cubrir con las pruebas de estructura, flotación y acople ya existentes |
| 4 | Un auxiliar único de la ecuación del cohete (ida y vuelta) usado por `Vessel.DeltaV`, `PartDefinition.DeltaVCapacity` y `ManoeuvreNode.FuelRequired` | Borra dos copias y deja una sola convención de masa e `Isp` | Bajo: mismas operaciones de `Math.Log`/`la exponencial`; verificar con las pruebas de delta-v y de nodos |
| 5 | Constantes `TimeWarpController.MaxPhysicsIndexLimit` y `RailsSteps` usadas por `GameSettings.Clamped` y `WindowJump` | Cierra el hallazgo 7 y elimina el único `Orbital→Physics` | Bajo: valores idénticos (3 y 10); agrega una referencia `Settings→Physics` |
| 6 | `CareerState.CanAfford(int)` reutilizado por `UpgradeTree.Next` y `UpgradeRules.CanBuy` | Cierra el hallazgo 8 con una sola respuesta a «¿alcanza?» | Bajo: misma comparación; cubrir con las pruebas de economía existentes |
| 7 | `internal static PartInstance? CrewedCommand(Vessel)` en `CrewControl`, usado por `HasCrewedCommand` y `EvaRules.HatchOf` | Cierra el hallazgo 13 | Bajo: mismo filtro |
| 8 | Un `internal static string Label(PartInstance)` en `Parts` para los tres `Name(part)` | Cierra el hallazgo 12; el texto que ve el jugador pasa a tener una fuente | Bajo: cadena idéntica |
| 9 | Ampliar el docstring de `WorldSettings.Difficulty` y de `GameSettings.Difficulty` con quién manda en cada momento | Cierra el hallazgo 11 sin tocar código | Nulo |

No se propone:

- unificar las once copias de `JsonSerializerOptions` en `Persistence`: obligaría
  a que `Parts`, `World`, `Career`, `Challenges`, `Tutorials` y `Settings`
  dependan de `Persistence` y crearía seis ciclos nuevos por una constante de
  formato;
- sacar `ApplyHeating`/`ApplyTraction` de `Vessel`: cambiaría API pública que
  consume `game/Scripts/SelfTest.Flight.cs:624-625` y obligaría a mover también
  las pruebas de calor y tracción, sin defecto demostrado que lo justifique;
- reescribir los dos motores de pasos (hallazgo 17): están probados y sus
  invariantes difieren a propósito.

## Key Learnings

- El patrón más riesgoso del núcleo no es una fórmula mal escrita sino el estado
  por objeto guardado en tablas estáticas (`ArtificialGravity`, `CrewRoster`,
  `CareerUpgrades`): el guardado no lo ve y la carga lo pierde en silencio.
- Las duplicaciones que importan no son las de una línea sino las que fijan
  geometría o dinero (rotación de pieza cinco veces, fondos tres veces): son las
  que ya divergen sin que ninguna prueba lo note.
- Los cinco ciclos de áreas son casi todos de dos modelos del mismo dominio; el
  único removible sin rediseño es `Orbital→Physics`, y existe por un literal
  (`TopRailsIndex = 10`).
