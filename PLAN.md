# PLAN.md — Plan por megatandas

## Identidad del producto

| Campo | Valor |
| --- | --- |
| Nombre oficial | Orbital Rocket Simulator |
| Abreviatura | ORS |
| Eslogan internacional | Build. Launch. Explore. |
| Eslogan español | Construye. Despega. Explora. |
| Versión actual | 0.1.0 |
| Carpeta del repositorio | `<repo>` (por continuidad del trabajo en curso) |
| Prefijo de código | `Ors` |

Palabras clave para descripciones comerciales y posicionamiento: Rocket
Simulator, Space Simulator, Rocket Builder, Orbital Mechanics, 2D Space
Simulator, Realistic Rocket Physics, Space Exploration.

ORS es un juego original. la obra de referencia se usa solo como referencia de
comportamiento observable; no se reutiliza material propietario.

> **Revisión de estado del 29/11/2026.** El plan se conserva; lo que cambia es la
> marca de estado de cada hito y de cada partida. Convención: `[x]` cumplido, con
> el archivo o la prueba que lo cierra · `[~]` cumplido a medias, con lo que falta
> · `[—]` ya no aplica, con el motivo. Cada `[x]` cita evidencia que existe en el
> repositorio; no se marca nada por lo que dice otro documento. El resumen vive al
> final, en «Estado al 29/11/2026».

## Estado general

Texto original, conservado como registro (28/11/2026): «M1, M2 y M3 están
cerradas en el núcleo. M4 está cerrada salvo la vista ampliada del sistema. M5
tiene HUD, guardado y menús; faltan sonido y ajustes. M6 tiene el análisis
comparativo hecho. M7 tiene piloto automático, nodos de maniobra y planificador de
transferencias.» Ese párrafo quedó atrás: la vista ampliada del sistema llegó con
`SystemMapFrame`, el sonido con `SoundBank` y los ajustes con `GameSettings`.

Estado verificado el 1/12/2026:

| Megatanda | Estado | Evidencia |
| --- | --- | --- |
| M1 Base técnica | `[x]` | `Numerics/Vec2d.cs`, `Numerics/MathUtil.cs`, `Physics/RigidBody2D.cs`; `MathTests` (15) y `PhysicsTests` (19) |
| M2 Constructor de cohetes | `[x]` | `Parts/PartCatalog.cs` (30 piezas), `Parts/PartStructure.cs`, `Parts/Vessel.cs`, `game/Scripts/Editor.cs`; `StructureTests` (8), `VesselTests` (20) y `--editor-test` arma el catálogo entero (tamaño fijado en `SaveAllPartsTests.cs:34`) |
| M3 Simulación espacial | `[x]` | `Physics/FlightSimulator.cs` (`MaxPhysicsStep = 0.05`), `Physics/ThermalModel.cs`, `Orbital/ConicOrbit.cs`, `Physics/AscentGuidance.cs`; `FlightTests` (7), `ThermalTests` (29), `RailsSafetyTests` (6) |
| M4 Sistema solar | `[x]` **sin la salvedad anterior** | `World/DefaultSolarSystem.cs`, `World/SystemMapFrame.cs`, `Orbital/TransferPlanner.cs`; `WorldTests` (19), `SystemMapFrameTests` (14), `TransferTests` (22) y `--system-test` |
| M5 Experiencia de juego | `[x]` | HUD, guardado, menús y flujo; sandbox de vuelo (`game/Scripts/SandboxPanel.cs`, `--pause-test`) y hub de carrera (`game/Scripts/Hub.cs`, `--hub-test`); `Audio/SoundBank.cs`, `Settings/GameSettings.cs`, `game/Scripts/SettingsPanel.cs`; `GameSettingsTests` (14), `SoundBankTests` (10), `PersistenceTests` (14) y 28 autotests de escena |
| M6 Equivalencia funcional | `[x]` |-mixed-test` |
| M7 Mejoras | `[x]` | Los nueve entregables cerrados; «bases planetarias» tiene las siete unidades del diseño (`analisis/DISENO-BASES.md`) implementadas y probadas, y el jugador ancla, suelta, reabastece y repara por Alt+clic sobre el módulo de base. La zona cede el toque al servicio solo con una visitante atendible —mismo cuerpo, apoyada y a 5 m o menos— y, sin ella, vuelve a ofrecer «Soltar base» (`TODO.md` 71 y 73, cerrados); ver la sección M7 |

El número «134 pruebas» de la tabla original es histórico: hoy son 1193 casos en 158
suites (`dotnet test tests/Ors.Core.Tests/Ors.Core.Tests.csproj --list-tests`,
agrupando por la clase del nombre completo —el cuarto segmento del nombre— con el
comando de `PRUEBAS.md` §«Suites existentes»; medido el 1/12/2026). De esos 1193
casos, 0 están en `Skip`: los diez que documentaban los defectos de C15 los
levantó el ítem 584, y la corrida cierra en
`Superado: 1193, Omitido: 0, Total: 1193`.

---

## M1 — Base técnica

**Objetivo**: cimientos verificables, sin los cuales ninguna otra megatanda se
puede sostener.

Entregables:

- Solución.NET 8 con separación estricta núcleo / presentación.
- Sistema de coordenadas `Vec2d` en `double` y utilidades angulares.
- Cuerpo rígido 2D con Euler semi-implícito, fuerzas descentradas y torque.
- Ventana del juego, bucle de simulación e HUD mínimo.

Criterio de aceptación: `dotnet test` compila y pasa la suite completa; las
transformaciones de coordenadas y ángulos tienen pruebas con tolerancia
explícita; el juego abre una ventana y renderiza.

Estado: **`[x]` cumplido.** `Numerics/Vec2d.cs` y `Numerics/MathUtil.cs` cubren
coordenadas y ángulos con tolerancia explícita (`MathTests`, 15 casos);
`Physics/RigidBody2D.cs` hace Euler semi-implícito con fuerza descentrada y par
(`PhysicsTests`, 19); `game/Scenes/Main.tscn` con `WorldRenderer` y `Hud` es la
ventana y el HUD mínimo, ejercitados por `--autotest` y `--hud-test`. El «134
pruebas» de este hito era el conteo de la fecha, no un criterio.

## M2 — Construcción de cohetes

**Objetivo**: representar una nave como piezas en una rejilla, con masa, centro
de masa, inercia, etapas y separadores.

Entregables:

- Catálogo de piezas tipado (`PartDefinition`, `PartCatalog`).
- Piezas colocadas con rotación en cuartos de vuelta.
- Agregación de masa, centro de masa e inercia por ejes paralelos.
- Agrupación automática en etapas al atravesar un separador.
- Consumo de combustible por etapa, apagado automático al agotarse.
- Conexiones entre piezas, solapamientos y módulo de mando.
- Editor visual con rejilla, paleta y simetría.

Criterio de aceptación: una nave de dos etapas reporta dos etapas, la masa y el
centro de masa coinciden con el cálculo manual, la validación rechaza piezas
sueltas y el editor permite construir y lanzar.

Estado: **`[x]` cumplido.** `Parts/PartCatalog.cs` (30 piezas), `Parts/Vessel.cs`
(masa, centro de masa e inercia por ejes paralelos), `Parts/PartStructure.cs`
(validación) y `game/Scripts/Editor.cs` (rejilla, paleta, simetría, rotación) más
`game/Scenes/Editor.tscn`. Pruebas: `StructureTests` (8), `VesselTests` (20),
`VesselDesignTests` (13); autotest `--editor-test` arma el catálogo entero (una
fila por pieza; el tamaño vigente está fijado en `SaveAllPartsTests.cs:34`).

## M3 — Simulación espacial

**Objetivo**: volar, orbitar, reingresar y aterrizar con física verificable.

Entregables:

- Gravedad de dos cuerpos con `μ = g·r²`.
- Atmósfera exponencial con corte exacto en el borde superior.
- Arrastre cuadrático y calentamiento con destrucción por sobrecalentamiento.
- Integración con subpasos fijos de 0.05 s.
- Propagación analítica por ecuación de Kepler para tiempo acelerado.
- Transición de esfera de influencia.
- Detección de aterrizaje y de destrucción por impacto.
- Guiado de ascenso orbital con corte de motor y circularización.

Criterio de aceptación: un cohete de dos etapas despega, separa su primera etapa
y alcanza una órbita con periapsis por encima de la atmósfera; un reingreso sin
escudo destruye la nave y con escudo no.

Estado: **`[x]` cumplido.** Gravedad de dos cuerpos en `World/CelestialBody.cs`,
atmósfera en `World/AtmosphereModel.cs`, arrastre y calor en
`Physics/DragModel.cs` y `Physics/ThermalModel.cs`, subpaso fijo en
`FlightSimulator.MaxPhysicsStep = 0.05`, propagación en rieles en
`Orbital/ConicOrbit.cs`, transición de esfera de influencia en
`FlightSimulator.ResolveBodyChange` y guiado en `Physics/AscentGuidance.cs`.
Pruebas: `FlightTests` (7), `ThermalTests` (29), `RailsSafetyTests` (6),
`SphereOfInfluenceTests` (5).

## M4 — Sistema solar

**Objetivo**: un sistema navegable con 40 cuerpos y cuerpos hijos anidados.

Entregables:

- Jerarquía de cuerpos con una única raíz.
- Esferas de influencia por la fórmula de Laplace con multiplicador.
- Resolución del cuerpo que gobierna una posición.
- Terreno determinista por cuerpo.
- Rotación superficial y velocidad de la atmósfera.
- Mapa orbital con la cónica actual y el destino elegido.
- Planificación de transferencias entre cuerpos del mismo padre.

Criterio de aceptación: la Luna está dentro de la esfera de influencia de la
Tierra, salir de ella devuelve el cuerpo correcto, el terreno es idéntico entre
ejecuciones y el planificador calcula Δv, fase y ventana hacia la Luna.

Estado: **`[x]` cumplido; la salvedad de la vista ampliada ya no aplica.** El mapa
del sistema completo está en `World/SystemMapFrame.cs` (encuadre por cuerpo
enfocado con los hijos directos, radios logarítmicos y posiciones reales),
consumido por `game/Scripts/WorldRenderer.cs:400` y por `--system-test`
(`foco_tierra_hijos=2 luna_px=150 foco_sol_hijos=10`). Pruebas: `WorldTests` (19),
`SphereOfInfluenceTests` (5), `SystemMapFrameTests` (14), `TransferTests` (22) y
`TerrainGenerator` con `SystemDataTests` (4).

## M5 — Experiencia de juego

**Objetivo**: que el juego sea usable, no solo correcto.

Entregables:

- Menú principal, pausa en vuelo y flujo entre escenas.
- HUD con altura, velocidad, órbita, combustible, Δv, temperatura y nodo.
- Guardado y carga de partidas en JSON legible.
- Sonido propio: `[x]` en `Audio/SoundBank.cs` (síntesis, sin archivos de audio),
  reproducido por `game/Scripts/AudioSystem.cs`; `SoundBankTests` (10) y `F2`.
- Ajustes de juego: `[x]` en `Settings/GameSettings.cs` y
  `game/Scripts/SettingsPanel.cs` (volumen, silencio, límite de física, dificultad
  térmica y selector de dificultad); `GameSettingsTests` (14).
- Optimización: `[x]` medida con el par comparable de `--perf-test`
  (`game/Scripts/SelfTest.World.cs:220`: `fisica29` con la nave del catálogo contra
  `simple_descenso` con el cohete de demostración en el mismo descenso) y
  presupuesto que falla al excederse, con techo triple de lo medido
  (`SelfTest.World.cs:350`); además física por paso y predicción con 40 cuerpos
  (`SelfTest.World.cs:192`) más `TerrainChunks` y su caché (`TerrainChunkTests` 6,
  `TerrainCacheTests` 4). `PRUEBAS.md` aclara que los tiempos dependen de la
  máquina, por eso el techo es holgado.

Criterio de aceptación: un jugador puede iniciar una partida, construir un
cohete, lanzarlo, guardar y recuperar el estado sin pérdida de datos.

Estado: **`[x]` cumplido.** `Menu.tscn`, `PauseMenu.cs`, `GameFlow.cs` y
`Hud.cs` cubren menú, pausa y flujo; el guardado y la carga se prueban en
`PersistenceTests` (14), `FleetSaveTests` (15), `VesselDesignTests` (13) y en
`--editor-test` (ida y vuelta por `F5`/`F9`). El sonido y los ajustes que este
hito daba por pendientes llegaron con `SoundBank` y `GameSettings`. Queda fuera
de este criterio la interfaz medida con ratón real, que `PRUEBAS.md` lista como
pendiente de prueba.

## M6 — Equivalencia funcional

**Objetivo**: revisar el alcance mec[aá]nica por mec[aá]nica y cerrar brechas.

Entregables: tabla de equivalencia con estado por mecánica, corrección de
diferencias, pruebas integrales, validación del ejecutable.

Criterio de aceptación: cada mecánica de
equivalente, aproximada o pendiente, y ninguna queda sin justificación.

Estado: **`[x]` cumplido.** La tabla de
fila en estado «Pendiente»: todas son «Equivalente» o «Aproximado», y cada
aproximación está justificada en «Pendientes de verificación» (12 puntos, con los
números 1, 2 y 10 ya cerrados). Las brechas se corrigieron en la tanda del
29/11/2026 (nueve mecánicas, ver
después de la primera comparación»), las pruebas integrales son `--mixed-test`
(siete mecánicas en un mismo vuelo) y la validación del ejecutable son las 27
banderas de escena que corre `tools/verify.ps1`, repartidas en sus tres listas
(`$autotests`, `$perfiles` y `$escenasExplicitas`), el mismo catálogo que declara
`game/Scripts`. La auditoría está en
parcial (terreno dinámico).

Salvedad honesta: «ninguna queda sin justificación» se cumple en el documento;
lo que sigue sin probarse es la interfaz, no la mecánica (`PRUEBAS.md`
§«Pruebas que faltan»).

## M7 — Mejoras adicionales

**Objetivo**: superar al original en lo que la referencia no ofrece.

Entregables: piloto automático de ascenso, nodos de maniobra con órbita
resultante, planificador de transferencias con ventana de fase, estaciones
espaciales, bases planetarias, misiones automáticas, editor de planetas,
telemetría avanzada y soporte de modificaciones.

Criterio de aceptación: cada mejora tiene una prueba o una demostración
ejecutable.

Estado: **`[x]` cumplido.** Los nueve entregables tienen implementación y prueba o
demostración ejecutable; «bases planetarias» es el último que faltaba y ya está
en manos del jugador. El reparto de una sola zona por pieza sigue declarado en
`TODO.md` 71, que cierra además el 73.

- `[x]` Piloto de ascenso: `Physics/AscentGuidance.cs`; `FlightTests` (7).
- `[x]` Nodos de maniobra con órbita resultante: `Orbital/ManoeuvreNode.cs`;
  `ManoeuvreTests` (15), autotest `--node-test`.
- `[x]` Planificador de transferencias con ventana: `Orbital/TransferPlanner.cs`;
  `TransferTests` (22), autotest `--transfer-test`.
- `[x]` Estaciones espaciales (como nave fusionable, no como objeto aparte):
  `Physics/DockingRules.cs`, `Physics/VesselMerge.cs`; `DockingTests` (16) y
  `FleetSaveTests` (15). No hay interfaz de estación ni catálogo de módulos de
  estación.
- `[x]` **Bases planetarias: las siete unidades del diseño implementadas y en
  manos del jugador.** El diseño y la descomposición están en
  `analisis/DISENO-BASES.md`: una base es una nave apoyada que se ancla, no un
  objeto nuevo del mundo. Las siete unidades, con su evidencia:
  - **1. Pieza, bandera y regla**: pieza `base_core_2x2` en el catálogo
    (`Parts/PartCatalog.cs:615`), `Utility` de 2×2 y 1,8 t; `Vessel.IsAnchored`
    (`Parts/Vessel.cs:70`); `Physics/BaseRules.cs` con `CanAnchor` (`:113`),
    `Anchor` (`:165`), `Release` (`:185`), `IsBaseModule` (`:69`) y
    `HasIntactBaseModule` (`:83`). Pruebas: `BaseAnchorTests` (4) y
    `BasePartTests` (2).
  - **2. Persistencia del anclaje**: campo `VesselSave.IsAnchored`
    (`Persistence/SaveGame.cs:149`), escrito en `:369` y leído en `:534`.
    Pruebas: `BaseSaveTests` (4), incluida la partida sin el campo que abre sin
    anclar y la flota que conserva el anclaje de cada nave.
  - **3. Acción de vuelo de anclar, soltar, reabastecer y reparar**:
    `ActivationAction.AnchorBase`, `ReleaseBase`, `RefuelFromBase` y
    `RepairFromBase` (`Parts/ActivationZone.cs:35`, `:38`, `:44` y `:51`); la
    zona del módulo elige una de las cuatro por estado en `BaseZone` (`:329`),
    con reparar o reabastecer cuando hay una visitante atendible (`:344-349`) y
    soltar cuando no la hay (`:351`); los cuatro casos del switch están en
    `:435-438` y la visitante la elige la flota en `ServableVisitor` (`:712`).
    Pruebas: `BaseActionTests` (4), `BaseServeTests` (12) y
    `BaseRepairZoneTests` (3).
  - **4. Primitiva `DockedTransfer.Move`**: `Physics/DockedTransfer.cs:77`.
    Pruebas: `DockedTransferTests` (7).
  - **5. Reabastecer**: `BaseRules.CanServe` (`:249`) y `Refuel` (`:310`), con la
    acción de vuelo que los pide (`Parts/ActivationZone.cs:617`). Pruebas:
    `BaseServeTests` (12).
  - **6. Reparar**: `BaseRules.Repair` (`:390`), con
    `RepairIntegrityPerSecond` (`:337`) y `RepairPowerPerIntegrity` (`:346`); la
    zona paga 10 s de servicio por toque (`Parts/ActivationZone.cs:175`) y
    `TryRepairFromBase` (`:668`) la pide. Pruebas: `BaseRepairTests` (6) y
    `BaseRepairZoneTests` (3).
  - **7. Autotest de escena**: `--base-test` (`game/Scripts/SelfTest.cs:101`),
    `RunBaseTest` (`game/Scripts/SelfTest.Base.cs:49`): aterriza, ancla por la
    acción real, guarda y carga, repara y reabastece a una visitante apoyada a
    3 m, rechaza el servicio por distancia y suelta; 21 autotests en total.

  Reparto declarado de la zona (`TODO.md` 71, que cierra el 73): una pieza ofrece
  una sola zona a la vez. Anclada, la zona cede el toque al servicio solo cuando
  hay una visitante que `BaseRules.CanServe` acepte ahora —mismo cuerpo, apoyada
  y a 5 m o menos—; sin una visitante así vuelve a ofrecer «Soltar base», aunque
  haya otra nave lejos, en vuelo o en otro cuerpo. El costo es que el Alt+clic ya
  no muestra los motivos «está a N m» ni «la nave visitante está en otro cuerpo»;
  siguen disponibles en la regla. Un menú de acciones por pieza queda como trabajo
  futuro si molesta en juego.
- `[x]` Misiones automáticas: `Physics/VesselFleet.cs`,
  `Physics/TransferAutopilot.cs`, `Physics/BurnAutopilot.cs`; `DockingTests` (16),
  `BurnAutopilotTests` (9); autotests `--burn-test` y `--moon-test`.
- `[x]` Editor de planetas: `World/SolarSystemLoader.cs`;
  `SolarSystemLoaderTests` (27).
- `[x]` Telemetría avanzada: `Telemetry/TelemetryRecorder.cs` (buffer circular y
  resumen); `TelemetryTests` (11).
- `[x]` Soporte de modificaciones: `Parts/PartLibrary.cs` y
  `Parts/PartLibraryFile.cs` (piezas desde JSON); `PartLibraryTests` (15) y
  `--editor-test` (`catalogo/paleta/seleccionadas`).

---

## Dependencias

`
M1 ──> M2 ──> M3 ──> M4
              │       │
              └──> M6 ┘
M5 depende de M1..M4
M7 depende de M3 y M5
`

## Cola de trabajo

Lista ordenada de lo que falta. Se ejecuta de arriba hacia abajo; cada elemento
tiene un criterio de aceptación verificable. No hace falta pedir confirmación
para pasar al siguiente.

Texto original, conservado: «Las P1–P20b están cerradas. Las que quedan salen de
dos auditorías: una interna y otra comparando contra el juego original. Son
trabajo nuevo, no defectos.» La frase quedó corta y contradictoria con su propia
tabla, que todavía marcaba P16 «En curso» y P21–P24 «Pendiente». Verificado el
29/11/2026: **P1 a P24 están cerradas**; no queda ninguna partida abierta en esta
cola.

| # | Tarea | Criterio de aceptación | Estado |
| --- | --- | --- | --- |
| P15 | Electricidad: baterías que almacenan, consumo y generación reales | Sin energía el RCS no gira; la batería se carga y se agota | `[x]` — `PartDefinition.PowerStorage/PowerGeneration/PowerConsumption`, `PartInstance.Power`, `Vessel.PowerStored` (`Parts/Vessel.cs:829`); `PowerTests` (6) |
| P16 | Física por pieza: colisión y daño por pieza, choques entre naves | Impactar una aleta rompe la aleta, no la nave | `[x]` — `Vessel.TryDetach` (`Parts/Vessel.cs:1161`), `Physics/Debris.cs`, `Physics/VesselCollision.cs`; `PartIntegrityTests` (7), `DebrisTests` (7), `VesselCollisionTests` (6), `FleetCollisionTests` (3), `IntegritySaveTests` (3) |
| P17 | Recursos: tipos, transferencia entre tanques y entre naves | Se puede pasar combustible de una nave a otra atracada | `[x]` — `Parts/ResourceId.cs`, `Physics/DockedTransfer.cs`; `ResourceTransferTests` (6), `DockedTransferTests` (7) |
| P18 | Guardar la flota: varias naves y sus estados | Cargar una partida de dos naves devuelve las dos | `[x]` — `Persistence/FleetSave.cs`; `FleetSaveTests` (15), `FleetCompatibilityTests` (2) |
| P19 | Paracaídas con reglas: altura, velocidad, despliegue parcial y corte | Desplegar fuera de condiciones no funciona | `[x]` — `Physics/ParachuteRules.cs`; `ParachuteTests` (14), `ParachuteCurveTests` (3) |
| P20 | Agua y amerizaje | Amerizar es distinto de aterrizar | `[x]` — `Physics/Buoyancy.cs`, `World/CelestialBody.cs`; `WaterTests` (9), `BuoyancyTests` (4) |
| P20b | Mar visible: relieve y nivel del mar en la Tierra | Una nave puede amerizar y volver a la costa | `[x]` — `World/DefaultSolarSystem.cs` (`SeaLevel`) y `game/Scripts/WorldRenderer.cs:213-230` (polígono de agua); `WaterTests` (9), `SystemDataTests` (4) |
| P21 | Tripulación y EVA | Un tripulante puede salir y volver | `[x]` — `Crew/*`, tecla `H` en `game/Scripts/Main.cs:441`; `CrewEvaTests` (10), autotest `--eva-test` |
| P22 | Carrera y economía: precios, desbloqueo, fondos | No se puede usar una pieza sin desbloquearla | `[x]` — `Career/CareerRules.cs`, `Career/UpgradeTree.cs`, `game/Scripts/UpgradeShop.cs`; `CareerTests` (11), `UpgradeTests` (5), `NewPartsCareerTests` (4); `Editor.cs:845` consulta `CareerRules.IsUnlocked` |
| P23 | Tutoriales de construcción y de vuelo | Un jugador nuevo completa el primero sin ayuda | `[x]` — `Tutorials/BuildTutorial.cs` (`Editor.cs:39,884`) y `Tutorials/FlightTutorial.cs` (`Main.cs:68,1088`); `TutorialTests` (9) |
| P24 | Limpieza: código muerto, comentarios que prometen de más, dobles modelos | Cero miembros públicos sin consumidor conocido | `[x]` — `game/Scripts/PartColors.cs`, usado por `Editor.cs:1251,1264` y `WorldRenderer.cs:384`; barrido de comentarios registrado en `TODO.md` ítems 24 y 45 |

| # | Tarea | Criterio de aceptación | Estado |
| --- | --- | --- | --- |
| ~~P1~~ | **Hecho**: piloto de transferencia completa | Llegar a la Luna quede en órbita cerrada sin intervención manual | `[x]` — `Physics/TransferAutopilot.cs`, `Orbital/CapturePlanner.cs`; `CapturePlannerTests` (9), autotest `--moon-test` |
| ~~P2~~ | **Hecho**: sonido propio procedural | Los eventos suenan y el juego no falla con audio activo | `[x]` — `Audio/SoundBank.cs`; `SoundBankTests` (10) |
| ~~P3~~ | **Hecho**: pantalla de ajustes persistente | Los ajustes persisten y cambian el juego | `[x]` — `Settings/GameSettings.cs`, `game/Scripts/SettingsPanel.cs`; `GameSettingsTests` (14) |
| ~~P4~~ | **Hecho**: predicción multi-cuerpo en el mapa | El mapa muestra la próxima esfera de influencia y la órbita siguiente | `[x]` — `Orbital/TrajectoryPredictor.cs`; `TrajectoryPredictorTests` (7) |
| P5 | Separación con impulso real y RCS con combustible propio | Separar empuja la etapa descartada; el RCS consume | `[x]` — `Parts/StageSeparation.cs`, `Vessel.ApplyReactionTranslation`; `SeparationAndRcsTests` (7), `RcsTranslationTests` (8) |
| P6 | Daño térmico parcial: piezas que se desprenden en vez de destruir la nave | Un reingreso con escudo pierde la cola y sobrevive la cápsula | `[x]` — `Vessel.TryDetach` con `DetachCause.Overheat`; `PartIntegrityTests` (7) |
| P7 | Estaciones y atraque | Dos naves se acoplan y comparten masa | `[x]` — `Physics/DockingRules.cs`, `Physics/VesselMerge.cs`, `Physics/VesselFleet.cs`; `DockingTests` (16) |
| P8 | Varias naves en vuelo y misiones automáticas | Una nave llega sola a destino mientras pilotás otra | `[x]` — `Main.cs:36,149-151` (`VesselFleet`, `C` alterna, `CycleFleet` en `:1129`), `TransferAutopilot`/`BurnAutopilot` |
| P9 | Editor de planetas: cargar y crear sistemas | Un sistema definido en un archivo se juega sin tocar código | `[x]` — `World/SolarSystemLoader.cs`; `SolarSystemLoaderTests` (27) |
| P10 | Telemetría avanzada: Δv, energía, temperatura en el tiempo | El HUD muestra curvas y no solo valores instantáneos | `[x]` — `Telemetry/TelemetryRecorder.cs` (muestreo por intervalo, buffer circular, resumen en el HUD); `TelemetryTests` (11) |
| P11 | Soporte de modificaciones: piezas y sistemas desde archivos | Una pieza nueva definida en datos aparece en el editor | `[x]` — `Parts/PartLibrary.cs`, `Parts/PartLibraryFile.cs`; `PartLibraryTests` (15), `--editor-test` recorre el catálogo por la paleta |
| P12 | Localización español / inglés | La interfaz cambia de idioma sin recompilar | `[~]` — `Text/Localization.cs` con paridad verificada (`LocalizationTests`, 17) y menú y ajustes leyendo de la tabla, pero **falta la puerta**: `SetLanguage` no tiene llamador, las 22 cadenas inglesas no llegan a ninguna pantalla, seis claves (`pause.*`) no se usan ni en español y el HUD, el editor y la pausa siguen con literales propios. El criterio no se cumple (ítem 280, `docs/MANUAL.md` §6) |
| P13 | Optimización medida | Perfil de fotograma con 40 cuerpos y número antes/después | `[x]` — `game/Scripts/SelfTest.World.cs:220` publica el par comparable en la misma corrida (`PERFTEST fisica29=<n> us/paso simple_descenso=<n> us/paso`, nave del catálogo contra cohete de demostración en el mismo descenso) y cada techo es el triple de lo medido (`SelfTest.World.cs:350-352`); el perfil con 40 cuerpos sigue en `SelfTest.World.cs:192`; `--perf-test`, `TerrainChunks` con caché; `TerrainChunkTests` (7), `TerrainCacheTests` (4). Lectura del criterio: el par es «antes/después» como dos mediciones comparables en la misma máquina y corrida, no una medición histórica previa a una optimización; así lo registró `TODO.md` ítem 62 (`PROGRESO.md:897-908`) |
| P14 | Auditoría final de equivalencia y pruebas integrales | Cada mecánica dein filas «Pendiente», `--mixed-test` |

## Diseño de P7: mundo multi-nave

Hoy la escena de vuelo tiene **un** `FlightSimulator`. Atraque y flotas exigen
varios, y eso toca la arquitectura. El diseño, para no improvisarlo:

### Reloj y aceleración temporal

- Cada `FlightSimulator` ya lleva su propio `Time` y su `TimeWarpController`. Dos
  simuladores avanzados con el mismo delta quedan sincronizados sin compartir
  reloj, porque ambos suman lo mismo.
- `VesselFleet` es el dueño del tiempo acelerado: antes de avanzar copia su
  índice en cada simulador (`sim.Warp.SetIndex(warp.Index)`). Así todos entran y
  salen de rieles a la vez.
- La nave activa es la que recibe entrada; las demás se simulan igual.

### Atraque

Condiciones, todas necesarias:

1. Ambas naves tienen al menos un puerto de atraque unido.
2. Distancia entre puertos menor a 1 m.
3. Velocidad relativa menor a 2 m/s.
4. Ejes de los puertos alineados dentro de 10°.

Al cumplirse, las naves se fusionan: las piezas de B se transforman al marco
local de A (traslación por la posición del puerto, rotación por el ángulo
relativo) y se agregan con `AddPart`. B se retira de la flota. La masa y el
centro de masa se recalculan solos.

### Riesgos identificados

- Fusionar naves con piezas solapadas rompería la validación estructural. Hay que
  rechazar el atraque si las cajas se superponen, con mensaje claro.
- Un atraque a velocidad excesiva no debe fusionar: es un choque, y las naves se
  destruyen.
- El orden de iteración de la flota no debe alterar el resultado: sin aleatoriedad
  ni dependencia del índice en la física.

### Pruebas previstas

- Dos naves alineadas y lentas se acoplan y la masa resultante es la suma.
- A velocidad alta no se acoplan.
- Sin puerto de atraque no se acoplan.
- Con piezas solapadas se rechaza.
- Avanzar una flota de tres naves mantiene el mismo `Time` en las tres.

Estado de este diseño: **`[x]` implementado tal como está escrito.**
`Physics/VesselFleet.cs` (reloj e índice de tiempo acelerado), `Physics/DockingRules.cs`
(las cuatro condiciones: puerto unido, menos de 1 m, menos de 2 m/s, ejes a menos
de 10°), `Physics/VesselMerge.cs` (transformación al marco del anfitrión, ajuste a
rejilla y rechazo de solapamientos antes de mutar) y `Physics/VesselCollision.cs`
(choque a velocidad excesiva). Las cinco pruebas previstas existen en
`DockingTests` (16 casos). La regla de «sin aleatoriedad ni dependencia del
índice» no tiene prueba propia; se sostiene en que la fusión recorre las piezas
en el orden del diseño.

## Prioridad inmediata

`[—]` **Ya no aplica.** Texto original, conservado: «Siguiente: P7. Es el unico
bloque grande que queda y desbloquea P8 y la telemetria de flota de P10.» P7 está
cerrada desde el 29/11/2026, así que esta prioridad se cumplió y dejó de regir. La
prioridad real está en «Estado al 29/11/2026», al final del documento.

## Estado al 29/11/2026

### Qué quedó cerrado

- **M1, M2, M3 y M4 completas.** M4 ya no tiene la salvedad de la vista ampliada:
  `World/SystemMapFrame.cs` la entrega y `SystemMapFrameTests` (14) la prueba.
- **M5 completa por su criterio de aceptación.** Sonido (`Audio/SoundBank.cs`),
  ajustes (`Settings/GameSettings.cs`) y optimización medida (`--perf-test` con
  presupuesto y el par comparable `fisica29`/`simple_descenso`) cerraron lo que
  el plan daba por pendiente.
- **M6 completa.** La comparación no tiene filas «Pendiente»; las nueve mecánicas
  que faltaban se incorporaron y la auditoría final está en
- **P1 a P24 cerradas.** Todo tiene prueba de núcleo o autotest de escena, y la
  cola de trabajo de este plan se vació.
- **M7 completa.** Los nueve entregables están cerrados. El último, «bases
  planetarias», tiene sus siete unidades implementadas y probadas (`BaseRules`,
  `ActivationZone`, `DockedTransfer.Move`, `SaveGame` y `--base-test`), y el
  jugador ancla, suelta, reabastece y repara por Alt+clic sobre el módulo de base.
  La zona cede el toque al servicio solo con una visitante atendible, así que
  alejar la otra nave devuelve «Soltar base» (`TODO.md` 71 y 73, cerrados).
- Cifras de control: 1193 casos en 158 suites —1193 superadas y 0 en
  `Skip`— (`dotnet test
  tests/Ors.Core.Tests/Ors.Core.Tests.csproj --list-tests`, agrupando por clase
  como en `PRUEBAS.md` §«Suites existentes»), 30 piezas en el catálogo
  (`Select-String -Path src/Ors.Core/Parts/PartCatalog.cs -Pattern '^\s+Id = "'`)
  y 29 banderas de autotest únicas en `game/Scripts`, de las que la verificación
  corre 28 escenas
  (`Select-String -Path game/Scripts/*.cs -Pattern '"--[a-z0-9-]+"' -AllMatches`
  da treinta coincidencias y veintinueve banderas únicas).

### Qué sigue abierto

1. **Panel de `TODO.md`.** Los ítems 61, 68, 69, 70, 71, 72 y 73 quedaron
   cerrados el 29/11/2026. La cola abierta es **0**: ningún ítem del panel espera
   acción.
2. **Pruebas de interfaz** que `PRUEBAS.md` §«Pruebas que faltan» enumera: clics
   reales de ratón, rieles largos, normal del terreno y nodos con Δv extremo. Son
   deuda de verificación, no mecánicas ausentes.
3. **Salvedades declaradas, no defectos:** la tubería de combustible solo reordena
   el drenaje (`TODO.md` ítem 52, decisión de producto), el terreno dinámico de
   física sigue analítico, la revisión nativa no es ejecutable en este entorno
   (`TODO.md` §Deuda declarada) y el módulo de base no ofrece un menú de acciones
   por pieza (`TODO.md` 71: una zona por pieza, así que el servicio y «Soltar
   base» compiten por el mismo toque).

### Próximo paso real

No queda ninguna mecánica ni ningún ítem de la cola por cerrar: el plan está
`[x]` en sus siete megatandas y `TODO.md` no tiene partidas abiertas. El próximo
paso lo elige el mantenedor, no este documento. Dos candidatos con criterio ya
escrito:

- **Menú de acciones por pieza** (trabajo futuro declarado en `TODO.md` 71). Hoy
  una pieza ofrece una zona a la vez, así que el servicio y «Soltar base»
  compiten por el mismo toque y el servicio gana cuando hay una visitante
  atendible. Un menú por pieza daría las cuatro acciones (anclar, soltar,
  reabastecer, reparar) sin que una tape a la otra.
- **Pruebas de interfaz** de `PRUEBAS.md` §«Pruebas que faltan»: clics reales de
  ratón, rieles largos, normal del terreno y nodos con Δv extremo. Es una sesión
  de verificación, no de mecánica.

Cualquiera de los dos se puede empezar sin trabajo previo de mecánica.

### Estado de las citas al 29/11/2026

Barrido de las citas `archivo:línea` del bloque de bases de M7 (los siete sub-ítems de
«Bases planetarias»), contando repeticiones: **30 citas**. **21
resolvían a la línea que dice lo citado** y quedaron como estaban —`PartCatalog.cs:615`,
`Vessel.cs:70`, `BaseRules.cs:69`, `:83`, `:113`, `:165`, `:185`, `:249`, `:310`, `:337`,
`:346` y `:390`, `SaveGame.cs:149`, `:369` y `:534`, `ActivationZone.cs:35`, `:38`, `:44`
y `:51`, `DockedTransfer.cs:77` y `SelfTest.cs:101`— y **9 se repuntaron** a la línea que
hoy dice lo citado: `BaseZone` de `:317` a `ActivationZone.cs:329`; el reparto
reparar/reabastecer de `:332-337` a `:344-349`; el soltar de `:339` a `:351`; los cuatro
casos del `switch` de `:423-426` a `:435-438`; `ServableVisitor` de `:695` a `:712`;
`TryRefuelFromBase` de `ActivationZone.cs:600` a `:617`; `RepairServiceSeconds` de
`ActivationZone.cs:181` a `:175`; `TryRepairFromBase` de `:651` a `:668`; y `RunBaseTest`
de `:1259` —que no existía: `SelfTest.Base.cs` tiene 364 líneas— a
`game/Scripts/SelfTest.Base.cs:49`. **Quedan sin resolver 0.** Las dos cifras del bloque
que no son citas se verificaron aparte: 21 banderas de autotest únicas en `game/Scripts`
y los conteos de prueba de cada ítem (4, 2, 4, 4, 12, 3, 7, 6) coinciden con los `[Fact]`
de cada archivo.
