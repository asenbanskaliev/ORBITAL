# Auditoría de cableado de la capa de juego, segunda pasada (ítem 218)

Fecha: 29/11/2026. Alcance: `game/Scripts/*.cs` completo (23 archivos). Reauditoría
pedida tras la entrada del RCS traslacional (`TranslationAxis`), de
`ReleaseManualControl` y de la prueba de flota. Unidad auditada y criterio de
llamador válido: los mismos de la primera pasada (`AUDITORIA-CABLEADO-JUEGO.md`).
Se descartan comentarios, `///` y cadenas; `Hud` es clase parcial, así que una
llamada entre `Hud.cs`, `Hud.Marks.cs` y `Hud.Telemetry.cs` cuenta como externa.

## Resumen

| Métrica | Primera pasada | Esta pasada | Delta |
| --- | --- | --- | --- |
| Miembros `public`/`internal` auditados | 117 | **109** | −10 borrados/degradados, +2 nuevos |
| Puntos de entrada de Godot | 16 | **16** | 0 |
| Huérfanos reales (cero llamadores) | 2 | **0** | −2 |
| Sólo se llaman desde su propio archivo | 9 | **6** | −3 |
| Se llaman desde otro archivo, sólo desde un `SelfTest` | 13 | **13** | 0 |
| Miembros nuevos sin llamador | — | **0** | — |

## Tabla completa

### `Main.cs` (5)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `_Ready` | Main.cs:111 | motor (Main.tscn → `script = ExtResource`) | Godot |
| `_Process` | Main.cs:304 | motor | Godot |
| `_UnhandledInput` | Main.cs:456 | motor | Godot |
| `ReleaseManualControl` | Main.cs:1235 | Main.cs:991 (`ToggleEva`), Main.cs:1251, Main.cs:1260, Main.cs:1282 | Cableado |
| `CycleFleetToNext` | Main.cs:1270 | Main.cs:1296 (`CycleFleet`); SelfTest.Fleet.cs:63, SelfTest.Fleet.cs:111-113 | Cableado |

### `Menu.cs` (1)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `_Ready` | Menu.cs:19 | motor (Menu.tscn → `script = ExtResource`) | Godot |

### `Editor.cs` (4)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `_Ready` | Editor.cs:69 | motor (Editor.tscn → `script = ExtResource`) | Godot |
| `_UnhandledInput` | Editor.cs:1051 | motor; Editor.cs:543 (`PressKey`, mismo archivo) | Godot |
| `_Draw` | Editor.cs:1273 | motor | Godot |
| `_Process` | Editor.cs:1424 | motor | Godot |

### `Hud.cs` (20)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `Sim` | Hud.cs:19 | Main.cs:162, Main.cs:1299, Main.cs:1590, Main.cs:1854; Hud.Telemetry.cs:51 | Cableado |
| `Vessel` | Hud.cs:20 | Main.cs:162, Main.cs:672, Main.cs:1300, Main.cs:1351, Main.cs:1393, Main.cs:1591, Main.cs:1855; Hud.Telemetry.cs:42 | Cableado |
| `Guidance` | Hud.cs:28 | Main.cs:770, Main.cs:792, Main.cs:876, Main.cs:926, Main.cs:1605, Main.cs:1869; Hud.Telemetry.cs:41; SelfTest.Hud.cs:1189 | Cableado |
| `Node` | Hud.cs:31 | Main.cs:1440; Hud.Telemetry.cs:83 | Cableado |
| `Target` | Hud.cs:34 | Main.cs:1552; Hud.Telemetry.cs:96, Hud.Telemetry.cs:102; SelfTest.Hud.cs:1281 | Cableado |
| `Transfer` | Hud.cs:37 | Main.cs:1553; Hud.Telemetry.cs:96; SelfTest.Hud.cs:1282 | Cableado |
| `Burn` | Hud.cs:40 | Main.cs:847, Main.cs:879, Main.cs:889, Main.cs:927, Main.cs:1606, Main.cs:1646, Main.cs:1870; Hud.Telemetry.cs:109 | Cableado |
| `Telemetry` | Hud.cs:43 | Main.cs:162 (única escritura); lectura en Hud.Telemetry.cs:123-128 | Cableado |
| `TransferPilot` | Hud.cs:46 | Main.cs:930, Main.cs:1410, Main.cs:1607, Main.cs:1871; Hud.Telemetry.cs:117 | Cableado |
| `TutorialText` | Hud.cs:52 | Main.cs:1186 | Cableado |
| `CrewText` | Hud.cs:55 | Main.cs:1123 | Cableado |
| `ChallengeText` | Hud.cs:58 | Main.cs:1152, Main.cs:1156, Main.cs:1161 | Cableado |
| `CareerText` | Hud.cs:65 | Main.cs:440; SelfTest.Hud.cs:346, SelfTest.Hud.cs:348 | Cableado |
| `Fleet` | Hud.cs:73 | Main.cs:162; Hud.Marks.cs:178, Hud.Marks.cs:185; SelfTest.Hud.cs:1078, SelfTest.Hud.cs:1084, SelfTest.Hud.cs:1105, SelfTest.Hud.cs:1614 | Cableado |
| `_Ready` | Hud.cs:87 | motor (`AddChild` en Main.cs:163) | Godot |
| `ShowMessage` | Hud.cs:98 | Main.cs ×60 (Main.cs:210, Main.cs:515, Main.cs:1399, Main.cs:1890); SelfTest.Hud.cs:1164 | Cableado |
| `MeasureControls` | Hud.cs:145 | SelfTest.Hud.cs:262, SelfTest.Hud.cs:270 | Solo SelfTest |
| `MeasureTelemetry` | Hud.cs:164 | SelfTest.Hud.cs:1487 | Solo SelfTest |
| `MessageText` | Hud.cs:180 | SelfTest.Hud.cs:1165 | Solo SelfTest |
| `_Process` | Hud.cs:237 | motor | Godot |

### `Hud.Marks.cs` (7)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `AutopilotMark` | Hud.Marks.cs:22 | Hud.Telemetry.cs:41; SelfTest.Hud.cs:308-310 | Cableado |
| `AnchorMark` | Hud.Marks.cs:33 | Hud.Telemetry.cs:42 | Cableado |
| `DamageMark` | Hud.Marks.cs:63 | Hud.Telemetry.cs:43 | Cableado |
| `DockedNotice` | Hud.Marks.cs:164 | Main.cs:1399; SelfTest.Hud.cs:1164, SelfTest.Hud.cs:1171 | Cableado |
| `DockingText` | Hud.Marks.cs:176 | Hud.Telemetry.cs:45 | Cableado |
| `BurnPhaseText` | Hud.Marks.cs:304 | Hud.Telemetry.cs:109; SelfTest.Hud.cs:1301 | Cableado |
| `TransferPhaseText` | Hud.Marks.cs:319 | Hud.Telemetry.cs:118; SelfTest.Hud.cs:1302 | Cableado |

### `Hud.Telemetry.cs` (1)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `FundsLine` | Hud.Telemetry.cs:171 | Main.cs:440; SelfTest.Hud.cs:346; SelfTest.World.cs:927 | Cableado |

### `WorldRenderer.cs` (21)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `Sim` | WorldRenderer.cs:22 | Main.cs:153, Main.cs:1298, Main.cs:1589, Main.cs:1853 | Cableado |
| `Node` | WorldRenderer.cs:25 | Main.cs:1439 | Cableado |
| `Prediction` | WorldRenderer.cs:28 | Main.cs:1518 | Cableado |
| `Fleet` | WorldRenderer.cs:31 | Main.cs:160, Main.cs:1324, Main.cs:1392, Main.cs:1583, Main.cs:1847 | Cableado |
| `Target` | WorldRenderer.cs:34 | Main.cs:1550 | Cableado |
| `Transfer` | WorldRenderer.cs:37 | Main.cs:1551 | Cableado |
| `Zoom` | WorldRenderer.cs:40 | Main.cs:643, Main.cs:647 | Cableado |
| `MapMode` | WorldRenderer.cs:43 | Main.cs:550, Main.cs:557, Main.cs:687, Main.cs:1446, Main.cs:1486, Main.cs:1502 | Cableado |
| `SystemView` | WorldRenderer.cs:46 | Main.cs:549, Main.cs:554, Main.cs:560, Main.cs:687, Main.cs:1445, Main.cs:1485, Main.cs:1502 | Cableado |
| `_Draw` | WorldRenderer.cs:70 | motor (`QueueRedraw` en Main.cs:453) | Godot |
| `SurfaceLayer` | WorldRenderer.cs:245 | WorldRenderer.cs:224; SelfTest.World.cs:40, SelfTest.World.cs:103 | Solo SelfTest |
| `SurfaceOrder` | WorldRenderer.cs:266 | WorldRenderer.cs:224; SelfTest.World.cs:38 | Solo SelfTest |
| `WaterRadius` | WorldRenderer.cs:272 | WorldRenderer.cs:340; SelfTest.World.cs:45 | Solo SelfTest |
| `ClosureRadius` | WorldRenderer.cs:279 | WorldRenderer.cs:199; SelfTest.World.cs:56 | Solo SelfTest |
| `SurfaceProfile` (tipo) | WorldRenderer.cs:286 | WorldRenderer.cs:188; SelfTest.World.cs:54 | Solo SelfTest |
| `SurfaceProfile(...)` (ctor `internal`) | WorldRenderer.cs:288 | WorldRenderer.cs:340 | Solo propio archivo |
| `SurfaceProfile.Angles` | WorldRenderer.cs:296 | WorldRenderer.cs:194; SelfTest.World.cs:59, SelfTest.World.cs:62 | Solo SelfTest |
| `SurfaceProfile.GroundRadius` | WorldRenderer.cs:299 | WorldRenderer.cs:194; SelfTest.World.cs:59, SelfTest.World.cs:75 | Solo SelfTest |
| `SurfaceProfile.WaterRadius` | WorldRenderer.cs:302 | WorldRenderer.cs:206; SelfTest.World.cs:67, SelfTest.World.cs:91 | Solo SelfTest |
| `SampleSurface` | WorldRenderer.cs:319 | WorldRenderer.cs:188; SelfTest.World.cs:54 | Solo SelfTest |
| `TryToWorld` | WorldRenderer.cs:887 | Main.cs:693 | Cableado |

### `PauseMenu.cs` (8)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `ResumeRequested` | PauseMenu.cs:16 | Main.cs:170 (`+= ResumeGame`); PauseMenu.cs:63 (botón) | Cableado |
| `SaveRequested` | PauseMenu.cs:18 | Main.cs:171 (`+= SaveGame`); PauseMenu.cs:64 | Cableado |
| `LoadRequested` | PauseMenu.cs:20 | Main.cs:172 (`+= LoadGame`); PauseMenu.cs:65 | Cableado |
| `EditorRequested` | PauseMenu.cs:22 | Main.cs:173; PauseMenu.cs:66 | Cableado |
| `MenuRequested` | PauseMenu.cs:24 | Main.cs:174; PauseMenu.cs:67 | Cableado |
| `_Ready` | PauseMenu.cs:29 | motor (`AddChild` en Main.cs:169) | Godot |
| `Open` | PauseMenu.cs:80 | Main.cs:749 | Cableado |
| `Close` | PauseMenu.cs:86 | Main.cs:755 | Cableado |

### `AudioSystem.cs` (6)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `_Ready` | AudioSystem.cs:32 | motor (`AddChild` en Main.cs:166) | Godot |
| `Tick` | AudioSystem.cs:57 | Main.cs:443 | Cableado |
| `PlayStage` | AudioSystem.cs:88 | Main.cs:504, Main.cs:671 | Cableado |
| `PlayLanding` | AudioSystem.cs:91 | Main.cs:1203 | Cableado |
| `PlayCrash` | AudioSystem.cs:94 | Main.cs:1199 | Cableado |
| `ToggleMute` | AudioSystem.cs:97 | Main.cs:515 | Cableado |

### `GameFlow.cs` (13)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `PendingVessel` | GameFlow.cs:16 | Menu.cs:157, Editor.cs:1217 (escritura); GameFlow.cs:73 (lectura) | Cableado |
| `StartFromSave` | GameFlow.cs:19 | Menu.cs:158, Menu.cs:189 (escritura); GameFlow.cs:81 (lectura) | Cableado |
| `SavePath` | GameFlow.cs:22 | Main.cs:130, Main.cs:1795, Main.cs:1799, Main.cs:1818, Main.cs:1826; Menu.cs:181 | Cableado |
| `DesignPath` | GameFlow.cs:25 | Editor.cs:58 | Cableado |
| `SystemPath` | GameFlow.cs:28 | Main.cs:222, Main.cs:229 | Cableado |
| `CareerPath` | GameFlow.cs:34 | Editor.cs:52, Editor.cs:529; Main.cs:256, Main.cs:1779 | Cableado |
| `UpgradePath` | GameFlow.cs:41 | Editor.cs:53, Editor.cs:530; Main.cs:264, Main.cs:266 | Cableado |
| `ChallengePath` | GameFlow.cs:48 | Editor.cs:54, Editor.cs:531; Main.cs:1670, Main.cs:1722 | Cableado |
| `Settings` | GameFlow.cs:53 | Main.cs:224, Main.cs:241; Editor.cs:1147; DifficultySelector.cs:131; SettingsPanel.cs:28 | Cableado |
| `SaveSettings` | GameFlow.cs:56 | DifficultySelector.cs:145; SettingsPanel.cs:140, SettingsPanel.cs:146 | Cableado |
| `ApplyAudio` | GameFlow.cs:64 | Main.cs:244; GameFlow.cs:60 (interno de `SaveSettings`) | Cableado |
| `TakeVessel` | GameFlow.cs:71 | Main.cs:121 | Cableado |
| `TakeStartFromSave` | GameFlow.cs:79 | Main.cs:122 | Cableado |

### `PartColors.cs` (1)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `For` | PartColors.cs:12 | WorldRenderer.cs:490; Editor.cs:1363, Editor.cs:1376 | Cableado |

### `FlightIncome.cs` (4)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `TakeoffAltitude` | FlightIncome.cs:30 | FlightIncome.cs:74; SelfTest.World.cs:914 | Solo SelfTest |
| `FlightIncome(...)` (ctor) | FlightIncome.cs:38 | Main.cs:1741, Main.cs:1747, Main.cs:1754; SelfTest.World.cs:736 | Cableado |
| `Career` | FlightIncome.cs:45 | Main.cs:440, Main.cs:1219, Main.cs:1779 | Cableado |
| `Observe` | FlightIncome.cs:57 | Main.cs:1212; SelfTest.World.cs:759 | Cableado |

### `DemoRocket.cs` (1)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `Build` | DemoRocket.cs:19 | Main.cs:139; SelfTest.Fleet.cs:141; SelfTest.Flight.cs:20; SelfTest.World.cs:152 | Cableado |

### `ExampleVessels.cs` (9, fuera de `game/` desde el ítem 272) y `ExampleShips.cs` (1)

El ítem 272 (29/11/2026) movió al núcleo el record `ExampleShip` y los dos
constructores; `game/Scripts/ExampleShips.cs` sólo conserva el listado. Los tres
miembros del record y los dos constructores salieron de la superficie auditada de
`game/`; las cuatro constantes son superficie nueva del núcleo.

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `All` | ExampleShips.cs:19 | Menu.cs:98, Menu.cs:122, Menu.cs:136; SelfTest.World.cs:630, SelfTest.World.cs:645 | Cableado |
| `ExampleShip.Id` | ExampleVessels.cs:10 | Menu.cs:140, Menu.cs:143 | Cableado |
| `ExampleShip.DisplayName` | ExampleVessels.cs:10 | Menu.cs:100; SelfTest.World.cs:632 | Cableado |
| `ExampleShip.Build` | ExampleVessels.cs:10 | Menu.cs:138, Menu.cs:157; SelfTest.World.cs:632, SelfTest.World.cs:646 | Cableado |
| `ExampleVessels.ServiceId` | ExampleVessels.cs:37 | ExampleShips.cs:21 | Cableado |
| `ExampleVessels.ServiceName` | ExampleVessels.cs:40 | ExampleShips.cs:21 | Cableado |
| `ExampleVessels.HeavyLiftId` | ExampleVessels.cs:43 | ExampleShips.cs:22 | Cableado |
| `ExampleVessels.HeavyLiftName` | ExampleVessels.cs:46 | ExampleShips.cs:22 | Cableado |
| `ExampleVessels.BuildServiceShip` | ExampleVessels.cs:62 | ExampleShips.cs:21; LineasDelHudEnNavesDeFabricaTests.cs:171 | Cableado |
| `ExampleVessels.BuildHeavyLift` | ExampleVessels.cs:114 | ExampleShips.cs:22; LineasDelHudEnNavesDeFabricaTests.cs:189 | Cableado |

### `UpgradeShop.cs` (8)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `IsOpen` | UpgradeShop.cs:27 | Editor.cs:404, Editor.cs:465, Editor.cs:1067, Editor.cs:1123 | Cableado |
| `Notice` | UpgradeShop.cs:30 | Editor.cs:489 | Cableado |
| `Purchased` | UpgradeShop.cs:33 | Editor.cs:933 (`+= OnUpgradePurchased`); UpgradeShop.cs:171 | Cableado |
| `_Ready` | UpgradeShop.cs:35 | motor (`AddChild` en Editor.cs:931) | Godot |
| `Initialize` | UpgradeShop.cs:109 | Editor.cs:102, Editor.cs:932 | Cableado |
| `Close` | UpgradeShop.cs:127 | Editor.cs:1071 | Cableado |
| `Toggle` | UpgradeShop.cs:134 | Editor.cs:1059 | Cableado |
| `Buy` | UpgradeShop.cs:152 | Editor.cs:429, Editor.cs:488; UpgradeShop.cs:238 (botón) | Cableado |

### `SelfTest.cs` (3)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `TryRun` | SelfTest.cs:27 | Main.cs:113; Menu.cs:21 | Cableado |
| `HasFlag` | SelfTest.cs:148 | Menu.cs:118; SelfTest.cs:29-119 | Cableado |
| `Quit` | SelfTest.cs:153 | Menu.cs:150; SelfTest.cs:31-121 | Cableado |

### `SettingsPanel.cs` (1) y `DifficultySelector.cs` (1)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `_Ready` | SettingsPanel.cs:26 | motor (`AddChild` en Menu.cs:196) | Godot |
| `_Ready` | DifficultySelector.cs:36 | motor (`AddChild` en Menu.cs:202) | Godot |

## Huérfanos nuevos: ninguno

**Cero** miembros `public`/`internal` sin llamador. Los dos de la primera pasada
(`AudioSystem.IsMuted`, `WorldRenderer.ToWorld`) fueron borrados y no aparecen:

- `AudioSystem.cs` termina en `ToggleMute` (`AudioSystem.cs:97`); `Select-String -Pattern IsMuted` no devuelve nada en `game/Scripts/`.
- `WorldRenderer.cs` declara únicamente `TryToWorld` (`WorldRenderer.cs:887`); no queda ninguna variante "amable" ni `<see cref>` a ella.

Tampoco quedaron huérfanos los tres miembros que la refactorización puso en `Main`:

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `ReleaseManualControl` (`internal`) | Main.cs:1235 | Main.cs:991, Main.cs:1251, Main.cs:1260, Main.cs:1282 | Cableado |
| `ReleaseFleetControl` (`private`) | Main.cs:1249 | Main.cs:1575 (`RevertToLaunch`), Main.cs:1838 (`LoadGame`) | Cableado |
| `CycleFleetToNext` (`internal`) | Main.cs:1270 | Main.cs:1296 (`CycleFleet`, tecla C en Main.cs:599); SelfTest.Fleet.cs:63, SelfTest.Fleet.cs:111-113 | Cableado |
| `CycleFleet` (`private`) | Main.cs:1288 | Main.cs:599 (tecla `Key.C`) | Cableado |

## Se llaman desde otro archivo, pero sólo desde un `SelfTest` (13)

| miembro | archivo:línea | llamador de prueba | también usado en su archivo |
| --- | --- | --- | --- |
| `Hud.MeasureControls` | Hud.cs:145 | SelfTest.Hud.cs:262 | no |
| `Hud.MeasureTelemetry` | Hud.cs:164 | SelfTest.Hud.cs:1487 | no |
| `Hud.MessageText` | Hud.cs:180 | SelfTest.Hud.cs:1165 | no |
| `WorldRenderer.SurfaceLayer` | WorldRenderer.cs:245 | SelfTest.World.cs:40 | sí (WorldRenderer.cs:224) |
| `WorldRenderer.SurfaceOrder` | WorldRenderer.cs:266 | SelfTest.World.cs:38 | sí (WorldRenderer.cs:224) |
| `WorldRenderer.WaterRadius` | WorldRenderer.cs:272 | SelfTest.World.cs:45 | sí (WorldRenderer.cs:340) |
| `WorldRenderer.ClosureRadius` | WorldRenderer.cs:279 | SelfTest.World.cs:56 | sí (WorldRenderer.cs:199) |
| `WorldRenderer.SurfaceProfile` | WorldRenderer.cs:286 | SelfTest.World.cs:54 | sí (WorldRenderer.cs:188) |
| `WorldRenderer.SurfaceProfile.Angles` | WorldRenderer.cs:296 | SelfTest.World.cs:59 | sí (WorldRenderer.cs:194) |
| `WorldRenderer.SurfaceProfile.GroundRadius` | WorldRenderer.cs:299 | SelfTest.World.cs:59 | sí (WorldRenderer.cs:194) |
| `WorldRenderer.SurfaceProfile.WaterRadius` | WorldRenderer.cs:302 | SelfTest.World.cs:67 | sí (WorldRenderer.cs:206) |
| `WorldRenderer.SampleSurface` | WorldRenderer.cs:319 | SelfTest.World.cs:54 | sí (WorldRenderer.cs:188) |
| `FlightIncome.TakeoffAltitude` | FlightIncome.cs:30 | SelfTest.World.cs:914 | sí (FlightIncome.cs:74) |

## Sólo se llaman desde su propio archivo (6)

| miembro | archivo:línea | único llamador | nota |
| --- | --- | --- | --- |
| `WorldRenderer.SurfaceProfile(...)` | WorldRenderer.cs:288 | WorldRenderer.cs:340 | ctor `internal` de clase anidada |
| `GameFlow.ApplyAudio` | GameFlow.cs:64 | GameFlow.cs:60 | además lo llama Main.cs:244; nunca huérfano |
| `Editor._UnhandledInput` | Editor.cs:1051 | Editor.cs:543 | override de motor, además |
| `Main.ReleaseFleetControl` | Main.cs:1249 | Main.cs:1575, Main.cs:1838 | `private`, mismo archivo por diseño |
| `Main.CycleFleet` | Main.cs:1288 | Main.cs:599 | `private`, despachado por tecla |
| `FlightIncome.TakeoffAltitude` | FlightIncome.cs:30 | FlightIncome.cs:74 | además lo lee `SelfTest.World.cs:914` |

Los cuatro miembros de `Hud.Marks.cs` que en la primera pasada estaban en esta
lista ya **no son superficie auditada**: bajaron a `private`
(`DamageWarnThreshold` Hud.Marks.cs:48, `DockingNoticeRange` Hud.Marks.cs:113,
`DockingLine` Hud.Marks.cs:127, `DescentState` Hud.Marks.cs:277).

## Puntos de entrada de Godot (16, no son huérfanos)

`Main.cs:111`, `Main.cs:304`, `Main.cs:456`, `Menu.cs:19`, `Editor.cs:69`,
`Editor.cs:1051`, `Editor.cs:1273`, `Editor.cs:1424`, `Hud.cs:87`, `Hud.cs:237`,
`WorldRenderer.cs:70`, `PauseMenu.cs:29`, `AudioSystem.cs:32`, `UpgradeShop.cs:35`,
`SettingsPanel.cs:26`, `DifficultySelector.cs:36`.

Las tres escenas se leyeron completas y **ninguna conecta señales**: no hay bloque
`[connection]`, ni `Callable`, ni nombre de método. Su único contenido de cableado es
`script = ExtResource(...)`:

`text
Main.tscn:   [ext_resource type="Script" path="res://Scripts/Main.cs" id="1_main"]
Menu.tscn:   [ext_resource type="Script" path="res://Scripts/Menu.cs" id="1_menu"]
Editor.tscn: [ext_resource type="Script" path="res://Scripts/Editor.cs" id="1_editor"]
`

`Editor._UnhandledInput` además se invoca a sí mismo desde `PressKey`
(Editor.cs:543). Ningún otro punto de entrada tiene llamador de código.

## Delta contra la primera pasada

### Miembros que aparecieron (2, ambos cableados)

| miembro nuevo | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `Main.ReleaseManualControl` | Main.cs:1235 | Main.cs:991, 1251, 1260, 1282 | Cableado |
| `Main.CycleFleetToNext` | Main.cs:1270 | Main.cs:1296; SelfTest.Fleet.cs:63, 111, 112, 113 | Cableado |

### Miembros que salieron de la superficie auditada (10)

| miembro | primera pasada | estado actual | cómo se comprueba |
| --- | --- | --- | --- |
| `AudioSystem.IsMuted` | AudioSystem.cs:104 | **borrado** | `Select-String -Pattern IsMuted` en `game/Scripts/` → sin resultados |
| `WorldRenderer.ToWorld` | WorldRenderer.cs:885 | **borrado** | única declaración `ToWorld` es `TryToWorld` (WorldRenderer.cs:887) |
| `Hud.DamageWarnThreshold` | Hud.Marks.cs:48 | `private` | `Hud.Marks.cs:48: private const double DamageWarnThreshold = 0.9;` |
| `Hud.DockingNoticeRange` | Hud.Marks.cs:113 | `private` | `Hud.Marks.cs:113: private const double DockingNoticeRange = 50.0;` |
| `Hud.DockingLine` | Hud.Marks.cs:127 | `private` | `Hud.Marks.cs:127: private static string DockingLine(DockingCheck check)` |
| `Hud.DescentState` | Hud.Marks.cs:277 | `private` | `Hud.Marks.cs:277: private static string DescentState(double descent, double terminal)` |
| `GameFlow.SettingsPath` | GameFlow.cs:31 | `private` | `GameFlow.cs:31: private static string SettingsPath =>...` |
| `ExampleShips.BuildServiceShip` | `ExampleShips.cs`, primera pasada (hoy el archivo tiene 24 líneas) | **movido al núcleo y hecho `public static`** | `ExampleVessels.cs:62: public static Vessel BuildServiceShip`; lo llaman `ExampleShips.cs:21` y `LineasDelHudEnNavesDeFabricaTests.cs:171` |
| `ExampleShips.BuildHeavyLift` | `ExampleShips.cs`, primera pasada (hoy el archivo tiene 24 líneas) | **movido al núcleo y hecho `public static`** | `ExampleVessels.cs:114: public static Vessel BuildHeavyLift`; lo llaman `ExampleShips.cs:22` y `LineasDelHudEnNavesDeFabricaTests.cs:189` |
| `UpgradeShop.Open` | UpgradeShop.cs:118 | `private` | `UpgradeShop.cs:118: private void Open` |

Saldo: **117 − 10 + 2 = 109** miembros auditados. Con el ítem 272 aplicado, los
tres miembros de `ExampleShip` también salieron de `game/Scripts/` (sección
`ExampleVessels.cs`): la superficie de esta pasada queda en **106**.

### Reclasificaciones sin cambio de superficie

- `WorldRenderer.SurfaceOrder` ya no figura como "cableado": sigue `internal` y sólo
  lo usan `WorldRenderer.cs:224` y `SelfTest.World.cs:38`.
- `Hud.MeasureTelemetry` pasó de 1 a 45 llamadas de prueba (SelfTest.Hud.cs:327-1622);
  la prueba creció, el veredicto no cambia.

### Fuera de la superficie auditada (nuevo desde la primera pasada)

| símbolo | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `SelfTest.RunFleetTest` (`private`) | SelfTest.Fleet.cs:22 | SelfTest.cs:109 (bandera `--fleet-test`, SelfTest.cs:107) | Cableado |
| `SelfTest.FleetSim` (`private`) | SelfTest.Fleet.cs:135 | SelfTest.Fleet.cs:34, 35, 36, 40 | Cableado |
| `Main._translate` (campo) | Main.cs:74 | Main.cs:347, Main.cs:350, Main.cs:355, Main.cs:425, Main.cs:1603 | Cableado |

## Código que quedó muerto o inconsistente por la refactorización

No apareció código muerto nuevo: no hay ningún método sin llamador. Lo que sí
quedó es un **hueco de cableado** en el contrato de `ReleaseManualControl`
(«ninguno tiene otro escritor manual», Main.cs:1226-1227), porque `Main` vuelve a
escribir los cuatro ejes cada fotograma:

1. **La salida EVA neutraliza sólo dos de los cuatro ejes.** En `_Process`,
   `_turn` se reinicia dentro de la rama que corre sólo sin EVA (Main.cs:332) y
   `_translate` también (Main.cs:347); `_drive` sí se recalcula siempre
   (Main.cs:361). Con un tripulante afuera, Main.cs:423-425 reaplica los valores
   viejos de `TurnAxis` y `TranslationAxis` sobre la nave que `ToggleEva` acaba de
   soltar en Main.cs:991. `Throttle` escapa porque además se pone a cero a mano
   (`_throttle = 0.0`, Main.cs:992).
2. **`LoadGame` limpia un eje y `RevertToLaunch` limpia cuatro.** `RevertToLaunch`
   reinicia `_throttle`, `_turn`, `_drive` y `_translate` (Main.cs:1600-1603);
   `LoadGame` sólo reinicia `_throttle` (Main.cs:1876). `ReleaseFleetControl`
   apaga las naves viejas (Main.cs:1838), pero la nave recién cargada recibe en el
   fotograma siguiente `_turn`, `_drive` y `_translate` sin limpiar.

La prueba nueva `SelfTest.Fleet.cs` cubre el relevo (`CycleFleetToNext`, donde la
nave abandonada deja de ser `_sim` y nadie reescribe sus ejes), no la salida EVA ni
la carga de partida, que son los dos caminos donde el reescritor sigue activo.

## Observaciones para el padre

1. Los huérfanos de la primera pasada se resolvieron como se propuso: dos borrados,
   ocho degradados a `private`. La superficie auditada bajó de 117 a 109 sin agregar
   ningún miembro sin llamador.
2. `Hud.DescentState` sigue `private` y sin prueba; era la única excepción al patrón
   `internal` de `Hud.Marks.cs` y ahora la asimetría ya no existe.
3. Los dos huecos de la sección anterior son de cableado, no de visibilidad: la
   corrección es reiniciar `_turn` y `_translate` en la rama EVA y en `LoadGame`,
   no tocar firmas.
4. No se editó código, ni pruebas, ni escenas. No se ejecutó Godot. No se borró nada.

## Key Learnings

- La refactorización no dejó miembros sin llamador: los tres métodos de mando de la
  flota se usan desde el juego, y `CycleFleetToNext` además desde la prueba nueva.
- `ReleaseManualControl` limpia el simulador, pero `Main` reescribe los ejes cada
  fotograma: cualquier camino que no reinicie los campos del jugador deshace la
  limpieza un fotograma después.
- Las escenas siguen sin conectar señales; todo el cableado observable de Godot son
  los 16 overrides de motor y los `AddChild` de `Main`/`Menu`/`Editor`.
