# Auditoría de cableado de la capa de juego (ítem 193)

Fecha: 29/11/2026. Alcance: `game/Scripts/*.cs` completo (22 archivos, 11.766 líneas).

## Cómo se contó

- **Unidad auditada**: cada miembro declarado `public` o `internal` en `game/Scripts/`.
  Los `private` quedan fuera del alcance, salvo cuando el privado es lo único que llama a
  un miembro público por dentro de su archivo.
- **Llamador válido**: una referencia de código con `archivo:línea`. Se descartan las
  menciones en comentarios (`///`, `//`) y en cadenas. Ejemplo descartado:
  `Menu.cs:125` menciona `ExampleShips` en un comentario; `Hud.Marks.cs:53` menciona
  `DamageWarnThreshold` dentro de un `<see cref=...>`.
- **"Su propio archivo"** es el archivo donde se declara el miembro. `Hud` es una clase
  parcial repartida en `Hud.cs`, `Hud.Marks.cs` y `Hud.Telemetry.cs`: una llamada de
  `Hud.Telemetry.cs` a un miembro declarado en `Hud.Marks.cs` **cuenta** como llamador
  externo, porque es otro archivo.
- **Escenas**: `game/Scenes/Menu.tscn`, `Main.tscn` y `Editor.tscn` se leyeron completas.
  Las tres sólo adjuntan el script (`script = ExtResource(...)`); no tienen bloque
  `[connection]`, ni `Callable`, ni señales conectadas por nombre. Por eso ningún miembro
  público es invocado hoy desde un `.tscn`.
- **Consumidores fuera de `game/`**: sólo `game/Ors.Game.csproj` compila estos archivos.
  `tests/Ors.Core.Tests` referencia únicamente `src/Ors.Core`. No hay tercer consumidor.
- **Clases**: `SettingsPanel` y `DifficultySelector` sólo tienen `_Ready` como miembro
  público; se instancian desde `Menu.cs:195` y `Menu.cs:201`. No aportan miembros extra.

## Resumen

| Métrica | Valor |
| --- | --- |
| Miembros `public`/`internal` revisados | **117** |
| Puntos de entrada de Godot (`_Ready`, `_Process`, `_Draw`, `_UnhandledInput`) | **16** |
| Huérfanos reales (cero llamadores, no Godot) | **2** |
| Sólo se llaman desde su propio archivo | **9** |
| Se llaman desde otro archivo, pero sólo desde un `SelfTest` | **13** |
| Cableados a código de juego (`Main`, `Menu`, `Editor`) | el resto |

Estas cifras son la foto del ítem 193 (29/11/2026). Con el ítem 272 aplicado, los
cinco miembros de ejemplo que no son `All` viven en `src/Ors.Core/Parts/ExampleVessels.cs`:
la superficie de `game/Scripts/` queda en **112** miembros y la lista de «sólo propio
archivo» en **7**.

## Tabla completa

### `Main.cs` (3)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `_Ready` | Main.cs:110 | motor (Main.tscn → `script`) | Godot |
| `_Process` | Main.cs:303 | motor | Godot |
| `_UnhandledInput` | Main.cs:431 | motor | Godot |

### `Menu.cs` (1)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `_Ready` | Menu.cs:19 | motor (Menu.tscn → `script`) | Godot |

### `Editor.cs` (4)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `_Ready` | Editor.cs:69 | motor (Editor.tscn → `script`) | Godot |
| `_UnhandledInput` | Editor.cs:1051 | motor; Editor.cs:543 (`PressKey`, mismo archivo) | Godot |
| `_Draw` | Editor.cs:1273 | motor | Godot |
| `_Process` | Editor.cs:1424 | motor | Godot |

### `Hud.cs` (20)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `Sim` | Hud.cs:19 | Main.cs:161, Main.cs:1208, Main.cs:1494, Main.cs:1753 | Cableado |
| `Vessel` | Hud.cs:20 | Main.cs:161, Main.cs:1209, Main.cs:1495; Hud.Marks.cs:66 | Cableado |
| `Guidance` | Hud.cs:28 | Main.cs:745, Main.cs:767, Main.cs:851; SelfTest.Hud.cs:1188 | Cableado |
| `Node` | Hud.cs:31 | Main.cs:1349 | Cableado |
| `Target` | Hud.cs:34 | Main.cs:1461 | Cableado |
| `Transfer` | Hud.cs:37 | Main.cs:1462 | Cableado |
| `Burn` | Hud.cs:40 | Main.cs:854, Main.cs:822, Main.cs:864, Main.cs:902, Main.cs:1509 | Cableado |
| `Telemetry` | Hud.cs:43 | Main.cs:161 (única escritura); lectura en Hud.Telemetry.cs:123 | Cableado |
| `TransferPilot` | Hud.cs:46 | Main.cs:905, Main.cs:1319, Main.cs:1510, Main.cs:1770; SelfTest.Hud.cs:1282 | Cableado |
| `TutorialText` | Hud.cs:52 | Main.cs:1156 | Cableado |
| `CrewText` | Hud.cs:55 | Main.cs:1093 | Cableado |
| `ChallengeText` | Hud.cs:58 | Main.cs:1122, Main.cs:1126, Main.cs:1131 | Cableado |
| `CareerText` | Hud.cs:65 | Main.cs:415; SelfTest.Hud.cs:345, SelfTest.Hud.cs:347 | Cableado |
| `Fleet` | Hud.cs:73 | Main.cs:161 (única escritura); lectura en Hud.Marks.cs:178, Hud.Marks.cs:185 | Cableado |
| `_Ready` | Hud.cs:87 | motor (`AddChild` en Main.cs:162) | Godot |
| `ShowMessage` | Hud.cs:98 | Main.cs:209, Main.cs:490, Main.cs:535; SelfTest.Hud.cs:1163 | Cableado |
| `MeasureControls` | Hud.cs:145 | SelfTest.Hud.cs:261, SelfTest.Hud.cs:269 | Solo SelfTest |
| `MeasureTelemetry` | Hud.cs:164 | SelfTest.Hud.cs:1486 | Solo SelfTest |
| `MessageText` | Hud.cs:180 | SelfTest.Hud.cs:1164 | Solo SelfTest |
| `_Process` | Hud.cs:232 | motor | Godot |

### `Hud.Marks.cs` (11)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `AutopilotMark` | Hud.Marks.cs:22 | Hud.Telemetry.cs:41; SelfTest.Hud.cs:307-309 | Cableado |
| `AnchorMark` | Hud.Marks.cs:33 | Hud.Telemetry.cs:42 | Cableado |
| `DamageWarnThreshold` | Hud.Marks.cs:48 | Hud.Marks.cs:66 | Solo propio archivo |
| `DamageMark` | Hud.Marks.cs:63 | Hud.Telemetry.cs:43 | Cableado |
| `DockingNoticeRange` | Hud.Marks.cs:113 | Hud.Marks.cs:199 | Solo propio archivo |
| `DockingLine` | Hud.Marks.cs:127 | Hud.Marks.cs:210 | Solo propio archivo |
| `DockedNotice` | Hud.Marks.cs:164 | Main.cs:1308; SelfTest.Hud.cs:1163, SelfTest.Hud.cs:1170 | Cableado |
| `DockingText` | Hud.Marks.cs:176 | Hud.Telemetry.cs:45 | Cableado |
| `DescentState` | Hud.Marks.cs:277 | Hud.Marks.cs:259 | Solo propio archivo |
| `BurnPhaseText` | Hud.Marks.cs:304 | Hud.Telemetry.cs:109; SelfTest.Hud.cs:1300 | Cableado |
| `TransferPhaseText` | Hud.Marks.cs:319 | Hud.Telemetry.cs:118; SelfTest.Hud.cs:1301 | Cableado |

### `Hud.Telemetry.cs` (1)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `FundsLine` | Hud.Telemetry.cs:171 | Main.cs:415; SelfTest.Hud.cs:345; SelfTest.World.cs:927 | Cableado |

### `WorldRenderer.cs` (22)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `Sim` | WorldRenderer.cs:22 | Main.cs:152, Main.cs:1207, Main.cs:1493, Main.cs:1752 | Cableado |
| `Node` | WorldRenderer.cs:25 | Main.cs:1348 | Cableado |
| `Prediction` | WorldRenderer.cs:28 | Main.cs:1427 | Cableado |
| `Fleet` | WorldRenderer.cs:31 | Main.cs:159, Main.cs:1233, Main.cs:1301, Main.cs:1487, Main.cs:1746 | Cableado |
| `Target` | WorldRenderer.cs:34 | Main.cs:1459 | Cableado |
| `Transfer` | WorldRenderer.cs:37 | Main.cs:1460 | Cableado |
| `Zoom` | WorldRenderer.cs:40 | Main.cs:618, Main.cs:622 | Cableado |
| `MapMode` | WorldRenderer.cs:43 | Main.cs:525, Main.cs:532, Main.cs:1355, Main.cs:1395 | Cableado |
| `SystemView` | WorldRenderer.cs:46 | Main.cs:524, Main.cs:529, Main.cs:1354, Main.cs:1394 | Cableado |
| `_Draw` | WorldRenderer.cs:70 | motor (`QueueRedraw` en Main.cs:428) | Godot |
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
| `ToWorld` | WorldRenderer.cs:885 | **ninguno** (sólo se menciona en el `<see cref>` de WorldRenderer.cs:889) | **Huérfano** |
| `TryToWorld` | WorldRenderer.cs:892 | Main.cs:668; WorldRenderer.cs:886 (interno de `ToWorld`) | Cableado |

### `PauseMenu.cs` (8)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `ResumeRequested` | PauseMenu.cs:16 | Main.cs:169 (`+= ResumeGame`) | Cableado |
| `SaveRequested` | PauseMenu.cs:18 | Main.cs:170 (`+= SaveGame`) | Cableado |
| `LoadRequested` | PauseMenu.cs:20 | Main.cs:171 (`+= LoadGame`) | Cableado |
| `EditorRequested` | PauseMenu.cs:22 | Main.cs:172 | Cableado |
| `MenuRequested` | PauseMenu.cs:24 | Main.cs:173 | Cableado |
| `_Ready` | PauseMenu.cs:29 | motor (`AddChild` en Main.cs:168) | Godot |
| `Open` | PauseMenu.cs:80 | Main.cs:724 | Cableado |
| `Close` | PauseMenu.cs:86 | Main.cs:730 | Cableado |

### `AudioSystem.cs` (7)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `_Ready` | AudioSystem.cs:32 | motor (`AddChild` en Main.cs:165) | Godot |
| `Tick` | AudioSystem.cs:57 | Main.cs:418 | Cableado |
| `PlayStage` | AudioSystem.cs:88 | Main.cs:479, Main.cs:646 | Cableado |
| `PlayLanding` | AudioSystem.cs:91 | Main.cs:1173 | Cableado |
| `PlayCrash` | AudioSystem.cs:94 | Main.cs:1169 | Cableado |
| `ToggleMute` | AudioSystem.cs:97 | Main.cs:490 | Cableado |
| `IsMuted` | AudioSystem.cs:104 | **ninguno** | **Huérfano** |

### `GameFlow.cs` (14)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `PendingVessel` | GameFlow.cs:16 | Menu.cs:157, Editor.cs:1217 (escritura); GameFlow.cs:73 (lectura) | Cableado |
| `StartFromSave` | GameFlow.cs:19 | Menu.cs:158, Menu.cs:189 (escritura); GameFlow.cs:81 (lectura) | Cableado |
| `SavePath` | GameFlow.cs:22 | Menu.cs:181; Main.cs:129, Main.cs:1698, Main.cs:1702, Main.cs:1729 | Cableado |
| `DesignPath` | GameFlow.cs:25 | Editor.cs:58 | Cableado |
| `SystemPath` | GameFlow.cs:28 | Main.cs:221, Main.cs:228 | Cableado |
| `SettingsPath` | GameFlow.cs:31 | GameFlow.cs:53, GameFlow.cs:59 | Solo propio archivo |
| `CareerPath` | GameFlow.cs:34 | Editor.cs:52, Editor.cs:529; Main.cs:255, Main.cs:1642 | Cableado |
| `UpgradePath` | GameFlow.cs:41 | Editor.cs:53, Editor.cs:530; Main.cs:263 | Cableado |
| `ChallengePath` | GameFlow.cs:48 | Editor.cs:54, Editor.cs:531; Main.cs:1573, Main.cs:1618 | Cableado |
| `Settings` | GameFlow.cs:53 | Main.cs:223, Main.cs:240; Editor.cs:1147; DifficultySelector.cs:131; SettingsPanel.cs:28 | Cableado |
| `SaveSettings` | GameFlow.cs:56 | DifficultySelector.cs:145; SettingsPanel.cs:140, SettingsPanel.cs:146 | Cableado |
| `ApplyAudio` | GameFlow.cs:64 | Main.cs:243; GameFlow.cs:60 (interno de `SaveSettings`) | Cableado |
| `TakeVessel` | GameFlow.cs:71 | Main.cs:120 | Cableado |
| `TakeStartFromSave` | GameFlow.cs:79 | Main.cs:121 | Cableado |

### `PartColors.cs` (1)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `For` | PartColors.cs:12 | WorldRenderer.cs:490; Editor.cs:1363, Editor.cs:1376 | Cableado |

### `FlightIncome.cs` (4)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `TakeoffAltitude` | FlightIncome.cs:30 | FlightIncome.cs:74; SelfTest.World.cs:914 | Solo SelfTest |
| `FlightIncome(...)` (ctor) | FlightIncome.cs:38 | Main.cs:1644, Main.cs:1650, Main.cs:1657; SelfTest.World.cs:736 | Cableado |
| `Career` | FlightIncome.cs:45 | Main.cs:415, Main.cs:1189, Main.cs:1682 | Cableado |
| `Observe` | FlightIncome.cs:57 | Main.cs:1182; SelfTest.World.cs:759, SelfTest.World.cs:826 | Cableado |

### `DemoRocket.cs` (1)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `Build` | DemoRocket.cs:19 | Main.cs:138; SelfTest.Flight.cs:20; SelfTest.World.cs:152 | Cableado |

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

### `UpgradeShop.cs` (9)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `IsOpen` | UpgradeShop.cs:27 | Editor.cs:404, Editor.cs:465, Editor.cs:1067, Editor.cs:1123 | Cableado |
| `Notice` | UpgradeShop.cs:30 | Editor.cs:489 | Cableado |
| `Purchased` | UpgradeShop.cs:33 | Editor.cs:933 (`+= OnUpgradePurchased`) | Cableado |
| `_Ready` | UpgradeShop.cs:35 | motor (`AddChild` en Editor.cs:931) | Godot |
| `Initialize` | UpgradeShop.cs:109 | Editor.cs:102, Editor.cs:932 | Cableado |
| `Open` | UpgradeShop.cs:118 | UpgradeShop.cs:142 (interno de `Toggle`) | Solo propio archivo |
| `Close` | UpgradeShop.cs:127 | Editor.cs:1071; UpgradeShop.cs:138 (interno de `Toggle`) | Cableado |
| `Toggle` | UpgradeShop.cs:134 | Editor.cs:1059 | Cableado |
| `Buy` | UpgradeShop.cs:152 | Editor.cs:429, Editor.cs:488; UpgradeShop.cs:238 (botón) | Cableado |

### `SelfTest.cs` (3)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `TryRun` | SelfTest.cs:27 | Main.cs:112; Menu.cs:21 | Cableado |
| `HasFlag` | SelfTest.cs:142 | Menu.cs:118 | Cableado |
| `Quit` | SelfTest.cs:147 | Menu.cs:150 | Cableado |

### `SettingsPanel.cs` (1) y `DifficultySelector.cs` (1)

| miembro | archivo:línea | llamadores | veredicto |
| --- | --- | --- | --- |
| `_Ready` | SettingsPanel.cs:26 | motor (`AddChild` en Menu.cs:196) | Godot |
| `_Ready` | DifficultySelector.cs:36 | motor (`AddChild` en Menu.cs:202) | Godot |

## Huérfanos reales: cero llamadores

| miembro | archivo:línea | clasificación | motivo |
| --- | --- | --- | --- |
| `AudioSystem.IsMuted` | AudioSystem.cs:104 | **Código muerto** | El único estado de silencio que se consulta en el juego es el retorno de `ToggleMute` (Main.cs:490). No es `_Ready`/`_Process`/`_UnhandledInput`, no aparece en ningún `.tscn` y no está en ninguna cadena ni `Callable`. Se puede borrar. |
| `WorldRenderer.ToWorld` | WorldRenderer.cs:885 | **Código muerto** | El clic de piezas usa la variante que informa el fracaso (`TryToWorld`, Main.cs:668). `ToWorld` sólo se nombra en el `<see cref>` de WorldRenderer.cs:889. Se puede borrar. |

## Sólo se llaman desde su propio archivo (7)

Eran 9 en la primera pasada; los dos constructores de `ExampleVessels` salieron de
`game/` con el ítem 272 (29/11/2026) y ahora se llaman desde `ExampleShips.cs:21-22`
(ver la sección `ExampleVessels.cs`).

Todos tienen un llamador real, pero ninguna otra unidad del juego los usa. No son código
muerto: se pueden **bajar de visibilidad** (`internal` → `private`), no borrar.

| miembro | archivo:línea | único llamador | nota |
| --- | --- | --- | --- |
| `Hud.DamageWarnThreshold` | Hud.Marks.cs:48 | Hud.Marks.cs:66 | perilla de presentación; `internal` sin consumidor externo |
| `Hud.DockingNoticeRange` | Hud.Marks.cs:113 | Hud.Marks.cs:199 | ídem |
| `Hud.DockingLine` | Hud.Marks.cs:127 | Hud.Marks.cs:210 | la prueba usa su propia constante de texto (`HudDockingLine`, SelfTest.Hud.cs:146), no el método |
| `Hud.DescentState` | Hud.Marks.cs:277 | Hud.Marks.cs:259 | `internal` sin ninguna prueba que lo llame |
| `WorldRenderer.SurfaceProfile(...)` | WorldRenderer.cs:288 | WorldRenderer.cs:340 | ctor `internal` de clase anidada; sólo construye `SampleSurface` |
| `GameFlow.SettingsPath` | GameFlow.cs:31 | GameFlow.cs:53, GameFlow.cs:59 | sólo lo usa la propiedad `Settings` |
| `UpgradeShop.Open` | UpgradeShop.cs:118 | UpgradeShop.cs:142 | sólo lo usa `Toggle`; el editor nunca abre la tienda directamente |

## Se llaman desde otro archivo, pero sólo desde un `SelfTest` (13)

Son API pública que existe **para el autotest**, no para el juego. No son huérfanos ni
código muerto, pero sí superficie que el jugador nunca toca. Si se quiere reducir API,
estos son los candidatos a `internal`.

| miembro | archivo:línea | llamador de prueba | también usado en su archivo |
| --- | --- | --- | --- |
| `Hud.MeasureControls` | Hud.cs:145 | SelfTest.Hud.cs:261 | no |
| `Hud.MeasureTelemetry` | Hud.cs:164 | SelfTest.Hud.cs:1486 | no |
| `Hud.MessageText` | Hud.cs:180 | SelfTest.Hud.cs:1164 | no |
| `WorldRenderer.SurfaceLayer` | WorldRenderer.cs:245 | SelfTest.World.cs:40, SelfTest.World.cs:103 | sí (WorldRenderer.cs:224) |
| `WorldRenderer.SurfaceOrder` | WorldRenderer.cs:266 | SelfTest.World.cs:38 | sí (WorldRenderer.cs:224) |
| `WorldRenderer.WaterRadius` | WorldRenderer.cs:272 | SelfTest.World.cs:45 | sí (WorldRenderer.cs:340) |
| `WorldRenderer.ClosureRadius` | WorldRenderer.cs:279 | SelfTest.World.cs:56 | sí (WorldRenderer.cs:199) |
| `WorldRenderer.SurfaceProfile` | WorldRenderer.cs:286 | SelfTest.World.cs:54 | sí (WorldRenderer.cs:188) |
| `WorldRenderer.SurfaceProfile.Angles` | WorldRenderer.cs:296 | SelfTest.World.cs:59 | sí (WorldRenderer.cs:194) |
| `WorldRenderer.SurfaceProfile.GroundRadius` | WorldRenderer.cs:299 | SelfTest.World.cs:59 | sí (WorldRenderer.cs:194) |
| `WorldRenderer.SurfaceProfile.WaterRadius` | WorldRenderer.cs:302 | SelfTest.World.cs:67 | sí (WorldRenderer.cs:206) |
| `WorldRenderer.SampleSurface` | WorldRenderer.cs:319 | SelfTest.World.cs:54 | sí (WorldRenderer.cs:188) |
| `FlightIncome.TakeoffAltitude` | FlightIncome.cs:30 | SelfTest.World.cs:914 | sí (FlightIncome.cs:74) |

## Puntos de entrada de Godot (16, no son huérfanos)

`Main.cs:110`, `Main.cs:303`, `Main.cs:431`, `Menu.cs:19`, `Editor.cs:69`,
`Editor.cs:1051`, `Editor.cs:1273`, `Editor.cs:1424`, `Hud.cs:87`, `Hud.cs:232`,
`WorldRenderer.cs:70`, `PauseMenu.cs:29`, `AudioSystem.cs:32`, `UpgradeShop.cs:35`,
`SettingsPanel.cs:26`, `DifficultySelector.cs:36`.

Los invoca el motor por nombre por ser overrides de `Node`; ninguno figura en un `.tscn`
ni en un `Callable`. `Editor._UnhandledInput` además se llama a sí mismo desde
`PressKey` (Editor.cs:543).

## Observaciones para el padre

1. **`Hud.Telemetry` y `Hud.Fleet` tienen un solo punto de escritura** (`Main.cs:161`).
   No es un defecto: `VesselFleet.Vessels` devuelve la lista viva
   (`src/Ors.Core/Physics/VesselFleet.cs:29`, `=> _simulators`), así que las altas y bajas
   de naves se ven sin reasignar. No se propone cambio.
2. **`Hud.DescentState` es `internal` sin prueba**: el patrón del resto de `Hud.Marks.cs`
   es `internal` para que el autotest lo ejerza, y esta es la única excepción. O se le
   agrega una aserción en `SelfTest.Hud.cs`, o baja a `private`.
3. **`WorldRenderer.ToWorld` es la variante "amable" de `TryToWorld`**: hoy nadie quiere
   un `Vec2d.Zero` silencioso, y por eso quedó sin usar. Borrarla no cambia comportamiento.
4. No se editó código ni pruebas. No se ejecutó Godot. No se borró nada.

## Key Learnings

- La clase `Hud` repartida en tres archivos hace que casi toda su superficie parezca
  cableada; el único huérfano real de esa clase no existe, pero cuatro de sus ayudantes
  sólo se usan dentro del mismo archivo.
- El autotest es el mayor consumidor de API pública de `WorldRenderer`: siete símbolos
  existen sólo para `SelfTest.World`, y ninguno de ellos lo toca el juego.
- Dos miembros públicos son código muerto puro (`AudioSystem.IsMuted`,
  `WorldRenderer.ToWorld`); el resto de lo sospechoso es superficie que conviene reducir
  de visibilidad, no borrar.
