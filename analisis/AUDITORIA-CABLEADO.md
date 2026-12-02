# Auditoría de cableado

Revisión estática (sólo lectura) de los módulos de mecánica que hoy tienen código
de producción. Cada módulo se contrastó contra el código que lo llama, no contra
el comentario que dice llamarlo: se abrió cada llamador y se confirmó la línea.

La pasada anterior incorporó bases (anclaje, servicio y reparación), la primitiva
de transferencia entre naves, la separación de carenado y la tracción por carga.
Esta pasada cierra el único huérfano que quedaba: la reparación de base ya tiene
acción de vuelo (`ActivationAction.RepairFromBase`, `ActivationZone.cs:51`) y el
Alt+clic la ofrece. La tabla pasó de nueve filas a catorce y ahora tiene quince.

Las citas `archivo:línea` se revalidaron el 29/11/2026 contra el árbol actual;
ver «Última verificación» al final para el método exacto.

## Criterio

- **Cableado**: lo llama el bucle de juego o el simulador (`FlightSimulator`,
  `Vessel`, `SolarSystem`, `game/Scripts/*`).
- **Sólo pruebas**: la única referencia de producción es `tests/` o
  `game/Scripts/SelfTest.cs`, que corre con banderas de línea de comandos.
- **Huérfano**: no tiene ninguna referencia fuera de `tests/` y de `SelfTest`.
  Se evalúa por miembro cuando el módulo tiene partes cableadas y partes no.

## Tabla

| Módulo | Llamador (archivo:línea) | Veredicto | Nota |
| --- | --- | --- | --- |
| `Parts/BoosterRules.cs` | `src/Ors.Core/Parts/Vessel.cs:163` (`Thrust` en `ThrustOf`), `:584` (`Thrust` en `ApplyThrust`), `:1112` (`Consume` en `AdvanceSolidBoosters`), `:1412` (`Ignite` en `SetEngines`); entrada del jugador `game/Scripts/Main.cs:445-457` (Enter → `SetEngines(true)` en `:456`) y `:425-426` (Espacio → `SeparateStage`) | Cableado | `Ignite` ya no se llama desde `SeparateStage`: el único camino de encendido es `SetEngines` (`Vessel.cs:1399`). `Burned` (`BoosterRules.cs:49`) tiene lector de producción: `game/Scripts/Hud.Telemetry.cs:219` calcula el tiempo restante y `:232` imprime la línea del booster. |
| `Parts/TractionRules.cs` | `src/Ors.Core/Physics/FlightSimulator.cs:725` (`IsWheel` en `CanRoll`), `:809-810` (`ApplyTraction`), `:841` (`RollingBrake`), `:847` (`MaxRollingSpeed`); `src/Ors.Core/Parts/Vessel.cs:773` (`IsWheel`), `:780` (`WheelLoad`), `:790` (`WheelThrust`); entrada del jugador `game/Scripts/Main.cs:294-302` (flechas) → `Main.cs:349` (`Drive`) → `FlightSimulator.cs:374` (llamada a `StepRolling`, definido en `:786`) | Cableado | Sólo actúa en `FlightMode.Landed` (`FlightSimulator.cs:372-376`), el modo que la nave toma al aterrizar (`:600-606`). El constructor arranca en `FlightMode.Physics` (`:123`) y la nave nace 0,5 m sobre el suelo (`game/Scripts/Main.cs:232-249`). El HUD no usa la carga de referencia: `Hud.Telemetry.cs:300` llama a `WheelLoad` con `Vessel.TotalMass` y la gravedad local, y `:309` pasa esa carga a `WheelThrust`, igual que `Vessel.ApplyTraction`. |
| `Parts/FuelPipeRules.cs` | `src/Ors.Core/Parts/Vessel.cs:1016`, dentro de `DrainFuelTanks` (`Vessel.cs:996`), alcanzado por `Vessel.cs:1062` (`ConsumeFuel`, que drena en `:1078`) ← `FlightSimulator.cs:546` | Cableado | Llamado, pero su resultado sólo cambia el orden de drenaje (`Vessel.cs:1029`); ver la sección de la mecánica inutilizable. |
| `Parts/AbortRules.cs` | `src/Ors.Core/Physics/FlightSimulator.cs:1427` (`AbortRules.Abort` dentro de `Abort`, `:1425`); entrada del jugador `game/Scripts/Main.cs:586` (dentro de `AbortLaunch`, `:584`), disparada por Retroceso en `Main.cs:433-434`; además `game/Scripts/SelfTest.Flight.cs:228` y `:231` | Cableado | El impulso declarado se aplica en `FlightSimulator.cs:1443-1447`. |
| `Parts/BalloonRules.cs` | `src/Ors.Core/Physics/FlightSimulator.cs:504` (`Force`) y `:518` (`Consume`), ambos dentro de `StepOnce` (`:414`) | Cableado | La pieza existe en el catálogo: `balloon_2x2` en `src/Ors.Core/Parts/PartCatalog.cs:535`. |
| `Parts/ControlSurfaceRules.cs` | `src/Ors.Core/Physics/FlightSimulator.cs:430` (`Torque`), dentro de `StepOnce` (`:414`); se aplica en `FlightSimulator.cs:440-442` | Cableado | La pieza `fin_small` está en `PartCatalog.cs:482` y arranca desbloqueada (`src/Ors.Core/Career/CareerRules.cs:69`). |
| `Parts/FairingSplit.cs` | `src/Ors.Core/Physics/FlightSimulator.cs:1366` (`Split`) y `:1373` (`SeparationSpeed`), dentro de `SeparateFairing` (`:1364`); la zona pide la separación en `src/Ors.Core/Parts/ActivationZone.cs:478` | Cableado | El jugador llega por Alt+clic (`game/Scripts/Main.cs:393`) → `ActivationZones.TryActivate` (`Main.cs:658`). Los fragmentos salen como escombros con la velocidad de la regla (`FlightSimulator.cs:1377`). |
| `World/TerrainChunks.cs` | `src/Ors.Core/World/SolarSystem.cs:237` (`ForTile`), `:276` (`For`), `:230-231` (`StepsPerChunk`/`TileIndex`); dibujo `game/Scripts/WorldRenderer.cs:327` | Cableado | La física y el dibujo leen el mismo generador: `SurfaceRadiusAt` (`SolarSystem.cs:201-204`) llama a `TerrainHeightAt` (`:193-194`) y el renderer pide el tramo por `GetTerrainChunk` (`:249-277`); las dos rutas comparten el `TerrainGenerator` cacheado por cuerpo (`:179-190`) y sólo difieren en la interpolación entre muestras, ≤6,6e-5 m en la Tierra. Ver casi-huérfanos. |
| `Career/DifficultyPreset.cs` (`BodyScaleOverrides`) | `src/Ors.Core/World/DefaultSolarSystem.cs:103`; `src/Ors.Core/World/SolarSystem.cs:52-53` (`Add`), `:354`, `:370`; cadena desde `game/Scripts/Main.cs:204` y `:214` | Cableado | Sólo se activa en Difícil y Realista (`DifficultyPreset.cs:219-229`); los nombres de cuerpo de las tablas coinciden con las declaraciones de `DefaultSolarSystem.cs:108-318` (Luna incluida en `:196`). El jugador llega por el botón «Dificultad» del menú (`game/Scripts/Menu.cs:79`, `:141-145`). |
| `Crew/EvaRules.cs` (`Torque`) | `game/Scripts/Main.cs:970`, dentro de `DriveEva` (`Main.cs:926`), llamada desde `Main.cs:266`; teclas W/S en `Main.cs:934` y `:939` (`Thrust` en `:947`) y A/D en `Main.cs:958` y `:963`; la actitud la integra `EvaRules.cs:509` | Cableado | `DrawCrew` (`game/Scripts/WorldRenderer.cs:310-334`) dibuja la marca de rumbo con `CrewMember.Angle` (`:329-330`), así que el giro se ve. |
| `Physics/BaseRules.cs` | `Anchor` → `src/Ors.Core/Parts/ActivationZone.cs:545`; `Release` → `:558`; `Refuel` → `:615`; `Repair` → `:656`; `CanServe` → `:710` (además de `BaseRules.cs:318`, dentro de `Refuel`, y `:398`, dentro de `Repair`); `CanAnchor` sólo desde `Anchor` (`BaseRules.cs:169`); `HasDamagedParts` decide la zona en `ActivationZone.cs:319` y la valida `Repair` en `BaseRules.cs:411` | Cableado | La ruta del jugador es Alt+clic (`game/Scripts/Main.cs:393`) → `Main.cs:655` (`Zones`) → `Main.cs:658` (`TryActivate`) → despacho `ActivationZone.cs:400-413`. La bandera se persiste en `src/Ors.Core/Persistence/SaveGame.cs:369` y `:534`. `Repair` dejó de ser huérfano: lo pide `TryRepairFromBase` (`ActivationZone.cs:636`) con el tramo de servicio `RepairServiceSeconds` (`:180`). |
| `Parts/ActivationZone.cs` | `game/Scripts/Main.cs:655` (`Zones`) y `:658` (`TryActivate`), desde el Alt+clic de `Main.cs:393`; despacho de acciones en `ActivationZone.cs:400-413` | Cableado | Es el único camino de juego a `BaseRules`, `FairingSplit` y las acciones de globo. La variante con flota (`Zones(vessel, simulator, fleet)`, `:210`) es la que habilita el reabastecimiento y la reparación; `Main.cs` pasa `_fleet`, creado en `Main.cs:149`, así que no es nulo en vuelo. |
| `ActivationAction.RepairFromBase` | Declaración del valor en `src/Ors.Core/Parts/ActivationZone.cs:51`; lo elige la zona de base en `:320` cuando la visitante tiene piezas dañadas (`BaseRules.HasDamagedParts`, `:319`); lo despacha `ActivationZone.cs:411` y lo ejecuta `TryRepairFromBase` (`:636`), que llama a `BaseRules.Repair` en `:656`; entrada del jugador `game/Scripts/Main.cs:393` (Alt+clic) → `Main.cs:658` (`TryActivate`); lector de escena `game/Scripts/SelfTest.Base.cs:206-210` (bucle de reparación por la zona) y `:231` (comprobación de que la zona ofrecía reparar) | Cableado | Cierra el ítem 69 de `TODO.md` (`TODO.md:204`, marcado cerrado el 29/11/2026). `Main.cs` no nombra la acción: llega por el despacho genérico del núcleo, así que el único punto que la lee con nombre propio es `ActivationZone`; el resto son pruebas (`tests/Ors.Core.Tests/BaseRepairZoneTests.cs:152`). |
| `Physics/DockedTransfer.cs` | `Move` (`DockedTransfer.cs:77`) desde `DockedTransfer.cs:56` (`TryTransfer`) y desde `src/Ors.Core/Physics/BaseRules.cs:323` (`Refuel`); llamador de juego de `TryTransfer`: `game/Scripts/Main.cs:1191`, tecla U (`Main.cs:529-530`) | Cableado | Dos guardas distintas sobre la misma primitiva: atraque en `TryTransfer` (`DockingRules.CanDock`, `DockedTransfer.cs:51`) y cercanía en `Refuel`. La masa se recalcula en `Move` (`DockedTransfer.cs:128-129`), no en los llamadores. |
| `Physics/ThermalModel.cs` (`CoolInVacuum`) | `src/Ors.Core/Physics/FlightSimulator.cs:494`, dentro de `StepOnce` (`:414`), sólo con densidad cero (`:488`) | Cableado | Cierra el ítem 65 de `TODO.md`: una pieza caliente se enfría en el vacío sin contar dos veces el enfriamiento del aire. |

## Salidas del simulador y sus lectores

Estas tres no son módulos con mecánica propia: son la salida observable de un
paso de simulación. Se verificó que cada una tenga lector de producción.

### `TractionRejection`

`TractionRejection` (`src/Ors.Core/Physics/FlightSimulator.cs:190`) es una
propiedad del simulador, no un módulo con mecánica propia, así que no suma fila
a la tabla. Queda documentada como la salida observable de `TractionRules`:

- se escribe en cada paso de `AdvancePhysics` (`FlightSimulator.cs:353`) y la
  sobrescribe `StepRolling` con la decisión de `ApplyTraction`
  (`FlightSimulator.cs:811`);
- se limpia al entrar en rieles (`FlightSimulator.cs:1122`);
- la lee `game/Scripts/Main.cs:358` y se muestra desde `AnnounceRejection`
  (`Main.cs:985-998`), que llama a `_hud.ShowMessage` (`:996`).

### `ControlTorque`

Se publica en `FlightSimulator.cs:438` antes de aplicar el par (`:440-442`) y se
limpia en las ramas que no consultan aletas (`:346`, `:407`, `:1123`). Lector de
juego: `game/Scripts/Hud.Telemetry.cs:352-361`, que imprime el par y el estado en `:361`.

### `SeparateFairing`

No es una lectura sino una acción: `FlightSimulator.SeparateFairing`
(`FlightSimulator.cs:1364`) es el único camino que crea los escombros del
carenado. Tiene llamador de juego en `ActivationZone.cs:478`, alcanzable por
Alt+clic. No hay otro llamador, y eso es correcto: la regla pura
(`FairingSplit.Split`) no sabe de cuerpos libres.

## Huérfanos

Hoy no hay ninguno. La lista quedó vacía cuando la reparación de base consiguió
su acción de vuelo.

### `BaseRules.Repair` — cerrado, ya tiene acción de vuelo

- Ruta: `src/Ors.Core/Physics/BaseRules.cs:390`. Su llamador de producción es
  `ActivationZones.TryRepairFromBase` (`src/Ors.Core/Parts/ActivationZone.cs:636`),
  que lo invoca en `:656` con el tramo de servicio `RepairServiceSeconds`
  (`:180`). La zona que lo elige es `BaseZone` (`:302`) y la acción la despacha
  `Activate` en `ActivationZone.cs:411`.
- Camino del jugador: Alt+clic (`game/Scripts/Main.cs:393`), que entra en
  `ActivatePartAtClick` (`Main.cs:608`) y llama a `ActivationZones.TryActivate`
  en `Main.cs:658`. La misma llamada aparece en la escena de pruebas
  (`game/Scripts/SelfTest.Base.cs:208`).
- Consumidores de prueba: `tests/Ors.Core.Tests/BaseRepairTests.cs:119`, `:153`,
  `:169` y `:197` (la regla) y `tests/Ors.Core.Tests/BaseRepairZoneTests.cs:181`
  y `:200` (la zona pedida por `TryActivate`).
- Las constantes de balance dejaron de ser exclusivas de las pruebas:
  `RepairIntegrityPerSecond` (`BaseRules.cs:337`) y `RepairPowerPerIntegrity`
  (`:346`) se leen dentro de `Repair`, en `:430` y `:435` respectivamente.
- Qué se agregó: el valor `ActivationAction.RepairFromBase`
  (`ActivationZone.cs:51`), la elección de la acción por estado en la zona del
  módulo (`:319-320`) y el mismo cliente de flota que usa el reabastecimiento
  (`ClosestVisitor`, `:679`). Es el ítem 69 de `TODO.md`, marcado cerrado el
  29/11/2026 (`TODO.md:204`).

## Casi-huérfanos

### 1. `FuelPipeRules.ReachableThroughPipes` no decide qué tanques se drenan

- Ruta: `src/Ors.Core/Parts/FuelPipeRules.cs:68`, consumida en
  `src/Ors.Core/Parts/Vessel.cs:1016`. Su otro consumidor es
  `game/Scripts/SelfTest.cs`, es decir, el camino de pruebas.
- Estado actual: `DrainFuelTanks` arma la lista con **todo** tanque unido
  (`Vessel.cs:1023-1031`) sin filtrar por alcance. El conjunto que devuelve la
  regla se usa únicamente para el desempate de orden
  (`.ThenBy(p => viaPipe.Contains(p.Id) ? 1: 0)`, `Vessel.cs:1029`).
- Consecuencia: un `strut_1x1` en el lugar de la tubería entrega combustible al
  mismo tanque; sólo cambia el desempate de orden. El comentario de la regla
  (`FuelPipeRules.cs:17-24`) ya lo declara, así que la prosa y el código
  coinciden: la tubería no «agrega el tanque que la unión no alcanza», porque el
  tanque entra por estar unido, y la validación estructural considera unida a
  cualquier pieza que toque (`src/Ors.Core/Parts/PartStructure.cs:37-41`, `:135`).
- Qué le faltaría: filtrar la lista de tanques por el alcance calculado
  (`byUnion`/`viaPipe`) en lugar de aceptar todo `Attached`. Es la decisión de
  producto registrada en `TODO.md` ítems 35 y 52, esta última con la decisión
  explícita de dejarla como está el 29/11/2026.

### 2. `SolarSystem.GetTerrainChunk(body, angle)` y `TerrainChunks.ForTile` son sólo pruebas

- Rutas: `src/Ors.Core/World/SolarSystem.cs:216` (sobrecarga de dos argumentos)
  y `src/Ors.Core/World/TerrainChunks.cs:151` (`ForTile`).
- Estado actual: los consumidores de esa sobrecarga son
  `tests/Ors.Core.Tests/TerrainChunkTests.cs:62` y `:67`, más
  `game/Scripts/SelfTest.cs:298`, `:303` y `:329`. Los tres son camino de
  pruebas: `SelfTest` corre con banderas de línea de comandos. La producción usa
  la sobrecarga de ventana variable (`SolarSystem.cs:237`, llamada desde
  `game/Scripts/WorldRenderer.cs:196`), que construye con `TerrainChunks.For`
  (`SolarSystem.cs:264`), no con `ForTile`.
- Consecuencia: la ruta de caché por celda fija (`TerrainChunkSpan` /
  `TerrainChunkStep`, `SolarSystem.cs:20` y `:23`) y `TerrainChunkCount`
  (`SolarSystem.cs:202`) no tienen consumidor de juego. Sigue siendo cierto que
  la mitad «celda fija» de `TerrainChunks` está viva sólo por pruebas.
- Qué le faltaría: un consumidor de producción (por ejemplo, que la física o el
  minimapa pidan tramos por índice) o retirar la sobrecarga y dejar una sola vía
  documentada.

### 3. `BoosterRules.Burned` — resuelto, ya no es casi-huérfano

La versión anterior de esta auditoría lo declaraba sin consumidor de
producción. Ya no es cierto: `game/Scripts/Hud.Telemetry.cs:219` lo usa para calcular el
tiempo de combustión restante de cada booster y el HUD imprime la línea
`Booster solido <restante>/<total> s` (`Hud.Telemetry.cs:232`). Su ruta es
`BoosterRules.Burned` (`src/Ors.Core/Parts/BoosterRules.cs:49`).

El HUD sigue mostrando además el empuje con `Vessel.ActiveThrust`
(`Hud.Telemetry.cs:145`), pero eso ya no es la única lectura de los sólidos: la carga
consumida se informa por separado. Queda retirado de la lista de
casi-huérfanos.

## La mecánica que el jugador no puede usar aunque exista

**La tubería de combustible.** Se puede comprar (`CareerRules.PriceOf`,
categoría `Structural` declarada en `PartCatalog.cs:362`), colocar en el editor
por el camino genérico de colocación (`game/Scripts/Editor.cs:1043-1062`) y
lanzar, pero no cumple su función declarada: no habilita ningún tanque que el
drenaje no alcanzara ya. `DrainFuelTanks` incluye todo tanque unido
(`Vessel.cs:1023-1031`) y la tubería sólo altera el orden (`Vessel.cs:1029`).
En una nave donde todas las piezas se tocan sin necesitar la tubería como
puente —el caso habitual— el recorrido sin tubería alcanza todo tanque unido y
el conjunto devuelto por `ReachableThroughPipes` sale vacío; la pieza se
comporta como una estructural de 1×1 con un efecto de orden marginal.

**La reparación de base — ya no está en esta lista.** Existía sin gesto y desde
el 29/11/2026 el Alt+clic sobre el módulo de base la ofrece cuando la visitante
tiene piezas dañadas (`ActivationAction.RepairFromBase`, `ActivationZone.cs:320`,
ejecutada en `:656`). Cierra el ítem 69 de `TODO.md` (`TODO.md:204`). Queda una
asimetría conocida y deliberada: con otra nave al lado el módulo ofrece servicio
y no soltar, así que el suelte aparece sólo cuando la visitante se aleja
(`ActivationZone.cs:313-324`).

## Lo que no pude verificar

- No ejecuté `dotnet test`: lo corre el padre. Tampoco compilé ni corrí Godot,
  porque la auditoría es sólo lectura y no se modificó código.
- No levanté la escena de Godot. El tramo tecla → acción se confirmó leyendo
  `game/Scripts/Main.cs`; no se observó en ejecución.
- `game/Scripts/SelfTest.cs` sólo corre con banderas de línea de comandos
  (`SelfTest.cs:27-120`), así que no cubre el tramo tecla → acción ni es
  alcanzable desde el menú.
- No verifiqué el aspecto visual del giro del EVA, del terreno dibujado ni del
  carenado al separarse; las conclusiones sobre `DrawCrew` y `SeparateFairing`
  son de código, no de captura.
- No verifiqué en ejecución que el Alt+clic llegue a la pieza buscada: el
  radio de 1,5 m (`Main.cs:622`) se leyó, no se midió en pantalla.
- Fuera de alcance por pedido: `UpgradeRules` y `ActivationZones` tienen deuda
  propia en `TODO.md` (ítems 12, 13 y 71); aquí sólo se auditó la parte de
  bases.

## Última verificación

**Fecha:** 29/11/2026.

**Árbol:** worktree `ors-cableado-3` de este repositorio.

**Método:** no fue una lectura a ojo. Primero se extrajo cada cita del documento
y se comprobó contra el árbol; después se leyó el contexto de las que sostienen
una conclusión.

1. Extracción mecánica de todas las citas: se aplicó la expresión
   `([A-Za-z0-9_]+\.cs):(\d+)|(?:(?<![\w.]\.cs):)(\d+)` al documento completo,
   resolviendo cada `:NNN` sin nombre de archivo contra el último `archivo.cs`
   mencionado antes en el documento. El primer barrido, sobre el documento tal
   como llegó, devolvió 205 apariciones de cita; para cada una se imprimió el
   contenido de la línea citada, no sólo su existencia. El barrido final, sobre
   este documento ya corregido, devolvió 276 apariciones, todas dentro de rango
   y con archivo existente. Las cifras que aparecen como valor anterior en la
   lista de correcciones describen la revisión previa, no el árbol de hoy.
2. Contraste de cada línea con el símbolo que la fila le atribuye, y corrección
   de las que habían quedado corridas por inserciones en el medio de
   `ActivationZone.cs`.
3. Lectura del contexto de los bloques que deciden un veredicto:
   `ActivationZone.cs:20-89`, `:176-220`, `:260-379`, `:380-499`, `:560-700`;
   `BaseRules.cs` por búsqueda de símbolos (`Anchor` `:165`, `Release` `:185`,
   `CanServe` `:249`, `Refuel` `:310`, `Repair` `:390`, `HasDamagedParts` `:202`);
   `DockedTransfer.cs:115-133`; `FlightSimulator.cs:598-608`;
   `SolarSystem.cs:216-220`; `DifficultyPreset.cs:215-236`;
   `game/Scripts/Main.cs:196-220`, `:286-315`, `:386-415`, `:521-537`,
   `:600-672`; `game/Scripts/SelfTest.Base.cs:49-152`, `:199-248`;
   `game/Scripts/Menu.cs:141-146`.
4. Conteo de líneas de los archivos citados, para descartar citas fuera de rango:
   `Vessel.cs` 1534, `FlightSimulator.cs` 1458, `ActivationZone.cs` 729,
   `BaseRules.cs` 453, `Main.cs` 1665, `SelfTest.cs` 2353.

**Resultado:** la lista de huérfanos quedó vacía y la tabla tiene quince filas.
Se corrigieron dieciséis citas vencidas (dos de ellas repetidas en dos lugares:
el `434` de `ActivationZone.cs` en la fila de `FairingSplit` y en la sección de
`SeparateFairing`, y el `369` de `BaseRules.cs` en la tabla y en la sección de
huérfanos): `ActivationZone.cs:434` → `:478`, el bloque de `BaseRules` de la
tabla (`Anchor` `:501` → `:545`, `Release` `:514` → `:558`, `Refuel` `:571` →
`:615`, `CanServe` `:625` → `:710`, los otros llamadores de `CanServe`
`:297`/`:377` → `:318`/`:398`, el despacho `:365-367` → `:411` y la ruta de
`Repair` `:369` → `:390`), la sobrecarga con flota `:184` → `:210`, el `Move` de
`Refuel` `BaseRules.cs:302` → `:323`, y en la sección de huérfanos
`RepairIntegrityPerSecond` `:316` → `:337`, `RepairPowerPerIntegrity` `:325` →
`:346` y el rango del módulo de base `:270-282` → `:302-325`. Se aclararon dos
citas que dependían del contexto para resolver el archivo: `DockedTransfer.cs:51`
y `DockedTransfer.cs:128-129`.

Además se corrigieron tres afirmaciones que el código ya no sostiene:

1. «`Repair` no tiene llamador»: lo llama `ActivationZone.cs:656`.
2. «`Repair` es el ítem 69 abierto de `TODO.md`»: está cerrado
   (`TODO.md:204`).
3. «El módulo de base sólo ofrece anclar, reabastecer o soltar»: ofrece cuatro
   acciones y la de servicio se elige por estado (`ActivationZone.cs:317-324`).

Los miembros que el cambio de hoy podía dejar sin llamador se revisaron uno por
uno y todos conservan lector de producción: `HasDamagedParts`
(`ActivationZone.cs:319`, `BaseRules.cs:411`), `RepairServiceSeconds`
(`ActivationZone.cs:656`), `DockedTransfer.Move` (`DockedTransfer.cs:56`,
`BaseRules.cs:323`), `TractionRules.WheelLoad` (`Vessel.cs:780`, `Hud.Telemetry.cs:300`),
`TractionRules.SlopeAcceleration` (`FlightSimulator.cs:829`),
`ThermalModel.CoolInVacuum` (`FlightSimulator.cs:494`),
`FlightSimulator.SeparateFairing` (`ActivationZone.cs:478`), `ControlTorque`
(`Hud.Telemetry.cs:361`) y `TractionRejection` (`Main.cs:358`).

## Key Learnings

- Un llamador no prueba que la regla gobierne algo: `ReachableThroughPipes`
  tiene llamador, pero su resultado se descarta salvo para ordenar. La auditoría
  tiene que leer el consumo del resultado, no sólo la referencia.
- Un módulo cableado puede tener miembros huérfanos, y clasificar por módulo lo
  esconde: `BaseRules` tenía anclaje y servicio cableados mientras `Repair` no
  llegaba por ningún lado. El hueco no se cerró en la regla —ya estaba escrita,
  con sus tres rechazos y sus pruebas— sino al agregarle su valor de
  `ActivationAction` y su rama en la zona del módulo. Un huérfano se cierra en
  la capa que el jugador pulsa, no donde vive la cuenta.
- La zona de activación es el verdadero punto de cableado de esta tanda: si
  `ActivationZones` no ofrece la acción, la regla no existe para el jugador
  aunque tenga pruebas, constantes y resultado propio.
- `TerrainChunks` sigue partido en dos caminos: el de ventana variable lo usa el
  render y el de celda fija sólo lo usan las pruebas, ahora incluido `SelfTest`.
  Un módulo puede estar «cableado» y aun así tener una mitad muerta.
- La física del terreno no es una ruta distinta del dibujo: las dos leen el
  `TerrainGenerator` cacheado por cuerpo (`SolarSystem.cs:179-190`) y sólo difieren
  en la interpolación entre muestras del tramo: ≤6,6e-5 m y ≤5,0e-4 px en la
  Tierra con la nave en el suelo. No hay que cambiar la ruta de `SurfaceRadiusAt`
  para que la colisión coincida con lo dibujado (ítem 324,.
  tramos es una optimización de dibujo, no del simulador. Cualquier trabajo
  futuro sobre colisión con tramos tiene que cambiar esa ruta.
- Las citas envejecen en bloque: un archivo que crece unas decenas de líneas
  invalida todas las citas posteriores al punto de inserción. Revalidar de
  memoria no sirve; hay que volver a buscar el símbolo en cada pasada.
- Una cita puede existir y aun así estar vencida: `BaseRules.cs:369` tenía línea,
  pero apuntaba a un comentario y no a `Repair`. Comprobar que la línea existe no
  alcanza; hay que leer su contenido y compararlo con el símbolo que la fila
  promete.
- Una afirmación de auditoría también envejece cuando el código cambia de
  nombre: el HUD nunca leyó `CurrentThrust`, pero la nota lo daba por hecho. La
  cita se valida contra el árbol o se retira.
